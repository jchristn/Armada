namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using ArmadaConstants = Armada.Core.Constants;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Registers MCP tools for persona CRUD operations.
    /// </summary>
    public static class McpPersonaTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private static readonly object _PrioritySchema = new
        {
            type = "array",
            description = "Ordered captain classes (at most 256); at least one field per entry. Empty clears the hierarchy.",
            items = new
            {
                type = "object",
                properties = new
                {
                    captainId = new { type = "string", minLength = 1, maxLength = 1024, description = "Exact captain id (cpt_ prefix)" },
                    loginId = new { type = "string", minLength = 1, maxLength = 1024, description = "Exact runtime login id (rlg_ prefix); AND with the other fields" },
                    runtime = new { type = "string", @enum = Enum.GetNames<AgentRuntimeEnum>() },
                    model = new { type = "string", minLength = 1, maxLength = 1024 },
                    endpoint = new { type = "string", minLength = 1, maxLength = 1024, description = "Mux endpoint name (runtime Mux) or exact managed inference endpoint ID (runtime ApiEndpoint; matches captain ModelEndpointId)" },
                    minimumTier = new { type = "string", @enum = Enum.GetNames<CaptainTierEnum>() }
                }
            }
        };

        /// <summary>
        /// JSON schema of a persona captain priority list, shared with the persona priority preview tool.
        /// </summary>
        internal static object PrioritySchema => _PrioritySchema;

        private static readonly object _LadderSchema = new
        {
            type = "array",
            description = "Escalation ladder (RS-5.6): captain classes, lowest rung first (at most 256), that a work stage moves up when its captain cannot finish; at least one field per entry. Empty clears it, and escalation then needs a strictly higher tier.",
            items = new
            {
                type = "object",
                properties = new
                {
                    captainId = new { type = "string", minLength = 1, maxLength = 1024, description = "Exact captain id (cpt_ prefix)" },
                    loginId = new { type = "string", minLength = 1, maxLength = 1024, description = "Exact runtime login id (rlg_ prefix); AND with the other fields" },
                    runtime = new { type = "string", @enum = Enum.GetNames<AgentRuntimeEnum>() },
                    model = new { type = "string", minLength = 1, maxLength = 1024 },
                    endpoint = new { type = "string", minLength = 1, maxLength = 1024, description = "Mux endpoint name (runtime Mux) or exact managed inference endpoint ID (runtime ApiEndpoint; matches captain ModelEndpointId)" },
                    minimumTier = new { type = "string", @enum = Enum.GetNames<CaptainTierEnum>() }
                }
            }
        };

        /// <summary>
        /// Registers persona MCP tools with the server.
        /// </summary>
        /// <param name="register">Delegate to register each tool.</param>
        /// <param name="database">Database driver for persona data access.</param>
        public static void Register(RegisterToolDelegate register, DatabaseDriver database)
        {
            PersonaWriteService writes = new PersonaWriteService(database);
            register(
                "create_persona",
                "Create a new persona with a name and prompt template reference",
                new
                {
                    type = "object",
                    properties = new
                    {
                        name = new { type = "string", description = "Persona name (e.g. 'Worker', 'Architect', 'Judge')" },
                        description = new { type = "string", description = "Human-readable description of what this persona does" },
                        promptTemplateName = new { type = "string", description = "Prompt template name for this persona (references PromptTemplate.Name)" },
                        defaultCaptainId = new { type = "string", description = "Optional default (preferred) captain id (cpt_ prefix) for this persona" },
                        scope = new { type = "string", @enum = Enum.GetNames<ScopeEnum>(), description = "Ownership: UserSpecific (only you) or TenantWide; a regular user can create only UserSpecific personas, and only an administrator can change it on update" },
                        captainPriorities = _PrioritySchema,
                        escalationLadder = _LadderSchema,
                        priorityAvailability = new { type = "string", @enum = Enum.GetNames<PersonaPriorityAvailabilityEnum>() },
                        priorityExhaustion = new { type = "string", @enum = Enum.GetNames<PersonaPriorityExhaustionEnum>() },
                        selectionStrategy = new { type = "string", @enum = Enum.GetNames<CaptainSelectionStrategyEnum>(), description = "Selection strategy for this persona; MostRemainingAllowance is Lowest usage per login, MostUsedAllowance is Drain one login first. Omit for the server setting" },
                        firstResponseTimeoutMs = new { type = new[] { "integer", "null" }, description = "First-response timeout for this persona's stages in milliseconds, 1000 to 1800000; null inherits from the captain, endpoint or server" },
                        stageBudgetMinutes = new { type = new[] { "integer", "null" }, description = "Run-time budget for this persona's stages in minutes, 1 to 1440; null inherits" },
                        overrunAction = new { type = new[] { "string", "null" }, @enum = Enum.GetNames<StageOverrunActionEnum>().Cast<object?>().Append(null).ToArray(), description = "What happens when a stage overruns; null inherits (server default RerouteThenEscalate)" }
                    },
                    required = new[] { "name", "promptTemplateName" }
                },
                async (args) =>
                {
                    PersonaArgs request = JsonSerializer.Deserialize<PersonaArgs>(args!.Value, _JsonOptions)!;
                    if (String.IsNullOrEmpty(request.Name)) return (object)McpToolError.InvalidArgument("name is required");
                    if (String.IsNullOrEmpty(request.PromptTemplateName)) return (object)McpToolError.InvalidArgument("promptTemplateName is required");

                    Persona persona = new Persona(request.Name, request.PromptTemplateName);
                    if (request.Description != null) persona.Description = request.Description;
                    persona.DefaultCaptainId = String.IsNullOrEmpty(request.DefaultCaptainId) ? null : request.DefaultCaptainId;
                    if (request.CaptainPriorities != null) persona.CaptainPriorities = request.CaptainPriorities;
                    if (request.EscalationLadder != null) persona.EscalationLadder = request.EscalationLadder;
                    if (request.PriorityAvailability.HasValue) persona.PriorityAvailability = request.PriorityAvailability.Value;
                    if (request.PriorityExhaustion.HasValue) persona.PriorityExhaustion = request.PriorityExhaustion.Value;
                    persona.SelectionStrategy = request.SelectionStrategy;
                    try
                    {
                        persona.FirstResponseTimeoutMs = request.FirstResponseTimeoutMs;
                        persona.StageBudgetMinutes = request.StageBudgetMinutes;
                    }
                    catch (ArgumentOutOfRangeException)
                    {
                        return (object)McpToolError.InvalidArgument("firstResponseTimeoutMs must be between 1000 and 1800000 and stageBudgetMinutes between 1 and 1440");
                    }
                    persona.OverrunAction = request.OverrunAction;
                    if (request.Scope.HasValue) persona.Scope = request.Scope.Value;
                    return ToToolResult(await writes.CreateAsync(McpToolHelpers.ResolveCallerContext(), persona).ConfigureAwait(false));
                });

            register(
                "get_persona",
                "Get a persona by name",
                new
                {
                    type = "object",
                    properties = new
                    {
                        name = new { type = "string", description = "Persona name" }
                    },
                    required = new[] { "name" }
                },
                async (args) =>
                {
                    PersonaArgs request = JsonSerializer.Deserialize<PersonaArgs>(args!.Value, _JsonOptions)!;
                    string name = request.Name;
                    if (String.IsNullOrEmpty(name)) return (object)McpToolError.InvalidArgument("name is required");
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    Persona? persona = await McpCallerScope.ReadPersonaAsync(database, caller, name).ConfigureAwait(false);
                    if (persona == null) return (object)McpToolError.NotFound("Persona not found: " + name);
                    return (object)persona;
                });

            register(
                "update_persona",
                "Update an existing persona's properties",
                new
                {
                    type = "object",
                    properties = new
                    {
                        name = new { type = "string", description = "Persona name (used to look up the persona)" },
                        description = new { type = "string", description = "New description" },
                        promptTemplateName = new { type = "string", description = "New prompt template name" },
                        defaultCaptainId = new { type = "string", description = "Default (preferred) captain id (cpt_ prefix) for this persona; an empty string clears it, and omitting it keeps it" },
                        scope = new { type = "string", @enum = Enum.GetNames<ScopeEnum>(), description = "Ownership: UserSpecific (only you) or TenantWide; a regular user can create only UserSpecific personas, and only an administrator can change it on update" },
                        captainPriorities = _PrioritySchema,
                        escalationLadder = _LadderSchema,
                        priorityAvailability = new { type = "string", @enum = Enum.GetNames<PersonaPriorityAvailabilityEnum>() },
                        priorityExhaustion = new { type = "string", @enum = Enum.GetNames<PersonaPriorityExhaustionEnum>() },
                        selectionStrategy = new { type = new[] { "string", "null" }, @enum = Enum.GetNames<CaptainSelectionStrategyEnum>().Cast<object?>().Append(null).ToArray(), description = "Selection strategy for this persona; MostRemainingAllowance is Lowest usage per login, MostUsedAllowance is Drain one login first. Omit to keep, null to return to the server setting" },
                        firstResponseTimeoutMs = new { type = new[] { "integer", "null" }, description = "First-response timeout for this persona's stages in milliseconds, 1000 to 1800000; null inherits from the captain, endpoint or server" },
                        stageBudgetMinutes = new { type = new[] { "integer", "null" }, description = "Run-time budget for this persona's stages in minutes, 1 to 1440; null inherits" },
                        overrunAction = new { type = new[] { "string", "null" }, @enum = Enum.GetNames<StageOverrunActionEnum>().Cast<object?>().Append(null).ToArray(), description = "What happens when a stage overruns; null inherits (server default RerouteThenEscalate)" }
                    },
                    required = new[] { "name" }
                },
                async (args) =>
                {
                    PersonaArgs request = JsonSerializer.Deserialize<PersonaArgs>(args!.Value, _JsonOptions)!;
                    if (String.IsNullOrEmpty(request.Name)) return (object)McpToolError.InvalidArgument("name is required");

                    PersonaUpdateRequest update = new PersonaUpdateRequest
                    {
                        Description = request.Description,
                        PromptTemplateName = request.PromptTemplateName,
                        DefaultCaptainId = request.DefaultCaptainId,
                        Scope = request.Scope,
                        CaptainPriorities = request.CaptainPriorities,
                        EscalationLadder = request.EscalationLadder,
                        PriorityAvailability = request.PriorityAvailability,
                        PriorityExhaustion = request.PriorityExhaustion,
                        SelectionStrategy = request.SelectionStrategy,
                        FirstResponseTimeoutMs = request.FirstResponseTimeoutMs,
                        StageBudgetMinutes = request.StageBudgetMinutes,
                        OverrunAction = request.OverrunAction
                    };
                    // Same rule as REST: the default captain changes only when the arguments carry it, and an empty string clears
                    // it (the schema takes a string, so MCP has no explicit null).
                    PersonaUpdateFieldPresence presence = PersonaUpdateFieldPresence.FromJson(JsonSerializer.Serialize(args!.Value), _JsonOptions);
                    bool hasDefaultCaptain = presence.HasDefaultCaptainId;
                    presence.ApplyTo(update);
                    return ToToolResult(await writes.UpdateAsync(McpToolHelpers.ResolveCallerContext(), request.Name, update, hasDefaultCaptain).ConfigureAwait(false));
                });

            register(
                "delete_persona",
                "Delete a persona by name. Built-in personas cannot be deleted.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        name = new { type = "string", description = "Persona name" }
                    },
                    required = new[] { "name" }
                },
                async (args) =>
                {
                    PersonaArgs request = JsonSerializer.Deserialize<PersonaArgs>(args!.Value, _JsonOptions)!;
                    string name = request.Name;
                    if (String.IsNullOrEmpty(name)) return (object)McpToolError.InvalidArgument("name is required");
                    PersonaWriteResult deleted = await writes.DeleteAsync(McpToolHelpers.ResolveCallerContext(), name).ConfigureAwait(false);
                    if (deleted.Status != PersonaWriteStatusEnum.Ok) return ToToolResult(deleted);
                    return (object)new { Status = "deleted", Name = name };
                });
        }
    
        private static object ToToolResult(PersonaWriteResult result)
        {
            switch (result.Status)
            {
                case PersonaWriteStatusEnum.Ok: return result.Persona!;
                case PersonaWriteStatusEnum.NotFound: return McpToolError.NotFound(result.Message);
                case PersonaWriteStatusEnum.Forbidden: return McpToolError.Forbidden(result.Message);
                default: return McpToolError.InvalidArgument(result.Message);
            }
        }
}
}
