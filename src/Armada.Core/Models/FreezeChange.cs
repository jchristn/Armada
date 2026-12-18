namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// The freeze.changed event: a freeze was placed or released.
    /// </summary>
    public class FreezeChange
    {
        /// <summary>
        /// Event type.
        /// </summary>
        public const string EventType = "freeze.changed";

        /// <summary>
        /// Freeze id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Tenant id, or null for a freeze of the server.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// What it holds.
        /// </summary>
        public FreezeScopeEnum Scope { get; set; } = FreezeScopeEnum.Tenant;

        /// <summary>
        /// Employee or lineage it holds, or null.
        /// </summary>
        public string? ScopeId { get; set; } = null;

        /// <summary>
        /// Whether it still holds.
        /// </summary>
        public FreezeStateEnum State { get; set; } = FreezeStateEnum.Active;

        /// <summary>
        /// Instantiate.
        /// </summary>
        public FreezeChange()
        {
        }

        /// <summary>
        /// Instantiate from a freeze.
        /// </summary>
        /// <param name="freeze">Freeze.</param>
        /// <exception cref="ArgumentNullException">freeze is null.</exception>
        public FreezeChange(Freeze freeze)
        {
            ArgumentNullException.ThrowIfNull(freeze);
            Id = freeze.Id;
            TenantId = freeze.TenantId;
            Scope = freeze.Scope;
            ScopeId = freeze.ScopeId;
            State = freeze.State;
        }
    }
}
