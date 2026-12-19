namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// A limit that applies to an employee or a lineage, and where it comes from.
    /// </summary>
    public class GuardLimitInForce
    {
        /// <summary>
        /// Name of the setting, such as lineageWork.
        /// </summary>
        public string Setting { get; set; } = "";

        /// <summary>
        /// What the limit counts, such as per hour or days.
        /// </summary>
        public string Unit { get; set; } = "";

        /// <summary>
        /// Whether the guard is on.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// The limit.
        /// </summary>
        public long Limit { get; set; } = 0;

        /// <summary>
        /// Where the limit comes from.
        /// </summary>
        public GuardLimitScopeEnum Source { get; set; } = GuardLimitScopeEnum.Server;

        /// <summary>
        /// The tenant, employee or lineage it is set on, or null for the server.
        /// </summary>
        public string? SourceId { get; set; } = null;

        /// <summary>
        /// How much is used now, or null when this guard counts one act or one moment and nothing was asked about that it could count.
        /// </summary>
        public long? Used { get; set; } = null;
    }
}
