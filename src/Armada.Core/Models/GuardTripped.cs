namespace Armada.Core.Models
{
    using System;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// The guard.tripped event: a guard stopped something.
    /// </summary>
    public class GuardTripped
    {
        /// <summary>
        /// Event type.
        /// </summary>
        public const string EventType = "guard.tripped";

        /// <summary>
        /// Guard event id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Tenant id.
        /// </summary>
        [JsonIgnore]
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The guard.
        /// </summary>
        public GuardEnum Guard { get; set; } = GuardEnum.LineageWork;

        /// <summary>
        /// What it did.
        /// </summary>
        public GuardActionEnum Action { get; set; } = GuardActionEnum.Refuse;

        /// <summary>
        /// Lineage, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Employee, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Freeze it placed, or null.
        /// </summary>
        public string? FreezeId { get; set; } = null;

        /// <summary>
        /// The limit in force.
        /// </summary>
        public long Limit { get; set; } = 0;

        /// <summary>
        /// How much was used.
        /// </summary>
        public long Used { get; set; } = 0;

        /// <summary>
        /// Instantiate.
        /// </summary>
        public GuardTripped()
        {
        }

        /// <summary>
        /// Instantiate from a trip.
        /// </summary>
        /// <param name="trip">The trip.</param>
        /// <exception cref="ArgumentNullException">trip is null.</exception>
        public GuardTripped(GuardEvent trip)
        {
            ArgumentNullException.ThrowIfNull(trip);
            Id = trip.Id;
            TenantId = trip.TenantId;
            Guard = trip.Guard;
            Action = trip.Action;
            LineageId = trip.LineageId;
            EmployeeId = trip.EmployeeId;
            FreezeId = trip.FreezeId;
            Limit = trip.Limit;
            Used = trip.Used;
        }
    }
}
