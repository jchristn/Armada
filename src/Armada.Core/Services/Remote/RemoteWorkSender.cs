namespace Armada.Core.Services.Remote
{
    using System;
    using System.Collections.Concurrent;
    using System.Diagnostics;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Peers;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Sends one piece of work, recorded as an agent task, to the agent of a remote employee (AG-4.13): with the agent's own
    /// credential from the vault and nothing of Armada's, followed to its end, the agent's ids kept on the task, and what
    /// came back wrapped as untrusted content.
    /// </summary>
    public sealed class RemoteWorkSender
    {
        private const string _Header = "[RemoteWorkSender] ";
        private readonly DatabaseDriver _Database;
        private readonly IRemoteAgentClient _Client;
        private readonly ISecretStore _Secrets;
        private readonly RemoteEmployeeService _Remotes;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly ConcurrentDictionary<string, CancellationTokenSource> _Sent = new ConcurrentDictionary<string, CancellationTokenSource>(StringComparer.Ordinal);

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="client">Talks to the agents.</param>
        /// <param name="secrets">The vault.</param>
        /// <param name="remotes">Remote employees, told whether the agent was reached.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public RemoteWorkSender(DatabaseDriver database, IRemoteAgentClient client, ISecretStore secrets, RemoteEmployeeService remotes, ArmadaSettings settings, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Client = client ?? throw new ArgumentNullException(nameof(client));
            _Secrets = secrets ?? throw new ArgumentNullException(nameof(secrets));
            _Remotes = remotes ?? throw new ArgumentNullException(nameof(remotes));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        /// <summary>
        /// Send the work and wait for its end.
        /// </summary>
        /// <param name="employee">The remote employee.</param>
        /// <param name="agent">Its agent.</param>
        /// <param name="task">The agent task the work is recorded as.</param>
        /// <param name="text">The work.</param>
        /// <param name="onAccepted">Called when the agent accepted it, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How it ended. Text is wrapped; an unreached agent's Error starts with <see cref="RemoteWorkMarks.NotReached"/>.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<RemoteRunResult> SendAsync(Employee employee, RemoteAgent agent, AgentTask task, string text, Func<RemoteRunResult, Task>? onAccepted, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(employee);
            ArgumentNullException.ThrowIfNull(agent);
            ArgumentNullException.ThrowIfNull(task);
            string? credential = null;
            if (!String.IsNullOrEmpty(agent.CredentialSecretId))
            {
                credential = await _Secrets.UseAsync(agent.TenantId ?? Constants.DefaultTenantId, agent.CredentialSecretId, token).ConfigureAwait(false);
                if (credential == null) return new RemoteRunResult { State = Enums.AgentTaskStateEnum.Failed, Error = "The credential of " + employee.Name + " (secret " + agent.CredentialSecretId + ") is not in the vault." };
            }

            RemoteWorkRequest work = new RemoteWorkRequest
            {
                Text = DeliveredSecrets.Redact(text, Armada.Core.Enums.RedactionStreamEnum.A2A),
                Duty = task.Duty,
                TaskId = task.Id,
                ContextId = await ChainContextAsync(agent.TenantId ?? Constants.DefaultTenantId, task, token).ConfigureAwait(false),
                Hop = task.Hop,
                TimeoutSeconds = _Settings.RemoteEmployees.TaskTimeoutSeconds
            };

            // The HTTP client sends the span's context with every request of the task.
            using Activity? span = A2ATrace.StartRemoteTask(task);
            Stopwatch watch = Stopwatch.StartNew();
            RemoteRunResult result;
            using CancellationTokenSource withdrawn = CancellationTokenSource.CreateLinkedTokenSource(token);
            _Sent[task.Id] = withdrawn;
            try
            {
                // Cancelled before it was registered here, so nobody could withdraw it.
                AgentTask? stored = await _Database.AgentTasks.ReadAsync(task.Id, withdrawn.Token).ConfigureAwait(false);
                if (stored != null && AgentTaskStates.IsFinal(stored.State)) return new RemoteRunResult { State = stored.State, Error = "The task ended before it was sent." };
                // The agent may hand work back before its acceptance arrives here. That work joins this lineage by the chain's name.
                await _Database.RemoteAgents.SetRemoteTaskAsync(task.Id, null, work.ContextId, withdrawn.Token).ConfigureAwait(false);
                result = await _Client.RunAsync(agent, credential, work, async accepted =>
                {
                    await _Database.RemoteAgents.SetRemoteTaskAsync(task.Id, accepted.RemoteTaskId, accepted.RemoteContextId, CancellationToken.None).ConfigureAwait(false);
                    if (onAccepted != null) await onAccepted(accepted).ConfigureAwait(false);
                }, withdrawn.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (withdrawn.IsCancellationRequested)
            {
                result = new RemoteRunResult { State = Enums.AgentTaskStateEnum.Canceled, Error = token.IsCancellationRequested ? "Armada stopped before the agent answered." : "Cancelled." };
            }
            catch (Exception ex)
            {
                result = new RemoteRunResult { State = Enums.AgentTaskStateEnum.Failed, Unreachable = true, Error = ex.Message };
            }
            finally
            {
                _Sent.TryRemove(task.Id, out _);
            }

            if (result.RemoteTaskId != null) await _Database.RemoteAgents.SetRemoteTaskAsync(task.Id, result.RemoteTaskId, result.RemoteContextId, CancellationToken.None).ConfigureAwait(false);
            if (result.Unreachable && result.Error != null && !result.Error.StartsWith(RemoteWorkMarks.NotReached, StringComparison.Ordinal)) result.Error = RemoteWorkMarks.NotReached + result.Error;
            result.Text = RemoteResultText.Wrap(Compose(result.RawText, result.DataJson), employee.Handle ?? employee.Name);
            await _Remotes.NoteReachAsync(agent, result.Unreachable ? result.Error : null, CancellationToken.None).ConfigureAwait(false);
            PeerTelemetry.RemoteTask(agent.Protocol.ToString(), result.State.ToString(), watch.Elapsed.TotalSeconds);
            PeerTelemetry.Request(PeerTelemetry.Outbound, agent.Protocol == Enums.RemoteProtocolEnum.A2A ? "JSONRPC" : agent.Protocol.ToString(), "SendMessage", result.Unreachable ? "failed" : "ok", watch.Elapsed.TotalSeconds);
            PeerTelemetry.Task(PeerTelemetry.Outbound, TelemetryLabel.Of<Enums.AgentTaskStateEnum>(result.State));
            if (result.State != Enums.AgentTaskStateEnum.Completed) span?.SetStatus(ActivityStatusCode.Error);
            _Logging.Debug(_Header + "task " + task.Id + " to " + employee.Id + " ended " + result.State + (result.Error == null ? "" : ": " + result.Error));
            return result;
        }

        /// <summary>
        /// Stop waiting for a task and cancel it at its agent. Returns at once; a task that is not with an agent is left alone.
        /// </summary>
        /// <param name="taskId">Id of the agent task.</param>
        public void Withdraw(string taskId)
        {
            if (String.IsNullOrEmpty(taskId) || !_Sent.TryGetValue(taskId, out CancellationTokenSource? sent)) return;
            try { _ = sent.CancelAsync(); }
            catch (ObjectDisposedException) { _Logging.Debug(_Header + "task " + taskId + " ended as it was withdrawn"); }
        }

        // The whole chain keeps one context: the one of whoever started it, so that work that comes back joins its lineage.
        private async Task<string> ChainContextAsync(string tenantId, AgentTask task, CancellationToken token)
        {
            if (String.IsNullOrEmpty(task.LineageId)) return task.Id;
            return await _Database.RemoteAgents.FindPeerContextAsync(tenantId, task.LineageId, token).ConfigureAwait(false) ?? task.LineageId;
        }

        private static string? Compose(string? text, string? data)
        {
            if (String.IsNullOrWhiteSpace(data)) return text;
            StringBuilder sb = new StringBuilder();
            if (!String.IsNullOrWhiteSpace(text)) sb.Append(text.Trim()).Append("\n\n");
            sb.Append("Data: ").Append(data);
            return sb.ToString();
        }
    }
}
