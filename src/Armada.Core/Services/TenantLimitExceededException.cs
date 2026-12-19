namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Thrown when creating something would take a tenant over one of its entitlements (2.0.0). REST answers 409
    /// Conflict with <see cref="ErrorCode"/> in Data.Code.
    /// </summary>
    public class TenantLimitExceededException : InvalidOperationException
    {
        #region Public-Members

        /// <summary>
        /// Stable machine-readable code carried by every limit error (REST Data.Code, MCP Code).
        /// </summary>
        public const string ErrorCode = "TenantLimitExceeded";

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; }

        /// <summary>
        /// Which limit.
        /// </summary>
        public TenantLimitKindEnum Kind { get; }

        /// <summary>
        /// The limit in effect.
        /// </summary>
        public int Limit { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="kind">Which limit.</param>
        /// <param name="limit">The limit in effect.</param>
        public TenantLimitExceededException(string tenantId, TenantLimitKindEnum kind, int limit)
            : base("This account's plan allows at most " + limit + " " + Label(kind) + ". Remove one or change the plan to add another.")
        {
            TenantId = tenantId ?? "";
            Kind = kind;
            Limit = limit;
        }

        #endregion

        #region Private-Methods

        private static string Label(TenantLimitKindEnum kind)
        {
            switch (kind)
            {
                case TenantLimitKindEnum.Users: return "users";
                case TenantLimitKindEnum.Captains: return "captains";
                case TenantLimitKindEnum.Harbors: return "Harbors";
                case TenantLimitKindEnum.Vessels: return "vessels";
                case TenantLimitKindEnum.Employees: return "employees besides the built-in ones";
                case TenantLimitKindEnum.Executives: return "executives besides the built-in one";
                case TenantLimitKindEnum.ShadowReplays: return "missions replayed by shadow runs in 24 hours";
                case TenantLimitKindEnum.Peers: return "peers";
                case TenantLimitKindEnum.ToolServers: return "tool servers";
                case TenantLimitKindEnum.StandingOrders: return "standing orders, not counting drafts";
                case TenantLimitKindEnum.WakesPerDay: return "wakes in 24 hours";
                default: return kind.ToString().ToLowerInvariant();
            }
        }

        #endregion
    }
}
