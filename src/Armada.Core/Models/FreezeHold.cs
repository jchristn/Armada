namespace Armada.Core.Models
{
    /// <summary>
    /// The freeze that holds a run, a turn or a mission.
    /// </summary>
    public class FreezeHold
    {
        /// <summary>
        /// Freeze id (frz_).
        /// </summary>
        public string FreezeId { get; set; } = "";

        /// <summary>
        /// True when the freeze cancels running work. A run under it loses its token. Otherwise the run keeps only the calls that
        /// finish the work in hand.
        /// </summary>
        public bool CancelsRunningWork { get; set; } = false;

        /// <summary>
        /// Why it was placed, for the refusal.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
