namespace Armada.Core.Models
{
    using System.Collections.Generic;

    /// <summary>
    /// Outcome of deleting a runtime login. Not thread safe.
    /// </summary>
    public class RuntimeLoginDeleteResult
    {
        #region Public-Members

        /// <summary>
        /// Deleted login (rlg_ prefix).
        /// </summary>
        public string LoginId { get; set; } = "";

        /// <summary>
        /// Login the bound captains moved to, or null when they were unbound or there were none.
        /// </summary>
        public string? ReplacementLoginId { get; set; } = null;

        /// <summary>
        /// Captains that were bound to the deleted login and were moved or unbound.
        /// </summary>
        [Armada.Core.Services.CollectionBound(Armada.Core.Services.CollectionLimits.MaxConfigItems, Reason = "Captains bound to one login; a login is a shared account, not a fleet")]
        public List<string> CaptainIds { get; set; } = new List<string>();

        #endregion
    }
}
