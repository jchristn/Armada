namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A hold on an employee, a subtree, a lineage, the tenant or the server. Work in its scope does not start until it is released.
    /// </summary>
    public class Freeze
    {
        /// <summary>
        /// Freeze id (frz_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.FreezeIdPrefix, 24);

        /// <summary>
        /// Tenant id, or null for a freeze of the server.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// What it holds.
        /// </summary>
        public FreezeScopeEnum Scope { get; set; } = FreezeScopeEnum.Tenant;

        /// <summary>
        /// Employee or lineage it holds, or null for the tenant and the server.
        /// </summary>
        public string? ScopeId { get; set; } = null;

        /// <summary>
        /// Why it was placed.
        /// </summary>
        public string Reason { get; set; } = "";

        /// <summary>
        /// Whether work that was running was cancelled.
        /// </summary>
        public bool Cancel { get; set; } = false;

        /// <summary>
        /// Who placed it.
        /// </summary>
        public FreezePlacerEnum PlacedBy { get; set; } = FreezePlacerEnum.Person;

        /// <summary>
        /// The person who placed it, or whose employee did, or null for a guard.
        /// </summary>
        public string? PlacedByUserId { get; set; } = null;

        /// <summary>
        /// The employee that placed it, or null.
        /// </summary>
        public string? PlacedByEmployeeId { get; set; } = null;

        /// <summary>
        /// The guard that placed it, or null.
        /// </summary>
        public GuardEnum? Guard { get; set; } = null;

        /// <summary>
        /// The budget that placed it (bdg_), or null.
        /// </summary>
        public string? BudgetId { get; set; } = null;

        /// <summary>
        /// Client it was placed from, such as Rest, Mcp or WebSocket.
        /// </summary>
        public string? PlacedFrom { get; set; } = null;

        /// <summary>
        /// When it was placed (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it was released (UTC), or null.
        /// </summary>
        public DateTime? ReleasedUtc { get; set; } = null;

        /// <summary>
        /// The person who released it, or null.
        /// </summary>
        public string? ReleasedByUserId { get; set; } = null;

        /// <summary>
        /// Client it was released from, or null.
        /// </summary>
        public string? ReleasedFrom { get; set; } = null;

        /// <summary>
        /// Why it was released, or null.
        /// </summary>
        public string? ReleaseReason { get; set; } = null;

        /// <summary>
        /// For a lineage, the title of the first work in it, for the people who may open it. It is read with the freeze and not stored.
        /// </summary>
        public string? SubjectTitle { get; set; } = null;

        /// <summary>
        /// Pieces of work it keeps from starting or landing, filled in by the list and null otherwise.
        /// </summary>
        public int? HeldCount { get; set; } = null;

        /// <summary>
        /// Pieces of work in its scope that still run, filled in by the list and null otherwise.
        /// </summary>
        public int? RunningCount { get; set; } = null;

        /// <summary>
        /// Whether the caller may release it, filled in when it is read through the API while it holds, and null otherwise.
        /// </summary>
        public bool? MayRelease { get; set; } = null;

        /// <summary>
        /// Whether it still holds.
        /// </summary>
        public FreezeStateEnum State => ReleasedUtc.HasValue ? FreezeStateEnum.Released : FreezeStateEnum.Active;
    }
}
