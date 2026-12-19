namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Remembers the guard trips that would go to the sockets.
    /// </summary>
    internal sealed class RecordingLineageEvents : ILineageEvents
    {
        internal List<GuardTripped> Trips { get; } = new List<GuardTripped>();

        public void LineageChanged(LineageChange change)
        {
        }

        public void FreezeChanged(FreezeChange change)
        {
        }

        public void GuardTripped(GuardTripped trip)
        {
            Trips.Add(trip);
        }
    }
}
