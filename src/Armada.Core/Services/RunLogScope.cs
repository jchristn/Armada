namespace Armada.Core.Services
{
    using System;
    using System.Threading;

    /// <summary>
    /// The lineage whose work runs on this flow. The log exporter adds its id to every line written meanwhile, so the lines of
    /// one lineage can be found together.
    /// </summary>
    public static class RunLogScope
    {
        private static readonly AsyncLocal<string?> _LineageId = new AsyncLocal<string?>();

        /// <summary>
        /// The lineage (lin_), or null when the flow belongs to none. An agent's call counts for the lineage of its run.
        /// </summary>
        public static string? LineageId => _LineageId.Value ?? AgentActScope.Current?.LineageId;

        /// <summary>
        /// Name the lineage of the work that follows.
        /// </summary>
        /// <param name="lineageId">Lineage, or null to keep the current one.</param>
        /// <returns>Dispose it to restore the previous one.</returns>
        public static IDisposable Push(string? lineageId)
        {
            string? previous = _LineageId.Value;
            if (!String.IsNullOrEmpty(lineageId)) _LineageId.Value = lineageId;
            return new AmbientScope(() => _LineageId.Value = previous);
        }
    }
}
