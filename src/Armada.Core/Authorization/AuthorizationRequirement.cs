namespace Armada.Core.Authorization
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// The explicit authorization requirement declared for one REST route (method plus route template) or one MCP
    /// tool: the resource type and operation it performs, and the permission level a caller needs.
    /// </summary>
    public sealed class AuthorizationRequirement
    {
        #region Public-Members

        /// <summary>
        /// Resource type the route or tool acts on (for example Fleet, Mission, Server).
        /// </summary>
        public string ResourceType { get; }

        /// <summary>
        /// Operation performed on the resource type.
        /// </summary>
        public ResourceOperationEnum Operation { get; }

        /// <summary>
        /// Permission level the caller must hold.
        /// </summary>
        public PermissionLevel Level { get; }

        /// <summary>
        /// Person-only acts that the operation performs, always or for some arguments. Read from <see cref="PersonOnlyActs"/>.
        /// </summary>
        public IReadOnlyList<PersonOnlyOperation> PersonOnly { get; } = Array.Empty<PersonOnlyOperation>();

        /// <summary>
        /// What calling the tool does, or null for a route or for a tool with no declaration.
        /// </summary>
        public ToolActionClassEnum? ActionClass { get; } = null;

        /// <summary>
        /// Which kind of caller the tool is for.
        /// </summary>
        public ToolAudienceEnum Audience { get; } = ToolAudienceEnum.Anyone;

        /// <summary>
        /// Authority an employee needs for the tool, or null when no kind covers it.
        /// </summary>
        public AuthorityKindEnum? Authority { get; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="resourceType">Resource type.</param>
        /// <param name="operation">Operation.</param>
        /// <param name="level">Required permission level.</param>
        /// <exception cref="ArgumentNullException">Thrown when the resource type is null or empty.</exception>
        public AuthorizationRequirement(string resourceType, ResourceOperationEnum operation, PermissionLevel level)
        {
            if (String.IsNullOrEmpty(resourceType)) throw new ArgumentNullException(nameof(resourceType));
            ResourceType = resourceType;
            Operation = operation;
            Level = level;
        }

        internal AuthorizationRequirement(
            string resourceType,
            ResourceOperationEnum operation,
            PermissionLevel level,
            IReadOnlyList<PersonOnlyOperation> personOnly,
            ToolActionClassEnum? actionClass = null,
            ToolAudienceEnum audience = ToolAudienceEnum.Anyone,
            AuthorityKindEnum? authority = null) : this(resourceType, operation, level)
        {
            PersonOnly = personOnly ?? throw new ArgumentNullException(nameof(personOnly));
            ActionClass = actionClass;
            Audience = audience;
            Authority = authority;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Human-readable form, for example "Fleet:Read (Authenticated)".
        /// </summary>
        /// <returns>String.</returns>
        public override string ToString()
        {
            return ResourceType + ":" + Operation + " (" + Level + ")";
        }

        #endregion
    }
}
