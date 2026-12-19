namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// How a mission's Scratch workspace is prepared (AG-6.8). A path is never accepted: a template is a name under the
    /// Admiral's scratch template folder, and seed files come from artifacts.
    /// </summary>
    public class ScratchWorkspaceRequest
    {
        #region Public-Members

        /// <summary>
        /// Name of a template directory under <c>{dataDirectory}/scratch-templates</c> whose files are copied in, or null.
        /// Letters, digits, dot, dash and underscore.
        /// </summary>
        public string? Template { get; set; } = null;

        /// <summary>
        /// Artifacts (atf_) written into the directory by name before the captain starts.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<string> SeedArtifactIds { get; set; } = new List<string>();

        /// <summary>
        /// Work in the employee's persistent scratch workspace, which survives between missions, instead of a new one.
        /// </summary>
        public bool Persistent { get; set; } = false;

        #endregion
    }
}
