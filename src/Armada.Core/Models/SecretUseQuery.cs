namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters of secret uses.
    /// </summary>
    public class SecretUseQuery : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// Only uses of this secret.
        /// </summary>
        public string? SecretId { get; set; }

        /// <summary>
        /// Only uses of this grant.
        /// </summary>
        public string? GrantId { get; set; }

        /// <summary>
        /// Only runs of this employee.
        /// </summary>
        public string? EmployeeId { get; set; }

        /// <summary>
        /// Only this mission or check run.
        /// </summary>
        public string? RunId { get; set; }

        #endregion
    }
}
