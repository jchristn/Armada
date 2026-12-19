namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Stands in for the escalation service, the message threads and the sockets: it remembers what a guard told each.
    /// </summary>
    internal sealed class RecordingEscalations : IGuardEscalations, IGuardThreads
    {
        internal List<GuardEvent> Trips { get; } = new List<GuardEvent>();

        internal List<string> Stopped { get; } = new List<string>();

        public Task<string?> RaiseAsync(GuardEvent trip, CancellationToken token = default)
        {
            Trips.Add(trip);
            return Task.FromResult<string?>("esc_" + Trips.Count);
        }

        public Task StopAsync(string threadId, GuardEvent trip, CancellationToken token = default)
        {
            Stopped.Add(threadId);
            return Task.CompletedTask;
        }
    }
}
