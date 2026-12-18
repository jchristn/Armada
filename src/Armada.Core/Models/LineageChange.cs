namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// The lineage.changed event: a lineage was opened, frozen, released, closed or opened again.
    /// </summary>
    public class LineageChange
    {
        /// <summary>
        /// Event type.
        /// </summary>
        public const string EventType = "lineage.changed";

        /// <summary>
        /// Lineage id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Root lineage id.
        /// </summary>
        public string RootLineageId { get; set; } = "";

        /// <summary>
        /// The state it has now.
        /// </summary>
        public LineageStateEnum State { get; set; } = LineageStateEnum.Open;

        /// <summary>
        /// Instantiate.
        /// </summary>
        public LineageChange()
        {
        }

        /// <summary>
        /// Instantiate from a lineage.
        /// </summary>
        /// <param name="lineage">Lineage.</param>
        /// <exception cref="ArgumentNullException">lineage is null.</exception>
        public LineageChange(Lineage lineage)
        {
            ArgumentNullException.ThrowIfNull(lineage);
            Id = lineage.Id;
            TenantId = lineage.TenantId;
            RootLineageId = lineage.RootLineageId;
            State = lineage.State;
        }
    }
}
