namespace Armada.Core.Services.Remote
{
    using System;
    using System.Collections.Concurrent;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// Sends the questions and objectives given to remote employees (AG-4.13), in the background, and settles their tasks.
    /// </summary>
    public sealed class RemoteTaskSender : IRemoteTaskSender
    {
        #region Public-Members

        /// <summary>
        /// The task service that settles the tasks. Set it before the first task starts.
        /// </summary>
        public AgentTaskService? Tasks { get; set; } = null;

        /// <summary>
        /// Stops the work in flight when the Admiral stops.
        /// </summary>
        public CancellationToken Stopping { get; set; } = CancellationToken.None;

        #endregion

        #region Private-Members

        private const string _Header = "[RemoteTaskSender] ";
        private readonly DatabaseDriver _Database;
        private readonly RemoteWorkSender _Sender;
        private readonly RemoteConsultCheck _Consult;
        private readonly LoggingModule _Logging;
        private readonly ConcurrentDictionary<string, CancellationTokenSource> _Sending = new ConcurrentDictionary<string, CancellationTokenSource>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="sender">Sends the work.</param>
        /// <param name="consult">Decides ConsultOutside.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public RemoteTaskSender(DatabaseDriver database, RemoteWorkSender sender, RemoteConsultCheck consult, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Sender = sender ?? throw new ArgumentNullException(nameof(sender));
            _Consult = consult ?? throw new ArgumentNullException(nameof(consult));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<AssignWorkResult?> RefuseAsync(AuthContext caller, Employee employee, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(employee);
            RemoteAgent? agent = await _Database.RemoteAgents.ReadAsync(employee.Id, token).ConfigureAwait(false);
            if (agent == null || agent.State != RemoteAgentStateEnum.Available)
                return new AssignWorkResult { Status = EmployeeWriteStatusEnum.Invalid, Code = "RemoteUnavailable", Message = employee.Name + " is a remote employee whose agent takes no work now (" + (agent?.State.ToString() ?? "no agent") + ")." };
            if (!await _Consult.CallerMayAsync(caller, employee.Id, token).ConfigureAwait(false))
                return new AssignWorkResult
                {
                    Status = EmployeeWriteStatusEnum.Forbidden, Code = "AuthorityRequired",
                    Message = "Sending work to " + employee.Name + ", a remote employee, needs ConsultOutside for it. Request it with request_authority."
                };
            return null;
        }

        /// <inheritdoc />
        public void Start(AgentTask task, Employee employee)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(employee);
            CancellationTokenSource stop = CancellationTokenSource.CreateLinkedTokenSource(Stopping);
            if (!_Sending.TryAdd(task.Id, stop))
            {
                stop.Dispose();
                return;
            }

            _ = Task.Run(async () =>
            {
                try
                {
                    await RunAsync(task, employee, stop.Token).ConfigureAwait(false);
                }
                finally
                {
                    _Sending.TryRemove(task.Id, out _);
                    stop.Dispose();
                }
            });
        }

        /// <inheritdoc />
        public bool IsSending(string taskId)
        {
            return !String.IsNullOrEmpty(taskId) && _Sending.ContainsKey(taskId);
        }

        /// <inheritdoc />
        public void Withdraw(string taskId)
        {
            _Sender.Withdraw(taskId);
            // A task that is not with the agent yet is stopped before it is sent.
            if (String.IsNullOrEmpty(taskId) || !_Sending.TryGetValue(taskId, out CancellationTokenSource? stop)) return;
            try { _ = stop.CancelAsync(); }
            catch (ObjectDisposedException) { } // It ended in this moment.
        }

        #endregion

        #region Private-Methods

        private async Task RunAsync(AgentTask task, Employee employee, CancellationToken token)
        {
            AgentTaskService? tasks = Tasks;
            if (tasks == null) return;
            try
            {
                RemoteAgent? agent = await _Database.RemoteAgents.ReadAsync(employee.Id, token).ConfigureAwait(false);
                if (agent == null || agent.State != RemoteAgentStateEnum.Available)
                {
                    await tasks.EndAsync(task, AgentTaskStateEnum.Failed, null, RemoteWorkMarks.NotReached + employee.Name + " takes no work now.", CancellationToken.None).ConfigureAwait(false);
                    return;
                }

                string text = task.Instructions ?? task.Title;
                RemoteRunResult result = await _Sender.SendAsync(employee, agent, task, text,
                    accepted => tasks.EndAsync(task, AgentTaskStateEnum.Working, null, null, CancellationToken.None), token).ConfigureAwait(false);
                AgentTaskStateEnum end = result.State;
                string? error = result.Error;
                if (end == AgentTaskStateEnum.InputRequired || end == AgentTaskStateEnum.AuthRequired)
                {
                    error = "The agent stopped to ask (" + end + "), and Armada cannot answer it on this task." + (result.Text == null ? "" : " It said:\n" + result.Text);
                    end = AgentTaskStateEnum.Failed;
                }
                else if (!AgentTaskStates.IsFinal(end))
                {
                    end = AgentTaskStateEnum.Failed;
                    error ??= "The agent did not finish the task.";
                }

                await tasks.EndAsync(task, end, end == AgentTaskStateEnum.Completed ? result.Text ?? "The agent finished and said nothing." : null, end == AgentTaskStateEnum.Completed ? null : error ?? "The agent ended it " + end + ".", CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "task " + task.Id + " to " + employee.Id + " failed: " + ex.Message);
                try { await tasks.EndAsync(task, AgentTaskStateEnum.Failed, null, "Armada could not send it: " + ex.Message, CancellationToken.None).ConfigureAwait(false); }
                catch (Exception inner) { _Logging.Debug(_Header + "could not settle task " + task.Id + ": " + inner.Message); }
            }
        }

        #endregion
    }
}
