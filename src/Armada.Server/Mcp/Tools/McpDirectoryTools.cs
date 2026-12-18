namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// MCP tools for the directory, Agent Cards, skills and team connections (AG-3.8 to AG-3.11). The services decide what a
    /// caller may see and change. The lists are the enumerate types skills and team_connections.
    /// </summary>
    public static class McpDirectoryTools
    {
        #region Public-Members

        /// <summary>
        /// What find_employees says about itself; the directory section of every employee prompt points here.
        /// </summary>
        public const string FindEmployeesDescription = "Search the directory: find employees by duty, skill, tag or words, across your whole organization, the shared employees and the teams connected to yours. Each match says how to reach it: Direct (your manager, your reports, a connected team or a shared employee: give it work or ask it), or ThroughManager (ask the common manager named in via). Use it before you guess who owns something or give work to anyone; read one's Agent Card with get_agent_card.";

        #endregion

        #region Private-Members

        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        private static readonly object _EmployeeId = new { type = "string", description = "Employee ID (emp_ prefix)" };
        private static readonly object _SkillId = new { type = "string", description = "Skill ID (skl_ prefix)" };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="directory">Directory service.</param>
        /// <param name="cards">Agent Card service.</param>
        /// <param name="skills">Skill service.</param>
        /// <param name="connections">Team connection service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, EmployeeDirectoryService directory, AgentCardService cards, SkillService skills, TeamConnectionService connections)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(directory);
            ArgumentNullException.ThrowIfNull(cards);
            ArgumentNullException.ThrowIfNull(skills);
            ArgumentNullException.ThrowIfNull(connections);

            object reach = new { type = "string", @enum = Enum.GetNames<SkillReachEnum>(), description = "Who has the skill without attaching it: Tenant (everyone; a person's to write), Subtree (employeeId and everyone below it) or Employee (employeeId alone)" };
            object skillFields = new
            {
                skillId = _SkillId,
                name = new { type = "string" },
                description = new { type = "string" },
                category = new { type = "string", description = "Also a tag the directory finds" },
                content = new { type = "string", description = "What the employee reads, in markdown" },
                active = new { type = "boolean" },
                reach,
                employeeId = new { type = "string", description = "The employee a Subtree or Employee skill reaches (emp_ prefix). An employee writes skills for those below it only." }
            };

            register("find_employees", FindEmployeesDescription,
                new
                {
                    type = "object",
                    properties = new
                    {
                        duty = new { type = "string", @enum = Enum.GetNames<DutyEnum>() },
                        skill = new { type = "string", description = "Skill ID or name" },
                        tag = new { type = "string", description = "A duty or a skill category, lowercase" },
                        text = new { type = "string", description = "Words that must all appear in the name, handle, title or description" },
                        from = new { type = "string", description = "For a person: the employee to measure reach from" },
                        maxResults = McpPagingSchema.MaxResults(100),
                        skip = McpPagingSchema.Skip,
                        continuationToken = McpPagingSchema.ContinuationToken
                    }
                },
                async args =>
                {
                    DirectoryToolArgs request = Read(args);
                    DirectorySearchRequest query = request.ApplyTo(new DirectorySearchRequest());
                    query.Duty = request.Duty;
                    query.Skill = request.Skill;
                    query.Tag = request.Tag;
                    query.Text = request.Text;
                    query.From = request.From;
                    return await directory.SearchAsync(McpToolHelpers.ResolveCallerContext(), query, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("get_agent_card",
                "Read an employee's Agent Card: what it does, a skill per duty and per skill it has with examples, and the card's lint. Find employees first with find_employees.",
                new { type = "object", properties = new { employeeId = new { type = "string", description = "Employee ID (emp_ prefix) or handle" } }, required = new[] { "employeeId" } },
                async args =>
                {
                    DirectoryToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.EmployeeId)) return McpToolError.InvalidArgument("employeeId is required");
                    return await cards.ReadAsync(McpToolHelpers.ResolveCallerContext(), request.EmployeeId, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("update_agent_card",
                "Write over the Agent Card of an employee below you (a person: one they may edit). Replaces every override: description, documentationUrl, iconUrl, providerOrganization, providerUrl, defaultInputModes, defaultOutputModes, and skills (by the Id of a generated skill such as duty-build, with name, description, tags, examples or hidden; a new Id adds a skill). Send none to restore the generated card.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        employeeId = _EmployeeId,
                        description = new { type = "string" },
                        documentationUrl = new { type = "string" },
                        iconUrl = new { type = "string" },
                        providerOrganization = new { type = "string" },
                        providerUrl = new { type = "string" },
                        defaultInputModes = new { type = "array", items = new { type = "string" }, maxItems = 16 },
                        defaultOutputModes = new { type = "array", items = new { type = "string" }, maxItems = 16 },
                        skills = new
                        {
                            type = "array",
                            maxItems = AgentCardOverrides.MaxSkills,
                            items = new
                            {
                                type = "object",
                                properties = new
                                {
                                    id = new { type = "string" },
                                    name = new { type = "string" },
                                    description = new { type = "string" },
                                    tags = new { type = "array", items = new { type = "string" }, maxItems = 32 },
                                    examples = new { type = "array", items = new { type = "string" }, maxItems = 16 },
                                    hidden = new { type = "boolean" }
                                },
                                required = new[] { "id" }
                            }
                        }
                    },
                    required = new[] { "employeeId" }
                },
                async args =>
                {
                    DirectoryToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.EmployeeId)) return McpToolError.InvalidArgument("employeeId is required");
                    AgentCardOverrides overrides = new AgentCardOverrides
                    {
                        Description = request.Description,
                        DocumentationUrl = request.DocumentationUrl,
                        IconUrl = request.IconUrl,
                        ProviderOrganization = request.ProviderOrganization,
                        ProviderUrl = request.ProviderUrl,
                        DefaultInputModes = request.DefaultInputModes,
                        DefaultOutputModes = request.DefaultOutputModes,
                        Skills = request.Skills ?? new List<AgentCardSkillOverride>()
                    };
                    return await cards.UpdateAsync(McpToolHelpers.ResolveCallerContext(), request.EmployeeId, overrides, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("create_skill",
                "Create a skill. As an employee, write it for those below you: reach Subtree or Employee and employeeId one of them; they read it in their prompt and their Agent Card lists it.",
                new { type = "object", properties = skillFields, required = new[] { "name", "content" } },
                async args =>
                {
                    DirectoryToolArgs request = Read(args);
                    Skill skill = new Skill
                    {
                        Name = request.Name ?? "",
                        Description = request.Description,
                        Category = request.Category,
                        Content = request.Content ?? "",
                        Active = request.Active ?? true,
                        Reach = request.Reach ?? (String.IsNullOrWhiteSpace(request.EmployeeId) ? SkillReachEnum.Tenant : SkillReachEnum.Subtree),
                        ReachEmployeeId = request.EmployeeId
                    };
                    return await skills.CreateAsync(McpToolHelpers.ResolveCallerContext(), skill, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("update_skill",
                "Change a skill. Omitted fields stay. An employee changes only skills that reach employees below it.",
                new { type = "object", properties = skillFields, required = new[] { "skillId" } },
                async args =>
                {
                    DirectoryToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.SkillId)) return McpToolError.InvalidArgument("skillId is required");
                    Armada.Core.Models.AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    Skill? existing = await skills.ReadAsync(caller, request.SkillId, McpToolHelpers.CallToken).ConfigureAwait(false);
                    if (existing == null) return McpToolError.NotFound("Skill not found: " + request.SkillId + ". List the skills with enumerate entityType skills.");
                    existing.Name = request.Name ?? existing.Name;
                    existing.Description = request.Description ?? existing.Description;
                    existing.Category = request.Category ?? existing.Category;
                    existing.Content = request.Content ?? existing.Content;
                    existing.Active = request.Active ?? existing.Active;
                    existing.Reach = request.Reach ?? existing.Reach;
                    existing.ReachEmployeeId = request.EmployeeId ?? existing.ReachEmployeeId;
                    return await skills.UpdateAsync(caller, existing.Id, existing, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("delete_skill",
                "Delete a skill and take it off every employee. An employee deletes only skills that reach employees below it; name that employee in employeeId.",
                new { type = "object", properties = new { skillId = _SkillId, employeeId = _EmployeeId }, required = new[] { "skillId" } },
                async args =>
                {
                    DirectoryToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.SkillId)) return McpToolError.InvalidArgument("skillId is required");
                    await skills.DeleteAsync(McpToolHelpers.ResolveCallerContext(), request.SkillId, McpToolHelpers.CallToken).ConfigureAwait(false);
                    return new { deleted = request.SkillId };
                });

            register("connect_teams",
                "Join two teams, the subtrees under two employees, so that their employees reach each other directly. As their common manager you connect teams below you; across organizations a person does.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        firstEmployeeId = new { type = "string", description = "Top of one team (emp_ prefix)" },
                        secondEmployeeId = new { type = "string", description = "Top of the other team (emp_ prefix)" },
                        reason = new { type = "string", description = "Why" }
                    },
                    required = new[] { "firstEmployeeId", "secondEmployeeId" }
                },
                async args =>
                {
                    DirectoryToolArgs request = Read(args);
                    TeamConnectionRequest body = new TeamConnectionRequest { FirstEmployeeId = request.FirstEmployeeId ?? "", SecondEmployeeId = request.SecondEmployeeId ?? "", Reason = request.Reason };
                    return await connections.CreateAsync(McpToolHelpers.ResolveCallerContext(), body, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("disconnect_teams",
                "Remove a team connection. List them with enumerate entityType team_connections.",
                new { type = "object", properties = new { teamConnectionId = new { type = "string", description = "Team connection ID (tcn_ prefix)" } }, required = new[] { "teamConnectionId" } },
                async args =>
                {
                    DirectoryToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.TeamConnectionId)) return McpToolError.InvalidArgument("teamConnectionId is required");
                    return await connections.DeleteAsync(McpToolHelpers.ResolveCallerContext(), request.TeamConnectionId, McpToolHelpers.CallToken).ConfigureAwait(false);
                });
        }

        #endregion

        #region Private-Methods

        private static DirectoryToolArgs Read(JsonElement? args)
        {
            return args.HasValue ? JsonSerializer.Deserialize<DirectoryToolArgs>(args.Value, _JsonOptions) ?? new DirectoryToolArgs() : new DirectoryToolArgs();
        }

        #endregion
    }
}
