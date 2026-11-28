namespace Armada.Tui.Screens.Activity
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// Usage snapshots of one runtime login (or of the host default login) on the Limits view.
    /// </summary>
    public class UsageLoginGroup
    {
        #region Public-Members

        /// <summary>
        /// Login ID, or null for captains on the host default login.
        /// </summary>
        public string? LoginId { get; set; } = null;

        /// <summary>
        /// The login summary, or null for the host default login.
        /// </summary>
        public RuntimeLoginSummary? Login { get; set; } = null;

        /// <summary>
        /// Snapshots in this group, in the order the server returned them.
        /// </summary>
        public List<UsageSnapshotView> Views { get; set; } = new List<UsageSnapshotView>();

        #endregion
    }
}
