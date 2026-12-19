namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// What the stages of one workspace kind came to during an acceptance gate (AG-6.7).
    /// </summary>
    public sealed class GateWorkspaceResult
    {
        /// <summary>The workspace kind.</summary>
        public WorkspaceKindEnum WorkspaceKind { get; set; } = WorkspaceKindEnum.Dock;

        /// <summary>Stage attempts recorded.</summary>
        public int Attempts { get; set; } = 0;

        /// <summary>Attempts that completed.</summary>
        public int Completed { get; set; } = 0;

        /// <summary>Attempts that failed.</summary>
        public int Failed { get; set; } = 0;
    }
}
