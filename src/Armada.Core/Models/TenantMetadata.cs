namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Represents a tenant in the multi-tenant system.
    /// </summary>
    public class TenantMetadata
    {
        #region Public-Members

        /// <summary>
        /// Unique identifier (prefix: ten_).
        /// </summary>
        public string Id
        {
            get => _Id;
            set
            {
                if (string.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(Id));
                _Id = value;
            }
        }

        /// <summary>
        /// Tenant name.
        /// </summary>
        public string Name
        {
            get => _Name;
            set
            {
                if (string.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(Name));
                _Name = value;
            }
        }

        /// <summary>
        /// Whether the tenant is active.
        /// </summary>
        public bool Active { get; set; } = true;

        /// <summary>
        /// Whether the tenant is protected from direct deletion.
        /// </summary>
        public bool IsProtected { get; set; } = false;

        /// <summary>
        /// Lifecycle state (2.0.0). Sign-in and tokens work only while <see cref="Active"/> is true and the state is
        /// <see cref="TenantStateEnum.Active"/>; see <see cref="AllowsAccess"/>.
        /// </summary>
        public TenantStateEnum State { get; set; } = TenantStateEnum.Active;

        /// <summary>
        /// Why the state was last changed, for example "Payment overdue". At most 1024 characters.
        /// </summary>
        public string? StateReason
        {
            get => _StateReason;
            set
            {
                if (value != null && value.Length > MaxStateReasonLength) throw new ArgumentOutOfRangeException(nameof(StateReason), "StateReason is at most " + MaxStateReasonLength + " characters.");
                _StateReason = value;
            }
        }

        /// <summary>
        /// When the state was last changed, in UTC; null when it never changed.
        /// </summary>
        public DateTime? StateChangedUtc { get; set; } = null;

        /// <summary>
        /// When a tenant in <see cref="TenantStateEnum.PendingDeletion"/> is purged, in UTC.
        /// </summary>
        public DateTime? DeletionScheduledUtc { get; set; } = null;

        /// <summary>
        /// IANA time zone in which the days of the tenant's Insights begin, such as "America/Los_Angeles". Null is UTC. Set it
        /// with PUT /api/v1/insights/time-zone.
        /// </summary>
        public string? TimeZone
        {
            get => _TimeZone;
            set => _TimeZone = String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Whether the tenant's users and tokens may authenticate: active and in the Active state.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool AllowsAccess => Active && State == TenantStateEnum.Active;

        /// <summary>
        /// Most characters in <see cref="StateReason"/>.
        /// </summary>
        public const int MaxStateReasonLength = 1024;

        /// <summary>
        /// Creation timestamp in UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last update timestamp in UTC.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        #endregion

        #region Private-Members

        private string _Id = Constants.IdGenerator.GenerateKSortable(Constants.TenantIdPrefix, 24);
        private string _Name = "My Tenant";
        private string? _StateReason = null;
        private string? _TimeZone = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public TenantMetadata()
        {
        }

        /// <summary>
        /// Instantiate with name.
        /// </summary>
        /// <param name="name">Tenant name.</param>
        public TenantMetadata(string name)
        {
            Name = name;
        }

        #endregion
    }
}
