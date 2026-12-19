namespace Armada.Server.A2A
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using SyslogLogging;
    using Voltaic.A2A;
    using Voltaic.Core;
    using ArmadaTask = Armada.Core.Models.AgentTask;

    /// <summary>
    /// Brings an A2A task up to date when its record changes and no handler follows it: a task that waited for a person's
    /// decision and goes on, or a task the Admiral lost track of in a restart. Voltaic 2.7.0 lets only a handler raise the
    /// events a stream and a webhook see, so the resumer sends the task a message of the agent's own, which runs the handler
    /// in the background to follow the record from where the protocol last saw it.
    /// </summary>
    internal sealed class A2AResumer
    {
        private const string _Header = "[A2AResumer] ";
        private readonly A2AServices _Services;
        private readonly LoggingModule _Logging;
        private A2AEndpoint? _Endpoint = null;

        internal A2AResumer(A2AServices services, LoggingModule logging)
        {
            _Services = services ?? throw new ArgumentNullException(nameof(services));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        internal void Attach(A2AEndpoint endpoint)
        {
            _Endpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint));
        }

        internal void OnChanged(object? sender, AgentTaskChange change)
        {
            if (change == null || _Endpoint == null || _Services.Followers.IsFollowing(change.Id)) return;
            _ = Task.Run(async () =>
            {
                try { await ResumeAsync(change.Id, CancellationToken.None).ConfigureAwait(false); }
                catch (Exception ex) { _Logging.Warn(_Header + "resuming task " + change.Id + " failed: " + ex.Message); }
            });
        }

        internal async Task<bool> ResumeAsync(string taskId, CancellationToken token)
        {
            A2AEndpoint? endpoint = _Endpoint;
            if (endpoint == null) return false;
            A2ATaskBinding? binding = await _Services.Database.A2A.ReadBindingByTaskAsync(taskId, token).ConfigureAwait(false);
            if (binding == null || binding.Principal == null || AgentTaskStates.IsFinal(binding.ProtocolState)) return false;
            ArmadaTask? record = await _Services.Database.AgentTasks.ReadAsync(taskId, token).ConfigureAwait(false);
            if (record == null || record.State == binding.ProtocolState || _Services.Followers.IsFollowing(taskId)) return false;

            // Held while the message is accepted, so the store shows the protocol's state and not the record's.
            using A2AFollowers.Follower hold = _Services.Followers.Follow(taskId);
            AuthContext auth = new AuthContext { IsAuthenticated = true, TenantId = binding.TenantId };
            A2ACaller caller = new A2ACaller(auth, binding.Principal.StartsWith("peer:", StringComparison.Ordinal) ? AgentTaskCallerKindEnum.Peer : AgentTaskCallerKindEnum.Person, binding.Principal) { IsResume = true };
            AuthenticationResult result = _Services.Callers.Register(caller);
            A2ACallContext context = new A2ACallContext { Caller = result, AgentId = binding.AgentId, Binding = "in-process" };
            await endpoint.SendMessageAsync(new SendMessageRequest
            {
                Message = new Message
                {
                    Role = Role.Agent,
                    MessageId = Guid.NewGuid().ToString("N"),
                    TaskId = binding.ProtocolTaskId,
                    ContextId = binding.ContextId,
                    Parts = new List<Part> { Part.FromText("The task moved on: " + record.State + ".") }
                },
                Configuration = new SendMessageConfiguration { ReturnImmediately = true }
            }, context, token).ConfigureAwait(false);
            return true;
        }
    }
}
