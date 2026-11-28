namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Filters and sort field for a page of runtime logins. Paging, order direction and the created-time window come
    /// from the <see cref="EnumerationQuery"/> passed beside it. Every filter left null matches everything. Not thread safe.
    /// </summary>
    public class RuntimeLoginFilter
    {
        #region Public-Members

        /// <summary>
        /// Only logins for this runtime, or null for every runtime.
        /// </summary>
        public AgentRuntimeEnum? Runtime { get; set; } = null;

        /// <summary>
        /// Only logins hosted on this Harbor (hbr_ prefix), or null for every host. Ignored when
        /// <see cref="AdmiralHostOnly"/> is true.
        /// </summary>
        public string? HarborId
        {
            get => _HarborId;
            set => _HarborId = String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Only logins hosted on the Admiral host (no Harbor). Default false.
        /// </summary>
        public bool AdmiralHostOnly { get; set; } = false;

        /// <summary>
        /// Only logins in this status, or null for every status.
        /// </summary>
        public RuntimeLoginStatusEnum? Status { get; set; } = null;

        /// <summary>
        /// Only logins whose name contains this text, compared without regard to case, or null.
        /// </summary>
        public string? Name
        {
            get => _Name;
            set => _Name = String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Only logins whose account email equals this value, compared without regard to case, or null.
        /// </summary>
        public string? AccountEmail
        {
            get => _AccountEmail;
            set => _AccountEmail = String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Only active (true) or inactive (false) logins, or null for both.
        /// </summary>
        public bool? Active { get; set; } = null;

        /// <summary>
        /// Field the page is ordered by. Default <see cref="RuntimeLoginSortEnum.CreatedUtc"/>.
        /// </summary>
        public RuntimeLoginSortEnum SortBy { get; set; } = RuntimeLoginSortEnum.CreatedUtc;

        #endregion

        #region Private-Members

        private string? _HarborId = null;
        private string? _Name = null;
        private string? _AccountEmail = null;

        #endregion
    }
}
