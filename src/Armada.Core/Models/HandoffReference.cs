namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What a reference handoff names (R17-5.7): the prior stage's artifact, the files in the dock that hold it, the
    /// earlier stages, and the tests that matter to the change.
    /// </summary>
    public sealed class HandoffReference
    {
        #region Public-Members

        /// <summary>The prior stage's artifact.</summary>
        public HandoffArtifact Prior { get; set; } = new HandoffArtifact();

        /// <summary>Worktree-relative path of the prior stage's complete artifact.</summary>
        public string PriorPath { get; set; } = "";

        /// <summary>Worktree-relative path of the prior stage's diff, or null when no diff was stored.</summary>
        public string? DiffPath { get; set; } = null;

        /// <summary>Earlier stages' artifacts, newest first.</summary>
        [CollectionBound(8, Reason = "HandoffArtifactService.MaxChainStages")]
        public List<HandoffArtifact> Earlier { get; set; } = new List<HandoffArtifact>();

        /// <summary>Worktree-relative paths of the earlier stages' artifacts, in the order of <see cref="Earlier"/>.</summary>
        [CollectionBound(8, Reason = "One per earlier stage")]
        public List<string> EarlierPaths { get; set; } = new List<string>();

        /// <summary>Test files that matter to the change.</summary>
        [CollectionBound(20, Reason = "RelevantTestFinder.DefaultMax")]
        public List<string> RelevantTests { get; set; } = new List<string>();

        #endregion
    }
}
