namespace Armada.Core.Authorization
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What a caller asks for: one call of a tool, a route or a command.
    /// </summary>
    public sealed class AuthorityAct
    {
        #region Public-Members

        /// <summary>
        /// Where it is called.
        /// </summary>
        public PersonOnlySurfaceEnum Surface { get; }

        /// <summary>
        /// Tool or command name, or method and template of a route.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// The declaration, or null when there is none.
        /// </summary>
        public AuthorizationRequirement? Requirement { get; }

        /// <summary>
        /// Arguments or body as JSON text, or null.
        /// </summary>
        public string? Json { get; }

        /// <summary>
        /// The person-only act that this call performs, or null.
        /// </summary>
        public PersonOnlyAct? PersonOnly { get; }

        /// <summary>
        /// Whether the call names an argument that the tool does not take. Nothing such a call says about its place can be
        /// believed, so no authority covers it.
        /// </summary>
        public bool NamesUndeclared { get; set; } = false;

        /// <summary>
        /// Whether the act runs a command on a Harbor's host.
        /// </summary>
        public bool RunsOnHarbor { get; private set; } = false;

        /// <summary>
        /// The person who owns the Harbor the act runs a command on, or null when the Harbor has no owner or the act runs
        /// nothing on a Harbor.
        /// </summary>
        public string? HarborOwnerUserId { get; private set; } = null;

        #endregion

        #region Constructors-and-Factories

        private AuthorityAct(PersonOnlySurfaceEnum surface, string name, AuthorizationRequirement? requirement, PersonOnlyAct? personOnly, string? json)
        {
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            Surface = surface;
            Name = name;
            Requirement = requirement;
            PersonOnly = personOnly;
            Json = json;
        }

        /// <summary>
        /// A call of an MCP tool.
        /// </summary>
        /// <param name="toolName">Tool name.</param>
        /// <param name="json">Arguments as JSON text, or null.</param>
        /// <returns>The act.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the name is null or empty.</exception>
        public static AuthorityAct ForTool(string toolName, string? json)
        {
            McpToolAuthorizationRegistry.TryGet(toolName, out AuthorizationRequirement? requirement);
            return new AuthorityAct(PersonOnlySurfaceEnum.Tool, toolName, requirement, PersonOnlyActs.Match(PersonOnlyActs.ForTool(toolName), json), json);
        }

        /// <summary>
        /// A request to a REST route.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="template">Route template.</param>
        /// <param name="json">Body, or null.</param>
        /// <returns>The act.</returns>
        public static AuthorityAct ForRoute(string method, string template, string? json)
        {
            RouteAuthorizationRegistry.TryGetByTemplate(method, template, out AuthorizationRequirement? requirement);
            return new AuthorityAct(PersonOnlySurfaceEnum.Route, (method ?? String.Empty).ToUpperInvariant() + " " + template, requirement,
                PersonOnlyActs.Match(PersonOnlyActs.ForRoute(method!, template), json), json);
        }

        /// <summary>
        /// A WebSocket command that has no route.
        /// </summary>
        /// <param name="command">Command name.</param>
        /// <param name="requirement">What the command needs.</param>
        /// <param name="json">Request as JSON text, or null.</param>
        /// <returns>The act.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the name is null or empty.</exception>
        public static AuthorityAct ForCommand(string command, AuthorizationRequirement requirement, string? json)
        {
            return new AuthorityAct(PersonOnlySurfaceEnum.Command, command, requirement, PersonOnlyActs.Match(PersonOnlyActs.ForCommand(command), json), json);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Mark the act as one that runs a command on a Harbor's host. Only the Harbor's owner or a server administrator
        /// may do that, whatever else the caller's role allows.
        /// </summary>
        /// <param name="ownerUserId">The person who owns the Harbor, or null when it has none.</param>
        /// <returns>This act.</returns>
        public AuthorityAct OnHarbor(string? ownerUserId)
        {
            RunsOnHarbor = true;
            HarborOwnerUserId = String.IsNullOrEmpty(ownerUserId) ? null : ownerUserId;
            return this;
        }

        #endregion
    }
}
