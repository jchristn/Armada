namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters of secret grants.
    /// </summary>
    public class SecretGrantQuery : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// Only grants of this secret.
        /// </summary>
        public string? SecretId { get; set; }

        /// <summary>
        /// Only grants of this employee, its tool servers included.
        /// </summary>
        public string? EmployeeId { get; set; }

        /// <summary>
        /// Only grants of this workflow profile.
        /// </summary>
        public string? WorkflowProfileId { get; set; }

        /// <summary>
        /// Only grants that this manager passed down.
        /// </summary>
        public string? GrantedByEmployeeId { get; set; }

        /// <summary>
        /// Whether revoked grants are listed too. They are left out by default.
        /// </summary>
        public bool? IncludeRevoked { get; set; }

        #endregion
    }
}
