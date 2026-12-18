namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Filters of the freeze list.
    /// </summary>
    public class FreezeCriteria
    {
        /// <summary>
        /// Freezes in this state.
        /// </summary>
        public FreezeStateEnum? State { get; set; } = null;

        /// <summary>
        /// Freezes of this kind of scope.
        /// </summary>
        public FreezeScopeEnum? Scope { get; set; } = null;

        /// <summary>
        /// Freezes of this employee or lineage.
        /// </summary>
        public string? ScopeId { get; set; } = null;

        /// <summary>
        /// Freezes placed by this kind of actor.
        /// </summary>
        public FreezePlacerEnum? PlacedBy { get; set; } = null;
    }
}
