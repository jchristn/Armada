namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// An escalation that was raised, passed up, answered or cancelled, as clients hear it.
    /// </summary>
    public class EscalationChange
    {
        /// <summary>
        /// Event type.
        /// </summary>
        public const string EventType = "escalation.changed";

        /// <summary>
        /// Id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// State.
        /// </summary>
        public EscalationStateEnum State { get; set; } = EscalationStateEnum.Open;

        /// <summary>
        /// Who it waits for, or who settled it.
        /// </summary>
        public EscalationLevelEnum Level { get; set; } = EscalationLevelEnum.Person;

        /// <summary>
        /// The employee it waits for, or null.
        /// </summary>
        public string? HolderEmployeeId { get; set; } = null;

        /// <summary>
        /// Lineage, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Mission, or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// The change of one record.
        /// </summary>
        /// <param name="record">Record.</param>
        /// <returns>The change.</returns>
        public static EscalationChange Of(Escalation record)
        {
            return new EscalationChange { Id = record.Id, TenantId = record.TenantId, State = record.State, Level = record.Level, HolderEmployeeId = record.HolderEmployeeId, LineageId = record.LineageId, MissionId = record.MissionId };
        }
    }
}
