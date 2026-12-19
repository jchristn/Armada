namespace Armada.Core.Services.Triggers
{
    using System;

    /// <summary>
    /// Where <see cref="TriggerEventWatcher"/> has read the events up to, kept in the recovery state.
    /// </summary>
    public sealed class TriggerEventCursor
    {
        /// <summary>
        /// The creation time of the newest event read.
        /// </summary>
        public DateTime ReadUpToUtc { get; set; } = DateTime.UtcNow;
    }
}
