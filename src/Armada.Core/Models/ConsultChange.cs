namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A consult that was made or changed state.
    /// </summary>
    public class ConsultChange
    {
        /// <summary>
        /// Consult ID.
        /// </summary>
        public string Id { get; set; } = String.Empty;

        /// <summary>
        /// Tenant ID.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// State.
        /// </summary>
        public ConsultStateEnum State { get; set; } = ConsultStateEnum.Queued;

        /// <summary>
        /// Who asked.
        /// </summary>
        public string AskerEmployeeId { get; set; } = String.Empty;

        /// <summary>
        /// Who answers.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Lineage.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// WebSocket event type.
        /// </summary>
        public const string EventType = "consult.changed";
    }
}
