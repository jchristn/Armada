namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// What to do with the captains bound to a runtime login that is being deleted. With neither option set, deleting a
    /// login that still has bound captains is refused. Not thread safe.
    /// </summary>
    public class RuntimeLoginDeleteOptions
    {
        #region Public-Members

        /// <summary>
        /// Login (rlg_ prefix) to move the bound captains to, or null. It must be in the same tenant, for the same runtime
        /// and on the same host as the deleted login.
        /// </summary>
        public string? ReplacementLoginId
        {
            get => _ReplacementLoginId;
            set => _ReplacementLoginId = String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// True to unbind the bound captains, returning them to the host default login. Default false.
        /// </summary>
        public bool Unbind { get; set; } = false;

        #endregion

        #region Private-Members

        private string? _ReplacementLoginId = null;

        #endregion
    }
}
