namespace Armada.Core.Authorization
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// What Armada knows about one authority kind.
    /// </summary>
    public sealed class AuthorityKindDefinition
    {
        /// <summary>
        /// The kind.
        /// </summary>
        public AuthorityKindEnum Kind { get; init; }

        /// <summary>
        /// What an employee that holds it may do, as the end of "may".
        /// </summary>
        public string Text { get; init; } = "";

        /// <summary>
        /// Permission a person needs to do the act, and so to grant the kind.
        /// </summary>
        public PermissionLevel GrantorLevel { get; init; } = PermissionLevel.TenantAdmin;

        /// <summary>
        /// Scope kinds an item may carry.
        /// </summary>
        public IReadOnlyList<AuthorityScopeKindEnum> Scopes { get; init; } = Array.Empty<AuthorityScopeKindEnum>();

        /// <summary>
        /// Scope kinds of which an item must carry at least one, so that a wide grant is written out with the value *. Empty
        /// when the kind needs no place.
        /// </summary>
        public IReadOnlyList<AuthorityScopeKindEnum> RequiredScopes { get; init; } = Array.Empty<AuthorityScopeKindEnum>();

        /// <summary>
        /// Whether an item may limit the work it has running at once.
        /// </summary>
        public bool HasParallelLimit { get; init; } = false;

        /// <summary>
        /// Whether an item may limit the employees below its holder, in number and in levels.
        /// </summary>
        public bool HasTreeLimits { get; init; } = false;

        /// <summary>
        /// Whether an item may allow the act after untrusted content was read, and may carry a rate per channel (AG-8.18).
        /// </summary>
        public bool HasOutwardLimits { get; init; } = false;

        /// <summary>
        /// Whether an item may carry a rate per channel and nothing else of the outward limits (AG-16.6).
        /// </summary>
        public bool HasPostRate { get; init; } = false;

        /// <summary>
        /// Plan item that brings the kind's subject, before which the kind cannot be granted, or null.
        /// </summary>
        public string? ArrivesWith { get; init; } = null;

        /// <summary>
        /// How the kind is held when not as an authority item, such as UseToolServer through tool grants (AG-6.10), or null.
        /// Such a kind is never granted as an item.
        /// </summary>
        public string? HeldThrough { get; init; } = null;
    }
}
