namespace Armada.Core.Services
{
    /// <summary>
    /// Event types of missions that work without a dock (AG-6.7).
    /// </summary>
    public static class WorkspaceEvents
    {
        /// <summary>
        /// A mission of workspace kind Scratch or None finished: its output contract was met and there was nothing to land.
        /// </summary>
        public const string FinishedWithoutLanding = "mission.finished_without_landing";
    }
}
