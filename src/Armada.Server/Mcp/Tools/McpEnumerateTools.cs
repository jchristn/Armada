namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.ApiSurface;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Chat;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Registers the MCP enumerate tool for paginated, filtered entity browsing.
    /// </summary>
    public static class McpEnumerateTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        /// <summary>
        /// What enumerate lists, by subject: the description of its entityType.
        /// </summary>
        public const string EntityTypes = "What to list. Work: voyages, missions, jobs, docks, merge_queue, check_runs, releases, deployments, incidents, objectives, events, artifacts (files that are not commits), scratch_workspaces. "
            + "Places: fleets, vessels, vessel_health, vessel_import_batch. Captains: captains, harbors, runtime_logins, model_endpoints, captain_selection_decision (needs missionId), captain_selection_candidate (needs decisionId). "
            + "Organization: memories, executives, employees, employee_revisions (needs employeeId), employee_templates, employee_template_library, hire_requests, team_connections, peers, trials, standing_orders, wakes, freezes, budgets, reports. "
            + "Talk: inbox (what needs you, most urgent first), conversations, conversation_folders (yours, as a tree), conversation_messages, conversation_tool_calls and proposals (each needs conversationId), agent_tasks, consults, messages, message_threads, escalations, disputes, findings. "
            + "History: lineages, guard_events, agent_audit (what runs did), reveals, secret_uses, blackbox (failures). Publishing: registries, publish_intents, propagations, outward_posts. "
            + "Configuration: prompt_templates, pipelines, playbooks, workflow_profiles, project_profiles, skills, runbooks, runbook_executions, fleet_action, fleet_action_run, fleet_action_run_target (needs runId), triggers, trigger_fires (needs triggerId), tool_servers, notification_endpoints, cli_permission_rules, cli_permission_requests, secrets (never a value), secret_grants, chat_connections, chat_links, chat_people, chat_posts (Slack and Teams)";

        // Owned (Category A) entities are enumerated through EnumerationScope.EnumerateScopedAsync using the
        // caller identity resolved from the authenticated MCP transport (McpToolHelpers.ResolveCallerContext),
        // so a regular caller sees only their own records. Configuration (Category B) entities remain
        // tenant-visible here; per-object ownership editing is enforced by their services/routes.

        /// <summary>
        /// Registers the enumerate MCP tool with the server.
        /// </summary>
        /// <param name="register">Delegate to register each tool.</param>
        /// <param name="database">Database driver for entity enumeration.</param>
        /// <param name="mergeQueue">Optional merge queue service for merge queue enumeration.</param>
        /// <param name="inbox">Optional inbox service, for entityType inbox.</param>
        /// <param name="cliPermissions">Optional CLI permission service, for entityTypes cli_permission_rules and cli_permission_requests.</param>
        /// <param name="blackBox">Optional black box service, for entityType blackbox.</param>
        /// <param name="selections">Shared authorized captain-selection inspection service.</param>
        /// <param name="runtimeLogins">Optional runtime login access, for entityType runtime_logins.</param>
        /// <param name="employees">Optional employee service, for entityTypes employees and employee_revisions.</param>
        /// <param name="freezes">Optional freeze service, for entityType freezes.</param>
        /// <param name="trials">Optional trial service, for entityType trials.</param>
        /// <param name="employeeTemplates">Optional template service, for entityTypes employee_templates and employee_template_library.</param>
        /// <param name="hiring">Optional hiring service, for entityType hire_requests.</param>
        /// <param name="budgets">Optional budget service, for entityType budgets.</param>
        /// <param name="lineages">Optional lineage service, for entityType lineages.</param>
        /// <param name="agentTasks">Optional task service, for entityType agent_tasks.</param>
        /// <param name="standingOrders">Optional standing order service, for entityTypes standing_orders and wakes.</param>
        /// <param name="findings">Optional finding service, for entityType findings.</param>
        /// <param name="agentAudit">Optional agent audit, for entityType agent_audit.</param>
        /// <param name="guards">Optional guard service, for entityType guard_events.</param>
        /// <param name="conversations">Optional conversation service, for entityTypes conversations, conversation_messages, conversation_tool_calls and proposals.</param>
        /// <param name="artifacts">Optional artifact service, for entityType artifacts.</param>
        /// <param name="scratchWorkspaces">Optional scratch workspaces, for entityType scratch_workspaces.</param>
        /// <param name="secretGrants">Optional secret grants, for entityType secret_grants.</param>
        /// <param name="publishing">Optional publishing access, for entityType propagations and outward_posts.</param>
        /// <param name="releasePipeline">Optional release pipeline, for entityType registries and publish_intents.</param>
        /// <param name="reports">Optional report service, for entityType reports.</param>
        /// <param name="consults">Optional consult service, for entityType consults.</param>
        /// <param name="agentMessages">Optional message service, for entityTypes messages and message_threads.</param>
        /// <param name="escalations">Optional escalation service, for entityType escalations.</param>
        /// <param name="disputes">Optional dispute service, for entityType disputes.</param>
        public static void Register(RegisterToolDelegate register, DatabaseDriver database, IMergeQueueService? mergeQueue = null, InboxService? inbox = null, CliPermissionService? cliPermissions = null, Armada.Core.BlackBox.IBlackBoxService? blackBox = null, CaptainSelectionAccessService? selections = null, RuntimeLoginAccessService? runtimeLogins = null, EmployeeService? employees = null, FreezeService? freezes = null, LineageService? lineages = null, AgentAuditService? agentAudit = null, ConversationService? conversations = null, AgentTaskService? agentTasks = null, TrialService? trials = null, Armada.Core.Services.Hiring.EmployeeTemplateService? employeeTemplates = null, Armada.Core.Services.Hiring.HiringService? hiring = null, ConsultService? consults = null, AgentMessageService? agentMessages = null, ManagerEscalationService? escalations = null, DisputeService? disputes = null, GuardService? guards = null, BudgetService? budgets = null, FindingService? findings = null, ArtifactService? artifacts = null, ScratchWorkspaceService? scratchWorkspaces = null, Armada.Core.Services.Secrets.SecretGrantService? secretGrants = null, Armada.Server.Publishing.PublishingAccess? publishing = null, Armada.Core.Services.Releases.ReleasePipelineService? releasePipeline = null, ReportService? reports = null, StandingOrderService? standingOrders = null)
        {
            register(
                "enumerate",
                "List anything Armada keeps, a page at a time. entityType names the collection; every other argument is a filter, and one that a collection does not take is refused. Long fields are left out and their lengths given; the get_ tool of the entity reads them.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        entityType = new { type = "string", description = EntityTypes },
                        maxResults = McpPagingSchema.MaxResults(),
                        skip = McpPagingSchema.Skip,
                        continuationToken = McpPagingSchema.ContinuationToken,
                        order = new { type = "string", description = "CreatedAscending or CreatedDescending (default)" },
                        createdAfter = new { type = "string", description = "ISO 8601 time" },
                        createdBefore = new { type = "string", description = "ISO 8601 time" },
                        status = new { type = "string", description = "Filter by status: " + McpToolHelpers.EnumNames<MissionStatusEnum>().Replace(", ", "/") + " for missions, " + McpToolHelpers.EnumNames<VoyageStatusEnum>().Replace(", ", "/") + " for voyages, " + McpToolHelpers.EnumNames<CaptainStateEnum>().Replace(", ", "/") + " for captains; elsewhere the states of the entity, such as Open or Active" },
                        search = new { type = "string", description = "Words to find, where the collection has a search" },
                        fleetId = new { type = "string" },
                        vesselId = new { type = "string" },
                        captainId = new { type = "string" },
                        voyageId = new { type = "string" },
                        missionId = new { type = "string" },
                        releaseId = new { type = "string", description = "Of publish_intents, propagations, outward_posts" },
                        decisionId = new { type = "string" },
                        employeeId = new { type = "string", description = "Employee the rows belong to, or the executive of conversations and conversation_folders" },
                        parentEmployeeId = new { type = "string", description = "Only the direct reports of this one" },
                        duty = new { type = "string", @enum = Enum.GetNames<DutyEnum>() },
                        rootKind = new { type = "string", @enum = Enum.GetNames<LineageRootKindEnum>(), description = "What started the lineage" },
                        rootEmployeeId = new { type = "string", description = "Executive a lineage runs under" },
                        messageThreadId = new { type = "string" },
                        rootLineageId = new { type = "string", description = "Lineages under this root, or their guard trips" },
                        guard = new { type = "string", @enum = Enum.GetNames<GuardEnum>() },
                        lineageId = new { type = "string" },
                        subjectKind = new { type = "string", @enum = Enum.GetNames<FindingSubjectKindEnum>() },
                        severity = new { type = "string", @enum = Enum.GetNames<HandoffFindingSeverityEnum>() },
                        scope = new { type = "string", @enum = Enum.GetNames<FreezeScopeEnum>(), description = "Of freezes and budgets" },
                        scopeId = new { type = "string", description = "Employee or lineage of a freeze or budget" },
                        standingOrderId = new { type = "string" },
                        outcome = new { type = "string", @enum = Enum.GetNames<WakeOutcomeEnum>(), description = "Of wakes" },
                        source = new { type = "string", @enum = Enum.GetNames<WakeSourceEnum>().Concat(Enum.GetNames<EmployeeTemplateSourceEnum>()).ToArray(), description = "Of wakes or employee_templates" },
                        action = new { type = "string", @enum = Enum.GetNames<StandingOrderActionEnum>(), description = "Of standing_orders" },
                        placedBy = new { type = "string", @enum = Enum.GetNames<FreezePlacerEnum>(), description = "Who placed a freeze" },
                        tenantId = new { type = "string", description = "captain_selection_candidate, global administrators only" },
                        eventType = new { type = "string" },
                        employee = new { type = "string", description = "ID or name: the missions it does" },
                        parentMissionId = new { type = "string", description = "Only the children of this mission" },
                        maxConcurrency = new { type = "integer", description = "Captains with exactly this many mission slots" },
                        loginId = new { type = "string" },
                        runtime = new { type = "string", description = "Runtime of runtime_logins: " + McpToolHelpers.EnumNames<AgentRuntimeEnum>() },
                        harborId = new { type = "string" },
                        name = new { type = "string", description = "Part of the name of a runtime login" },
                        active = new { type = "boolean", description = "Runtime logins that are active, or not" },
                        includeNotes = new { type = "boolean", description = "Notes of runtime_logins" },
                        includeUsage = new { type = "boolean", description = "Usage of runtime_logins" },
                        sortBy = new { type = "string", @enum = Enum.GetNames<RuntimeLoginSortEnum>(), description = "Order of runtime_logins; Usage is the percent used" },
                        rootsOnly = new { type = "boolean", description = "Only missions without a parent that are not a later stage" },
                        waitingGate = new { type = "string", description = "Pending missions that wait on this gate: " + McpToolHelpers.EnumNames<MissionWaitGateEnum>() },
                        includeDescription = new { type = "boolean", description = "Descriptions of missions and voyages; otherwise their lengths" },
                        includeContext = new { type = "boolean", description = "ProjectContext and StyleGuide of vessels" },
                        includeTestOutput = new { type = "boolean", description = "TestOutput of merge_queue" },
                        includePayload = new { type = "boolean", description = "Payload of events" },
                        runId = new { type = "string", description = "A fleet action run (far_ prefix), or for secret_uses a mission or check run" },
                        triggerId = new { type = "string" },
                        conversationId = new { type = "string" },
                        messageId = new { type = "string", description = "Message whose tool calls to list" },
                        turnId = new { type = "string", description = "Running turn whose tool calls to list" },
                        beforeSequence = new { type = "integer", description = "Conversation messages before this sequence number" },
                        objectiveId = new { type = "string" },
                        folderId = new { type = "string", description = "Conversations directly in this folder, in its order" },
                        unfiled = new { type = "boolean", description = "Only conversations outside folders" },
                        sharedWithMe = new { type = "boolean", description = "Conversations that others shared in your offices, instead of yours" },
                        includeArchived = new { type = "boolean", description = "Archived conversations too" },
                        includeOutput = new { type = "boolean", description = "Output texts of fleet_action_run_target; otherwise their lengths" },
                        includeInactive = new { type = "boolean", description = "Deleted built-in fleet actions too" }
                    },
                    required = new[] { "entityType" }
                },
                async (args) =>
                {
                    EnumerateArgs request = JsonSerializer.Deserialize<EnumerateArgs>(args!.Value, _JsonOptions)!;
                    string entityType = (request.EntityType ?? "").ToLowerInvariant();
                    UnknownFilterNotice? unknown = McpEnumerateFilters.Check(entityType, args);
                    if (unknown != null) return (object)McpToolError.InvalidArgument(unknown.ToMessage(), UnknownFilterNotice.UnknownFilterCode);
                    InvalidFilterNotice? invalid = McpEnumerateFilters.CheckValues(entityType, request);
                    if (invalid != null) return (object)McpToolError.InvalidArgument(invalid.ToMessage(), InvalidFilterNotice.InvalidFilterCode);
                    EnumerationQuery query = request.ToEnumerationQuery();
                    // Scope owned (Category A) entities to the authenticated MCP caller. When the caller is a
                    // regular user this returns only their records; a tenant/global admin sees the tenant/system,
                    // and an unauthenticated local caller falls back to the default tenant-admin identity.
                    AuthContext callerCtx = McpToolHelpers.ResolveCallerContext();
                    McpToolError? outOfView = await McpRunScope.ConfineEnumerationAsync(database, callerCtx, entityType, query).ConfigureAwait(false);
                    if (outOfView != null) return (object)outOfView;

                    switch (entityType)
                    {
                        case "captain_selection_decision":
                            if (selections == null) return (object)McpToolError.Unavailable("Selection service unavailable.");
                            if (String.IsNullOrWhiteSpace(request.MissionId)) throw new ArgumentException("missionId is required.");
                            DateTime? after = SelectionDate(request.CreatedAfter);
                            DateTime? before = SelectionDate(request.CreatedBefore);
                            return (object)await selections.HistoryAsync(callerCtx, request.MissionId, request.ApplyTo(new CaptainSelectionHistoryQuery
                            {
                                Outcome = request.Status, FromUtc = after, ToUtc = before
                            }, 25)).ConfigureAwait(false);
                        case "captain_selection_candidate":
                            if (selections == null) return (object)McpToolError.Unavailable("Selection service unavailable.");
                            if (String.IsNullOrWhiteSpace(request.DecisionId)) throw new ArgumentException("decisionId is required.");
                            return (object)await selections.CandidatesAsync(callerCtx, request.DecisionId, request.TenantId, request.ApplyTo(new PagedQuery(25))).ConfigureAwait(false);
                        case "objectives":
                        case "objective":
                            ObjectiveService objectives = new ObjectiveService(database);
                            EnumerationResult<Objective> objectiveResult = await objectives.EnumerateAsync(
                                McpToolHelpers.ResolveCallerContext(),
                                McpToolHelpers.Paged(new ObjectiveQuery
                                {
                                    VesselId = query.VesselId,
                                    VoyageId = query.VoyageId,
                                    MissionId = query.MissionId,
                                    Search = request.Search,
                                    Status = !String.IsNullOrWhiteSpace(query.Status) && Enum.TryParse(query.Status, true, out ObjectiveStatusEnum objectiveStatus)
                                        ? objectiveStatus
                                        : null
                                }, query)).ConfigureAwait(false);
                            return (object)objectiveResult;
                        case "jobs":
                        case "job":
                            // Same scope as GET /api/v1/jobs: a regular user sees their own jobs, a tenant admin the
                            // tenant's, and only a global admin sees every tenant.
                            JobQuery jobQuery = new JobQuery();
                            jobQuery.CopyPagingFrom(query);
                            if (!callerCtx.IsAdmin) jobQuery.TenantId = callerCtx.TenantId ?? Constants.DefaultTenantId;
                            if (!callerCtx.IsAdmin && !callerCtx.IsTenantAdmin) jobQuery.UserId = callerCtx.UserId;
                            return (object)await database.Jobs.EnumeratePageAsync(jobQuery).ConfigureAwait(false);
                        case "model_endpoints":
                        case "model-endpoints":
                        case "model_endpoint":
                        case "endpoints":
                            return (object)await new ModelEndpointService(database, new SyslogLogging.LoggingModule()).EnumeratePageAsync(callerCtx, query).ConfigureAwait(false);
                        case "inbox":
                            if (inbox == null) return (object)McpToolError.Unavailable("The inbox is not available on this server.");
                            return (object)await inbox.EnumerateAsync(callerCtx, query).ConfigureAwait(false);
                        case "cli_permission_rules":
                        case "cli-permission-rules":
                            if (cliPermissions == null) return (object)McpToolError.Unavailable("CLI permissions are not available on this server.");
                            CliPermissionRuleQuery ruleQuery = new CliPermissionRuleQuery
                            {
                                VesselId = String.IsNullOrWhiteSpace(query.VesselId) ? null : query.VesselId,
                                CaptainId = String.IsNullOrWhiteSpace(query.CaptainId) ? null : query.CaptainId,
                                EmployeeId = String.IsNullOrWhiteSpace(request.EmployeeId) ? null : request.EmployeeId
                            };
                            ruleQuery.CopyPagingFrom(query);
                            return (object)await cliPermissions.EnumerateRulesAsync(callerCtx, ruleQuery).ConfigureAwait(false);
                        case "cli_permission_requests":
                        case "cli-permission-requests":
                            if (cliPermissions == null) return (object)McpToolError.Unavailable("CLI permissions are not available on this server.");
                            CliPermissionRequestEnumerateRequest requestQuery = new CliPermissionRequestEnumerateRequest
                            {
                                Status = query.Status,
                                MissionId = query.MissionId,
                                CaptainId = query.CaptainId,
                                VesselId = query.VesselId,
                                ConversationId = request.ConversationId
                            };
                            CliPermissionRequestQuery requestFilter;
                            try
                            {
                                requestFilter = requestQuery.ToFilter();
                            }
                            catch (ArgumentException)
                            {
                                return (object)McpToolError.InvalidArgument("status must be one of " + McpToolHelpers.EnumNames<CliPermissionRequestStatusEnum>() + ".");
                            }

                            requestFilter.CopyPagingFrom(query);
                            return (object)await cliPermissions.EnumerateAsync(callerCtx, requestFilter).ConfigureAwait(false);
                        case "conversations":
                        case "conversation":
                            return await McpConversationLists.EnumerateAsync(conversations, callerCtx, "conversations", request, query).ConfigureAwait(false);
                        case "conversation_folders":
                        case "conversation_folder":
                            if (conversations == null) return (object)McpToolError.Unavailable(McpConversationTools.UnavailableMessage);
                            return (object)await new Armada.Core.Services.Ask.ConversationFolderService(database, conversations, new SyslogLogging.LoggingModule())
                                .EnumerateAsync(callerCtx, request.ApplyTo(new ConversationFolderEnumerateRequest { EmployeeId = request.EmployeeId })).ConfigureAwait(false);
                        case "conversation_messages":
                        case "conversation_message":
                            return await McpConversationLists.EnumerateAsync(conversations, callerCtx, "conversation_messages", request, query).ConfigureAwait(false);
                        case "conversation_tool_calls":
                        case "conversation_tool_call":
                            return await McpConversationLists.EnumerateAsync(conversations, callerCtx, "conversation_tool_calls", request, query).ConfigureAwait(false);
                        case "proposals":
                        case "proposal":
                            return await McpConversationLists.EnumerateAsync(conversations, callerCtx, "proposals", request, query).ConfigureAwait(false);
                        case "harbors":
                        case "harbor":
                            return (object)await new HarborService(database, new SyslogLogging.LoggingModule()).EnumeratePageAsync(callerCtx, query).ConfigureAwait(false);
                        case "vessel_health":
                        case "vessel-health":
                        case "health":
                            VesselHealthEnumerateRequest healthRequest = new VesselHealthEnumerateRequest();
                            healthRequest.CopyPagingFrom(query);
                            healthRequest.FleetId = query.FleetId;
                            healthRequest.NameContains = String.IsNullOrWhiteSpace(request.Search) ? null : request.Search;
                            if (!String.IsNullOrWhiteSpace(query.Status)
                                && !Char.IsDigit(query.Status.Trim()[0])
                                && Enum.TryParse(query.Status.Trim(), true, out VesselHealthStatusEnum healthStatus)
                                && Enum.IsDefined(typeof(VesselHealthStatusEnum), healthStatus))
                                healthRequest.OverallStatus = new List<VesselHealthStatusEnum> { healthStatus };
                            return (object)await database.VesselHealth.EnumerateAsync(callerCtx.TenantId ?? Constants.DefaultTenantId, healthRequest).ConfigureAwait(false);
                        case "fleets":
                        case "fleet":
                            EnumerationResult<Fleet> fleets = await Armada.Core.Models.EnumerationScope.EnumerateScopedAsync(callerCtx, query, q => database.Fleets.EnumerateAsync(q), (t, q) => database.Fleets.EnumerateAsync(t, q), (t, u, q) => database.Fleets.EnumerateAsync(t, u, q)).ConfigureAwait(false);
                            return (object)fleets;
                        case "vessels":
                        case "vessel":
                            EnumerationResult<Vessel> vessels = await Armada.Core.Models.EnumerationScope.EnumerateScopedAsync(callerCtx, query, q => database.Vessels.EnumerateAsync(q), (t, q) => database.Vessels.EnumerateAsync(t, q), (t, u, q) => database.Vessels.EnumerateAsync(t, u, q)).ConfigureAwait(false);
                            if (request.IncludeContext != true)
                            {
                                object projectedVessels = new
                                {
                                    vessels.Success,
                                    vessels.MaxResults,
                                    vessels.Skip,
                                    vessels.ContinuationToken,
                                    vessels.TotalRecords,
                                    Objects = vessels.Objects.Select(v => new
                                    {
                                        v.Id, v.FleetId, v.Name, v.RepoUrl, v.LocalPath, v.WorkingDirectory,
                                        v.DefaultBranch, v.LandingMode, v.BranchCleanupPolicy,
                                        v.MaxParallelVoyages, v.MaxParallelMissionsPerVoyage, v.Active, v.CreatedUtc, v.LastUpdateUtc,
                                        v.HasGitHubTokenOverride,
                                        ProjectContextLength = v.ProjectContext?.Length ?? 0,
                                        StyleGuideLength = v.StyleGuide?.Length ?? 0,
                                        v.EnableModelContext,
                                        ModelContextLength = v.ModelContext?.Length ?? 0
                                    }).ToList(),
                                    vessels.TotalMs
                                };
                                return (object)projectedVessels;
                            }
                            return (object)vessels;
                        case "runtime_logins":
                        case "runtime-logins":
                        case "runtime_login":
                        case "logins":
                            if (runtimeLogins == null) return (object)McpToolError.Unavailable("Runtime logins are not available on this server.");
                            RuntimeLoginEnumerateRequest loginQuery = new RuntimeLoginEnumerateRequest
                            {
                                Order = query.Order, CreatedAfter = query.CreatedAfter, CreatedBefore = query.CreatedBefore,
                                Status = query.Status, Runtime = request.Runtime, HarborId = request.HarborId, Name = request.Name, Active = request.Active,
                                IncludeUsage = request.IncludeUsage == true,
                                SortBy = request.SortBy ?? RuntimeLoginSortEnum.CreatedUtc
                            };
                            loginQuery.CopyPagingFrom(query);
                            EnumerationResult<RuntimeLogin> loginPage = await runtimeLogins.EnumerateAsync(callerCtx, loginQuery).ConfigureAwait(false);
                            bool includeNotes = request.IncludeNotes == true;
                            return (object)new
                            {
                                loginPage.Success,
                                loginPage.MaxResults,
                                loginPage.Skip,
                                loginPage.ContinuationToken,
                                loginPage.TotalRecords,
                                Objects = loginPage.Objects.Select(l => new
                                {
                                    l.Id, l.TenantId, l.Name, l.Runtime, l.HarborId, l.HostName, l.HostPlatform, l.Mode, l.ConfigDirectory, l.HasApiKey, l.ApiKeyPreview,
                                    l.AccountEmail, l.AccountOrganization, l.AccountPlan, l.Status, l.StatusDetail, l.LoginExpiresUtc, l.LastVerifiedUtc,
                                    l.MaxConcurrentMissions, l.Active, l.CreatedUtc, l.LastUpdateUtc,
                                    Notes = includeNotes ? l.Notes : null,
                                    NotesLength = l.Notes?.Length ?? 0,
                                    l.Usage
                                }).ToList(),
                                loginPage.TotalMs
                            };
                        case "captains":
                        case "captain":
                            EnumerationResult<Captain> captains = await Armada.Core.Models.EnumerationScope.EnumerateScopedAsync(callerCtx, query, q => database.Captains.EnumerateAsync(q), (t, q) => database.Captains.EnumerateAsync(t, q), (t, u, q) => database.Captains.EnumerateAsync(t, u, q)).ConfigureAwait(false);
                            object projectedCaptains = new
                            {
                                captains.Success,
                                captains.MaxResults,
                                captains.Skip,
                                captains.ContinuationToken,
                                captains.TotalRecords,
                                Objects = captains.Objects.Select(c => new
                                {
                                    c.Id, c.TenantId, c.UserId, c.Name, c.Runtime, c.LoginId, c.State,
                                    c.MaxConcurrency, c.ActiveMissionCount, c.ActiveMissionIds, c.CurrentSessionId, c.ProcessId,
                                    c.RecoveryAttempts, c.LastHeartbeatUtc, c.CreatedUtc, c.LastUpdateUtc,
                                    SystemInstructionsLength = c.SystemInstructions?.Length ?? 0
                                }).ToList(),
                                captains.TotalMs
                            };
                            return (object)projectedCaptains;
                        case "missions":
                        case "mission":
                            if (request.IncludeDescription != true)
                            {
                                EnumerationResult<MissionSummary> missionSummaries = await Armada.Core.Models.EnumerationScope.EnumerateScopedAsync(callerCtx, query, q => database.Missions.EnumerateSummariesAsync(q), (t, q) => database.Missions.EnumerateSummariesAsync(t, q), (t, u, q) => database.Missions.EnumerateSummariesAsync(t, u, q)).ConfigureAwait(false);
                                object projectedMissions = new
                                {
                                    missionSummaries.Success,
                                    missionSummaries.MaxResults,
                                    missionSummaries.Skip,
                                    missionSummaries.ContinuationToken,
                                    missionSummaries.TotalRecords,
                                    Objects = missionSummaries.Objects.Select(m => new
                                    {
                                        m.Id, m.Title, m.Status, m.VesselId, m.VoyageId, m.CaptainId,
                                        m.BranchName, m.DockId, m.ProcessId, m.PrUrl, m.CommitHash,
                                        m.Priority, m.ParentMissionId, m.EmployeeName, m.DependsOnMissionId,
                                        m.CreatedUtc, m.LastUpdateUtc, m.StartedUtc, m.CompletedUtc,
                                        m.DescriptionLength, m.DiffSnapshotLength, m.AgentOutputLength
                                    }).ToList(),
                                    missionSummaries.TotalMs
                                };
                                return (object)projectedMissions;
                            }
                            // includeDescription adds the Description to the summary fields. The full Mission model (and its
                            // playbook and assignment-blocker lists) is read with get_mission / mission_status, never embedded
                            // in a page here.
                            EnumerationResult<Mission> missions = await Armada.Core.Models.EnumerationScope.EnumerateScopedAsync(callerCtx, query, q => database.Missions.EnumerateAsync(q), (t, q) => database.Missions.EnumerateAsync(t, q), (t, u, q) => database.Missions.EnumerateAsync(t, u, q)).ConfigureAwait(false);
                            object describedMissions = new
                            {
                                missions.Success,
                                missions.MaxResults,
                                missions.Skip,
                                missions.ContinuationToken,
                                missions.TotalRecords,
                                Objects = missions.Objects.Select(m => new
                                {
                                    m.Id, m.Title, m.Description, m.Status, m.VesselId, m.VoyageId, m.CaptainId,
                                    m.BranchName, m.DockId, m.ProcessId, m.PrUrl, m.CommitHash,
                                    m.Priority, m.ParentMissionId, m.EmployeeName, m.DependsOnMissionId,
                                    m.CreatedUtc, m.LastUpdateUtc, m.StartedUtc, m.CompletedUtc,
                                    DescriptionLength = m.Description?.Length ?? 0,
                                    DiffSnapshotLength = m.DiffSnapshot?.Length ?? 0,
                                    AgentOutputLength = m.AgentOutput?.Length ?? 0
                                }).ToList(),
                                missions.TotalMs
                            };
                            return (object)describedMissions;
                        case "voyages":
                        case "voyage":
                            EnumerationResult<Voyage> voyages = await Armada.Core.Models.EnumerationScope.EnumerateScopedAsync(callerCtx, query, q => database.Voyages.EnumerateAsync(q), (t, q) => database.Voyages.EnumerateAsync(t, q), (t, u, q) => database.Voyages.EnumerateAsync(t, u, q)).ConfigureAwait(false);
                            if (request.IncludeDescription != true)
                            {
                                object projectedVoyages = new
                                {
                                    voyages.Success,
                                    voyages.MaxResults,
                                    voyages.Skip,
                                    voyages.ContinuationToken,
                                    voyages.TotalRecords,
                                    Objects = voyages.Objects.Select(v => new
                                    {
                                        v.Id, v.Title, v.Status, v.CreatedUtc, v.CompletedUtc, v.LastUpdateUtc,
                                        v.AutoMergePullRequests, v.LandingMode,
                                        DescriptionLength = v.Description?.Length ?? 0
                                    }).ToList(),
                                    voyages.TotalMs
                                };
                                return (object)projectedVoyages;
                            }
                            // includeDescription adds the Description; SelectedPlaybooks and the voyage's missions are read
                            // with voyage_status, never embedded in a page here.
                            object describedVoyages = new
                            {
                                voyages.Success,
                                voyages.MaxResults,
                                voyages.Skip,
                                voyages.ContinuationToken,
                                voyages.TotalRecords,
                                Objects = voyages.Objects.Select(v => new
                                {
                                    v.Id, v.Title, v.Description, v.Status, v.CreatedUtc, v.CompletedUtc, v.LastUpdateUtc,
                                    v.AutoMergePullRequests, v.LandingMode,
                                    DescriptionLength = v.Description?.Length ?? 0
                                }).ToList(),
                                voyages.TotalMs
                            };
                            return (object)describedVoyages;
                        case "docks":
                        case "dock":
                            EnumerationResult<Dock> docks = await Armada.Core.Models.EnumerationScope.EnumerateScopedAsync(callerCtx, query, q => database.Docks.EnumerateAsync(q), (t, q) => database.Docks.EnumerateAsync(t, q), (t, u, q) => database.Docks.EnumerateAsync(t, u, q)).ConfigureAwait(false);
                            return (object)docks;
                        case "events":
                        case "event":
                            EnumerationResult<ArmadaEvent> events = await Armada.Core.Models.EnumerationScope.EnumerateScopedAsync(callerCtx, query, q => database.Events.EnumerateAsync(q), (t, q) => database.Events.EnumerateAsync(t, q), (t, u, q) => database.Events.EnumerateAsync(t, u, q)).ConfigureAwait(false);
                            if (request.IncludePayload != true)
                            {
                                object projectedEvents = new
                                {
                                    events.Success,
                                    events.MaxResults,
                                    events.Skip,
                                    events.ContinuationToken,
                                    events.TotalRecords,
                                    Objects = events.Objects.Select(e => new
                                    {
                                        e.Id, e.EventType, e.EntityType, e.EntityId,
                                        e.CaptainId, e.MissionId, e.VesselId, e.VoyageId,
                                        e.Message, e.CreatedUtc,
                                        PayloadLength = e.Payload?.Length ?? 0
                                    }).ToList(),
                                    events.TotalMs
                                };
                                return (object)projectedEvents;
                            }
                            return (object)events;
                        case "releases":
                        case "release":
                            ReleaseQuery releaseQuery = McpToolHelpers.Paged(new ReleaseQuery
                            {
                                FromUtc = query.CreatedAfter,
                                ToUtc = query.CreatedBefore,
                                Search = request.Search
                            }, query);
                            ApplyOwnerScope(callerCtx, out string? releaseTenant, out string? releaseUser);
                            releaseQuery.TenantId = releaseTenant;
                            releaseQuery.UserId = releaseUser;
                            if (!String.IsNullOrWhiteSpace(query.VesselId))
                                releaseQuery.VesselId = query.VesselId;
                            if (!String.IsNullOrWhiteSpace(query.Status) && Enum.TryParse(query.Status, true, out ReleaseStatusEnum releaseStatus))
                                releaseQuery.Status = releaseStatus;
                            EnumerationResult<Release> releases = await database.Releases.EnumerateAsync(releaseQuery).ConfigureAwait(false);
                            return (object)releases;
                        case "deployments":
                        case "deployment":
                            DeploymentQuery deploymentQuery = McpToolHelpers.Paged(new DeploymentQuery
                            {
                                VesselId = query.VesselId,
                                MissionId = query.MissionId,
                                VoyageId = query.VoyageId,
                                FromUtc = query.CreatedAfter,
                                ToUtc = query.CreatedBefore,
                                Search = request.Search
                            }, query);
                            ApplyOwnerScope(callerCtx, out string? deploymentTenant, out string? deploymentUser);
                            deploymentQuery.TenantId = deploymentTenant;
                            deploymentQuery.UserId = deploymentUser;
                            if (!String.IsNullOrWhiteSpace(query.Status) && Enum.TryParse(query.Status, true, out DeploymentStatusEnum deploymentStatus))
                                deploymentQuery.Status = deploymentStatus;
                            EnumerationResult<Deployment> deployments = await database.Deployments.EnumerateAsync(deploymentQuery).ConfigureAwait(false);
                            return (object)deployments;
                        case "incidents":
                        case "incident":
                            IncidentService incidents = new IncidentService(database);
                            EnumerationResult<Incident> incidentResult = await incidents.EnumerateAsync(
                                McpToolHelpers.ResolveCallerContext(),
                                McpToolHelpers.Paged(new IncidentQuery
                                {
                                    VesselId = query.VesselId,
                                    MissionId = query.MissionId,
                                    VoyageId = query.VoyageId,
                                    Search = request.Search
                                }, query)).ConfigureAwait(false);
                            return (object)incidentResult;
                        case "runbooks":
                        case "runbook":
                            RunbookService runbooks = new RunbookService(database, new SyslogLogging.LoggingModule());
                            EnumerationResult<Runbook> runbookResult = await runbooks.EnumerateAsync(
                                McpToolHelpers.ResolveCallerContext(),
                                McpToolHelpers.Paged(new RunbookQuery
                                {
                                    Search = request.Search
                                }, query)).ConfigureAwait(false);
                            return (object)runbookResult;
                        case "runbook_executions":
                        case "runbook-executions":
                        case "runbookexecution":
                            RunbookService executionService = new RunbookService(database, new SyslogLogging.LoggingModule());
                            EnumerationResult<RunbookExecution> runbookExecutions = await executionService.EnumerateExecutionsAsync(
                                McpToolHelpers.ResolveCallerContext(),
                                McpToolHelpers.Paged(new RunbookExecutionQuery
                                {
                                    Search = request.Search
                                }, query)).ConfigureAwait(false);
                            return (object)runbookExecutions;
                        case "merge_queue":
                        case "merge-queue":
                        case "mergequeue":
                        case "merge_entries":
                            EnumerationResult<MergeEntry> mqResult = await Armada.Core.Models.EnumerationScope.EnumerateScopedAsync(callerCtx, query, q => database.MergeEntries.EnumerateAsync(q), (t, q) => database.MergeEntries.EnumerateAsync(t, q), (t, u, q) => database.MergeEntries.EnumerateAsync(t, u, q)).ConfigureAwait(false);
                            if (request.IncludeTestOutput != true)
                            {
                                object projectedMerge = new
                                {
                                    mqResult.Success,
                                    mqResult.MaxResults,
                                    mqResult.Skip,
                                    mqResult.ContinuationToken,
                                    mqResult.TotalRecords,
                                    Objects = mqResult.Objects.Select(e => new
                                    {
                                        e.Id, e.MissionId, e.VesselId, e.BranchName, e.TargetBranch,
                                        e.Status, e.Priority, e.BatchId, e.TestCommand, e.TestExitCode,
                                        e.CreatedUtc, e.LastUpdateUtc, e.TestStartedUtc, e.CompletedUtc,
                                        TestOutputLength = e.TestOutput?.Length ?? 0
                                    }).ToList(),
                                    mqResult.TotalMs
                                };
                                return (object)projectedMerge;
                            }
                            return (object)mqResult;
                        case "executives":
                        case "executive":
                        case "employees":
                        case "employee":
                            if (employees == null) return (object)McpToolError.Unavailable("Employees are not available on this server.");
                            EmployeeEnumerateRequest employeeQuery = new EmployeeEnumerateRequest { HasOffice = entityType.StartsWith("executive", StringComparison.Ordinal) ? true : null, Status = request.Status, ParentEmployeeId = request.ParentEmployeeId, Duty = request.Duty };
                            return (object)await employees.EnumerateAsync(callerCtx, query, employeeQuery.ToCriteria()).ConfigureAwait(false);
                        case "agent_audit":
                            if (agentAudit == null) return (object)McpToolError.Unavailable("The agent audit is not available on this server.");
                            AgentActResultEnum? ended = null;
                            if (!String.IsNullOrWhiteSpace(request.Status))
                            {
                                if (!EnumNames.TryParse(request.Status, true, out AgentActResultEnum result)) return (object)McpToolError.InvalidArgument("status must be one of " + String.Join(", ", Enum.GetNames<AgentActResultEnum>()) + " for agent_audit.");
                                ended = result;
                            }

                            AgentActQuery acts = new AgentActQuery
                            {
                                MaxResults = query.MaxResults, Skip = query.Skip, ContinuationToken = query.ContinuationToken, Order = query.Order, EmployeeId = request.EmployeeId,
                                MissionId = request.MissionId, Result = ended, CreatedAfter = query.CreatedAfter, CreatedBefore = query.CreatedBefore
                            };
                            return (object)await agentAudit.EnumerateAsync(callerCtx, acts).ConfigureAwait(false);
                        case "employee_revisions":
                        case "employee_revision":
                            if (employees == null) return (object)McpToolError.Unavailable("Employees are not available on this server.");
                            if (String.IsNullOrWhiteSpace(request.EmployeeId)) return (object)McpToolError.InvalidArgument("employeeId is required");
                            EnumerationResult<EmployeeRevision>? revisions = await employees.EnumerateRevisionsAsync(callerCtx, request.EmployeeId, query).ConfigureAwait(false);
                            return revisions != null ? revisions : McpToolError.NotFound("Employee not found: " + request.EmployeeId + ". List the employees to see their names and ids.");
                        case "employee_templates":
                        case "employee_template":
                            if (employeeTemplates == null) return (object)McpToolError.Unavailable("Employee templates are not available on this server.");
                            EmployeeTemplateSourceEnum? templateSource = ParseSource<EmployeeTemplateSourceEnum>(request.Source);
                            EmployeeTemplateEnumerateRequest employeeTemplateQuery = new EmployeeTemplateEnumerateRequest
                            {
                                MaxResults = query.MaxResults, Skip = query.Skip, ContinuationToken = query.ContinuationToken, Order = query.Order, CreatedAfter = query.CreatedAfter,
                                CreatedBefore = query.CreatedBefore, Source = templateSource, Duty = request.Duty
                            };
                            return (object)await employeeTemplates.EnumerateAsync(callerCtx, employeeTemplateQuery).ConfigureAwait(false);
                        case "employee_template_library":
                            if (employeeTemplates == null) return (object)McpToolError.Unavailable("Employee templates are not available on this server.");
                            return (object)await employeeTemplates.EnumerateLibraryAsync(callerCtx, query).ConfigureAwait(false);
                        case "hire_requests":
                        case "hire_request":
                            if (hiring == null) return (object)McpToolError.Unavailable("Hiring is not available on this server.");
                            HireRequestEnumerateRequest hireQuery = new HireRequestEnumerateRequest
                            {
                                MaxResults = query.MaxResults, Skip = query.Skip, ContinuationToken = query.ContinuationToken, Order = query.Order, EmployeeId = request.EmployeeId
                            };
                            if (!String.IsNullOrWhiteSpace(request.Status))
                            {
                                if (!EnumNames.TryParse(request.Status.Trim(), true, out ProposalStatusEnum hireStatus)) return (object)McpToolError.InvalidArgument("status must be one of " + String.Join(", ", Enum.GetNames<ProposalStatusEnum>()) + " for hire_requests");
                                hireQuery.Status = hireStatus;
                            }

                            return (object)await hiring.EnumerateRequestsAsync(callerCtx, hireQuery).ConfigureAwait(false);
                        case "lineages":
                        case "lineage":
                            if (lineages == null) return (object)McpToolError.Unavailable("Lineages are not available on this server.");
                            LineageEnumerateRequest lineageQuery = new LineageEnumerateRequest { Status = request.Status, RootKind = request.RootKind, RootEmployeeId = request.RootEmployeeId, RootLineageId = request.RootLineageId };
                            return (object)await lineages.EnumerateAsync(callerCtx, query, lineageQuery.ToCriteria()).ConfigureAwait(false);
                        case "consults":
                        case "consult":
                            if (consults == null) return (object)McpToolError.Unavailable("Consults are not available on this server.");
                            return (object)await consults.EnumerateAsync(callerCtx, query, new ConsultEnumerateRequest { Status = request.Status, EmployeeId = request.EmployeeId }.ToCriteria()).ConfigureAwait(false);

                        case "messages":
                        case "message":
                            if (agentMessages == null) return (object)McpToolError.Unavailable("Messages are not available on this server.");
                            return (object)await agentMessages.EnumerateAsync(callerCtx, query, new AgentMessageEnumerateRequest { MessageThreadId = request.MessageThreadId, EmployeeId = request.EmployeeId }.ToCriteria()).ConfigureAwait(false);

                        case "message_threads":
                        case "message_thread":
                            if (agentMessages == null) return (object)McpToolError.Unavailable("Messages are not available on this server.");
                            return (object)await agentMessages.EnumerateThreadsAsync(callerCtx, query, new MessageThreadEnumerateRequest { Status = request.Status, EmployeeId = request.EmployeeId }.ToCriteria()).ConfigureAwait(false);

                        case "agent_tasks":
                        case "agent_task":
                            if (agentTasks == null) return (object)McpToolError.Unavailable("Agent tasks are not available on this server.");
                            AgentTaskEnumerateRequest taskQuery = new AgentTaskEnumerateRequest { Status = request.Status, EmployeeId = request.EmployeeId, VoyageId = request.VoyageId, MissionId = request.MissionId, ObjectiveId = request.ObjectiveId };
                            return (object)await agentTasks.EnumerateAsync(callerCtx, query, taskQuery.ToCriteria()).ConfigureAwait(false);
                        case "standing_orders":
                        case "standing_order":
                        case "standing-orders":
                            if (standingOrders == null) return (object)McpToolError.Unavailable("Standing orders are not available on this server.");
                            StandingOrderEnumerateRequest orderQuery = new StandingOrderEnumerateRequest { Status = request.Status, EmployeeId = request.EmployeeId, Action = request.Action };
                            return (object)await standingOrders.EnumerateAsync(callerCtx, query, orderQuery.ToCriteria()).ConfigureAwait(false);
                        case "wakes":
                        case "wake":
                            if (standingOrders == null) return (object)McpToolError.Unavailable("Wakes are not available on this server.");
                            WakeEnumerateRequest wakeQuery = new WakeEnumerateRequest { Status = request.Status, Outcome = request.Outcome, Source = ParseSource<WakeSourceEnum>(request.Source), EmployeeId = McpRunScope.IsMissionRun(callerCtx) ? callerCtx.EmployeeId : request.EmployeeId, StandingOrderId = request.StandingOrderId, LineageId = request.LineageId };
                            return (object)await standingOrders.EnumerateWakesAsync(callerCtx, query, wakeQuery.ToCriteria()).ConfigureAwait(false);
                        case "escalations":
                        case "escalation":
                            if (escalations == null) return (object)McpToolError.Unavailable("Escalations are not available on this server.");
                            EscalationEnumerateRequest escalationQuery = new EscalationEnumerateRequest { Status = request.Status, EmployeeId = request.EmployeeId, VoyageId = request.VoyageId, MissionId = request.MissionId };
                            return (object)await escalations.EnumerateAsync(callerCtx, query, escalationQuery.ToCriteria()).ConfigureAwait(false);
                        case "disputes":
                        case "dispute":
                            if (disputes == null) return (object)McpToolError.Unavailable("Disputes are not available on this server.");
                            DisputeEnumerateRequest disputeQuery = new DisputeEnumerateRequest { Status = request.Status, EmployeeId = request.EmployeeId, VoyageId = request.VoyageId, MissionId = request.MissionId };
                            return (object)await disputes.EnumerateAsync(callerCtx, query, disputeQuery.ToCriteria()).ConfigureAwait(false);
                        case "findings":
                        case "finding":
                            if (findings == null) return (object)McpToolError.Unavailable("Findings are not available on this server.");
                            FindingEnumerateRequest findingQuery = new FindingEnumerateRequest { Status = request.Status, SubjectKind = request.SubjectKind, Severity = request.Severity, EmployeeId = request.EmployeeId, VoyageId = request.VoyageId, MissionId = request.MissionId, VesselId = request.VesselId };
                            return (object)await findings.EnumerateAsync(callerCtx, query, findingQuery.ToCriteria()).ConfigureAwait(false);
                        case "freezes":
                        case "freeze":
                            if (freezes == null) return (object)McpToolError.Unavailable("Freezes are not available on this server.");
                            FreezeEnumerateRequest freezeQuery = new FreezeEnumerateRequest { Status = request.Status, Scope = request.Scope, ScopeId = request.ScopeId, PlacedBy = request.PlacedBy };
                            return (object)await freezes.EnumerateAsync(callerCtx, query, freezeQuery.ToCriteria()).ConfigureAwait(false);
                        case "guard_events":
                        case "guard_event":
                            if (guards == null) return (object)McpToolError.Unavailable("Guards are not available on this server.");
                            GuardEventEnumerateRequest tripQuery = new GuardEventEnumerateRequest { Guard = request.Guard, EmployeeId = request.EmployeeId, LineageId = request.LineageId, RootLineageId = request.RootLineageId };
                            return (object)await guards.EnumerateEventsAsync(callerCtx, query, tripQuery.ToCriteria()).ConfigureAwait(false);
                        case "budgets":
                        case "budget":
                            if (budgets == null) return (object)McpToolError.Unavailable("Budgets are not available on this server.");
                            BudgetEnumerateRequest budgetQuery = new BudgetEnumerateRequest
                            {
                                MaxResults = query.MaxResults, Skip = query.Skip, ContinuationToken = query.ContinuationToken, Order = query.Order, CreatedAfter = query.CreatedAfter, CreatedBefore = query.CreatedBefore, ScopeId = request.ScopeId
                            };
                            if (request.Scope != null)
                            {
                                if (!EnumNames.TryParse(request.Scope.Value.ToString(), true, out BudgetScopeEnum budgetScope)) return (object)McpToolError.InvalidArgument("scope must be one of " + String.Join(", ", Enum.GetNames<BudgetScopeEnum>()) + " for budgets");
                                budgetQuery.Scope = budgetScope;
                            }

                            return (object)await budgets.EnumerateAsync(callerCtx, budgetQuery).ConfigureAwait(false);
                        case "team_connections":
                        case "team_connection":
                        case "connections":
                            TeamConnectionEnumerateRequest connectionQuery = JsonSerializer.Deserialize<TeamConnectionEnumerateRequest>(JsonSerializer.Serialize(query)) ?? new TeamConnectionEnumerateRequest();
                            connectionQuery.EmployeeId = request.EmployeeId;
                            return (object)await new TeamConnectionService(database).EnumerateAsync(callerCtx, connectionQuery).ConfigureAwait(false);
                        case "trials":
                        case "trial":
                            if (trials == null) return (object)McpToolError.Unavailable("Trials are not available on this server.");
                            TrialEnumerateRequest trialQuery = new TrialEnumerateRequest { EmployeeId = request.EmployeeId, Status = request.Status };
                            trialQuery.CopyPagingFrom(query);
                            return (object)await trials.EnumerateAsync(callerCtx, trialQuery).ConfigureAwait(false);
                        case "peers":
                        case "peer":
                            A2APeerEnumerateRequest peerQuery = JsonSerializer.Deserialize<A2APeerEnumerateRequest>(JsonSerializer.Serialize(query)) ?? new A2APeerEnumerateRequest();
                            if (!String.IsNullOrWhiteSpace(request.Status))
                            {
                                if (!Enum.TryParse<A2APeerStateEnum>(request.Status, true, out A2APeerStateEnum peerState)) return (object)McpToolError.InvalidArgument("status for peers is Active, Suspended or Removed.");
                                peerQuery.State = peerState;
                            }

                            return (object)await new Armada.Core.Services.Peers.PeerService(database, null, null, new SyslogLogging.LoggingModule()).EnumerateAsync(callerCtx, peerQuery).ConfigureAwait(false);
                        case "memories":
                        case "memory":
                            MemoryEnumerateRequest memoryQuery = MemoryEnumerateRequest.FromQuery(query);
                            if (!String.IsNullOrWhiteSpace(request.Search)) memoryQuery.Search = request.Search.Trim();
                            memoryQuery.ApplyDefaultSort(!String.IsNullOrEmpty(request.Order));
                            EnumerationResult<Memory> memoryResult = await new MemoryService(database, new SyslogLogging.LoggingModule())
                                .EnumerateAsync(callerCtx, memoryQuery).ConfigureAwait(false);
                            return (object)memoryResult;
                        case "prompt_templates":
                        case "prompt_template":
                        case "templates":
                        case "template":
                            // Visibility is applied in the data source before counting, so TotalRecords is exact.
                            PromptTemplateQuery templateQuery = PromptTemplateQuery.From(query);
                            templateQuery.TenantId = callerCtx.IsAdmin ? null : (callerCtx.TenantId ?? Constants.DefaultTenantId);
                            templateQuery.ViewerUserId = ViewerUserIdOf(callerCtx);
                            EnumerationResult<PromptTemplate> templates = await database.PromptTemplates.EnumerateVisibleAsync(templateQuery).ConfigureAwait(false);
                            if (request.IncludeDescription != true)
                            {
                                object projectedTemplates = new
                                {
                                    templates.Success,
                                    templates.MaxResults,
                                    templates.Skip,
                                    templates.ContinuationToken,
                                    templates.TotalRecords,
                                    Objects = templates.Objects.Select(t => new
                                    {
                                        t.Id, t.Name, t.Description, t.Category, t.IsBuiltIn, t.Active,
                                        t.CreatedUtc, t.LastUpdateUtc,
                                        ContentLength = t.Content?.Length ?? 0
                                    }).ToList(),
                                    templates.TotalMs
                                };
                                return (object)projectedTemplates;
                            }
                            return (object)templates;
                        case "pipelines":
                        case "pipeline":
                            EnumerationResult<Pipeline> pipelines = callerCtx.IsAdmin
                                ? await database.Pipelines.EnumerateAsync(query).ConfigureAwait(false)
                                : await database.Pipelines.EnumerateVisibleAsync(callerCtx.TenantId ?? Constants.DefaultTenantId, ViewerUserIdOf(callerCtx), query).ConfigureAwait(false);
                            return (object)pipelines;
                        case "playbooks":
                        case "playbook":
                            EnumerationResult<Playbook> playbooks = callerCtx.IsAdmin
                                ? await database.Playbooks.EnumerateAsync(query).ConfigureAwait(false)
                                : await database.Playbooks.EnumerateVisibleAsync(callerCtx.TenantId ?? Constants.DefaultTenantId, ViewerUserIdOf(callerCtx), query).ConfigureAwait(false);
                            if (request.IncludeDescription != true)
                            {
                                object projectedPlaybooks = new
                                {
                                    playbooks.Success,
                                    playbooks.MaxResults,
                                    playbooks.Skip,
                                    playbooks.ContinuationToken,
                                    playbooks.TotalRecords,
                                    Objects = playbooks.Objects.Select(p => new
                                    {
                                        p.Id, p.TenantId, p.UserId, p.FileName, p.Description, p.Active,
                                        p.CreatedUtc, p.LastUpdateUtc,
                                        ContentLength = p.Content?.Length ?? 0
                                    }).ToList(),
                                    playbooks.TotalMs
                                };
                                return (object)projectedPlaybooks;
                            }
                            return (object)playbooks;
                        case "workflow_profiles":
                        case "workflow_profile":
                        case "workflowprofiles":
                            EnumerationResult<WorkflowProfile> workflowProfiles = await database.WorkflowProfiles.EnumerateAsync(McpToolHelpers.Paged(new WorkflowProfileQuery
                            {
                                TenantId = callerCtx.IsAdmin ? null : (callerCtx.TenantId ?? Constants.DefaultTenantId),
                                ViewerUserId = ViewerUserIdOf(callerCtx)
                            }, query)).ConfigureAwait(false);
                            return (object)workflowProfiles;
                        case "project_profiles":
                        case "project_profile":
                        case "projectprofiles":
                            EnumerationResult<ProjectProfile> projectProfiles = await database.ProjectProfiles.EnumerateAsync(McpToolHelpers.Paged(new ProjectProfileQuery
                            {
                                TenantId = callerCtx.IsAdmin ? null : (callerCtx.TenantId ?? Constants.DefaultTenantId),
                                ViewerUserId = ViewerUserIdOf(callerCtx)
                            }, query)).ConfigureAwait(false);
                            return (object)projectProfiles;
                        case "skills":
                        case "skill":
                            EnumerationResult<Skill> skills = await database.Skills.EnumerateAsync(McpToolHelpers.Paged(new SkillQuery
                            {
                                TenantId = callerCtx.IsAdmin ? null : (callerCtx.TenantId ?? Constants.DefaultTenantId),
                                RestrictToViewer = !callerCtx.IsAdmin && !callerCtx.IsTenantAdmin,
                                ViewerUserId = callerCtx.IsAdmin || callerCtx.IsTenantAdmin ? null : callerCtx.UserId
                            }, query)).ConfigureAwait(false);
                            return (object)skills;
                        case "check_runs":
                        case "check_run":
                        case "checkruns":
                            ApplyOwnerScope(callerCtx, out string? checkTenant, out string? checkUser);
                            EnumerationResult<CheckRun> checkRuns = await database.CheckRuns.EnumerateAsync(McpToolHelpers.Paged(new CheckRunQuery
                            {
                                TenantId = checkTenant,
                                UserId = checkUser
                            }, query)).ConfigureAwait(false);
                            return (object)checkRuns;
                        case "vessel_import_batch":
                        case "vessel_import_batches":
                        case "vessel-import-batch":
                        case "import_batches":
                            EnumerationResult<VesselImportBatch> importBatches = await database.VesselImportBatches.EnumerateAsync(
                                String.IsNullOrEmpty(callerCtx.TenantId) ? Armada.Core.Constants.DefaultTenantId : callerCtx.TenantId,
                                query).ConfigureAwait(false);
                            return (object)importBatches;
                        case "fleet_action":
                        case "fleet_actions":
                        case "fleet-action":
                        case "fleet-actions":
                            EnumerationResult<FleetAction> fleetActions = await database.FleetActions.EnumerateAsync(
                                callerCtx.TenantId ?? Constants.DefaultTenantId, query, request.IncludeInactive == true).ConfigureAwait(false);
                            return (object)fleetActions;
                        case "fleet_action_run":
                        case "fleet_action_runs":
                        case "fleet-action-run":
                        case "fleet-action-runs":
                            if (!String.IsNullOrWhiteSpace(query.Status))
                            {
                                if (!Enum.TryParse(query.Status, true, out FleetActionRunStatusEnum runStatus))
                                    return (object)McpToolError.InvalidArgument("Unknown fleet action run status: " + query.Status);
                                query.Status = runStatus.ToString();
                            }
                            EnumerationResult<FleetActionRun> fleetActionRuns = await database.FleetActionRuns.EnumerateAsync(
                                callerCtx.TenantId ?? Constants.DefaultTenantId, query).ConfigureAwait(false);
                            return (object)fleetActionRuns;
                        case "fleet_action_run_target":
                        case "fleet_action_run_targets":
                        case "fleet-action-run-target":
                        case "fleet-action-run-targets":
                            if (String.IsNullOrWhiteSpace(request.RunId))
                                return (object)McpToolError.InvalidArgument("runId is required for entityType fleet_action_run_target");
                            string targetTenantId = callerCtx.TenantId ?? Constants.DefaultTenantId;
                            FleetActionRun? targetRun = await database.FleetActionRuns.ReadAsync(targetTenantId, request.RunId!).ConfigureAwait(false);
                            if (targetRun == null) return (object)McpToolError.NotFound("Fleet action run not found: " + request.RunId);
                            FleetActionTargetStatusEnum? targetStatus = null;
                            if (!String.IsNullOrWhiteSpace(query.Status))
                            {
                                if (!Enum.TryParse(query.Status, true, out FleetActionTargetStatusEnum parsedTargetStatus))
                                    return (object)McpToolError.InvalidArgument("Unknown fleet action target status: " + query.Status);
                                targetStatus = parsedTargetStatus;
                            }
                            EnumerationResult<FleetActionRunTarget> targets = await database.FleetActionRunTargets.EnumerateByRunAsync(
                                targetTenantId, targetRun.Id, targetStatus, query).ConfigureAwait(false);
                            if (request.IncludeOutput == true) return (object)targets;
                            return (object)EnumerationResult<FleetActionRunTargetSummary>.Mapped(targets, targets.Objects.Select(FleetActionRunTargetSummary.FromTarget).ToList());
                        case "blackbox":
                        case "black_box":
                        case "blackbox_entries":
                        case "blackbox-entries":
                            if (blackBox == null) return (object)McpToolError.Unavailable("The black box is not available on this server.");
                            BlackBoxEnumerateRequest blackBoxQuery = McpToolHelpers.Paged(new BlackBoxEnumerateRequest
                            {
                                Order = query.Order,
                                CreatedAfter = query.CreatedAfter,
                                CreatedBefore = query.CreatedBefore,
                                FleetId = query.FleetId,
                                VesselId = query.VesselId,
                                VoyageId = query.VoyageId,
                                MissionId = query.MissionId,
                                CaptainId = query.CaptainId,
                                SearchText = String.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim()
                            }, query);
                            if (!String.IsNullOrWhiteSpace(query.Status))
                            {
                                if (!Armada.Core.EnumNames.TryParse(query.Status.Trim(), true, out BlackBoxResolutionEnum blackBoxResolution) || blackBoxResolution == BlackBoxResolutionEnum.Unknown)
                                    return (object)McpToolError.InvalidArgument("Unknown black box resolution: " + query.Status + " (Open, Resolved, Duplicate, WontFix or ArmadaFixed)");
                                blackBoxQuery.Resolution = blackBoxResolution;
                            }

                            return (object)await blackBox.EnumerateAsync(callerCtx, blackBoxQuery).ConfigureAwait(false);
                        case "reveals":
                        case "reveal":
                            // Who was shown which token, when and why. Never a value, and never another tenant's.
                            return (object)await database.Reveals.EnumerateAsync(
                                callerCtx.TenantId ?? Constants.DefaultTenantId,
                                callerCtx.IsAdmin || callerCtx.IsTenantAdmin ? null : callerCtx.UserId, query).ConfigureAwait(false);
                        case "propagations":
                        case "propagation":
                            if (!String.IsNullOrWhiteSpace(request.EmployeeId)) query.Employee = request.EmployeeId;
                            if (publishing == null) return (object)McpToolError.Unavailable("Propagations are not available on this server.");
                            return (object)await publishing.PropagationsAsync(callerCtx, query, request.ReleaseId, McpToolHelpers.CallToken).ConfigureAwait(false);
                        case "outward_posts":
                        case "outward_post":
                            if (!String.IsNullOrWhiteSpace(request.EmployeeId)) query.Employee = request.EmployeeId;
                            if (publishing == null) return (object)McpToolError.Unavailable("Outward posts are not available on this server.");
                            return (object)await publishing.PostsAsync(callerCtx, query, request.ReleaseId, McpToolHelpers.CallToken).ConfigureAwait(false);
                        case "registries":
                        case "registry":
                            // How each key stands. Never its value.
                            if (releasePipeline == null) return (object)McpToolError.Unavailable("Registries are not available on this server.");
                            return (object)await releasePipeline.Parts.Registries.EnumerateAsync(callerCtx, query, McpToolHelpers.CallToken).ConfigureAwait(false);
                        case "publish_intents":
                        case "publish_intent":
                            if (releasePipeline == null) return (object)McpToolError.Unavailable("Publish intents are not available on this server.");
                            PublishIntentStateEnum? intentState = null;
                            if (!String.IsNullOrWhiteSpace(query.Status))
                            {
                                if (!Armada.Core.EnumNames.TryParse(query.Status.Trim(), true, out PublishIntentStateEnum parsedState)) return (object)McpToolError.InvalidArgument("status is one of " + String.Join(", ", Enum.GetNames<PublishIntentStateEnum>()));
                                intentState = parsedState;
                            }

                            return (object)await releasePipeline.EnumerateIntentsAsync(callerCtx, query, intentState, request.ReleaseId, McpToolHelpers.CallToken).ConfigureAwait(false);
                        case "tool_servers":
                        case "tool_server":
                            return (object)await database.ToolServers.EnumerateAsync(query, callerCtx.TenantId ?? Constants.DefaultTenantId).ConfigureAwait(false);
                        case "secret_grants":
                        case "secret_grant":
                            // Who receives which secret, where and how. Never a value.
                            if (secretGrants == null) return (object)McpToolError.Unavailable("Secret grants are not available on this server.");
                            return (object)await secretGrants.EnumerateAsync(callerCtx.TenantId ?? Constants.DefaultTenantId,
                                new SecretGrantQuery { EmployeeId = request.EmployeeId, MaxResults = query.MaxResults, Skip = query.Skip, ContinuationToken = query.ContinuationToken, Order = query.Order, CreatedAfter = query.CreatedAfter, CreatedBefore = query.CreatedBefore }).ConfigureAwait(false);
                        case "secret_uses":
                        case "secret_use":
                            return (object)await database.SecretUses.EnumerateAsync(new SecretUseQuery
                            {
                                TenantId = callerCtx.TenantId ?? Constants.DefaultTenantId, EmployeeId = request.EmployeeId, RunId = request.RunId,
                                MaxResults = query.MaxResults, Skip = query.Skip, ContinuationToken = query.ContinuationToken, Order = query.Order, CreatedAfter = query.CreatedAfter, CreatedBefore = query.CreatedBefore
                            }).ConfigureAwait(false);
                        case "triggers":
                        case "trigger":
                            // The tenant's triggers; a signing secret is never listed.
                            TriggerEnumerateRequest triggerQuery = new TriggerEnumerateRequest { EmployeeId = request.EmployeeId };
                            if (!String.IsNullOrWhiteSpace(request.Status)) triggerQuery.Enabled = String.Equals(request.Status.Trim(), "Enabled", StringComparison.OrdinalIgnoreCase) ? true
                                : String.Equals(request.Status.Trim(), "Disabled", StringComparison.OrdinalIgnoreCase) ? false : throw new ArgumentException("status of triggers is Enabled or Disabled.");
                            return (object)await database.Triggers.EnumerateAsync(query, callerCtx.TenantId ?? Constants.DefaultTenantId, triggerQuery.ToCriteria()).ConfigureAwait(false);
                        case "chat_connections":
                        case "chat_connection":
                            // How each connection stands. Never a token.
                            return (object)await ChatConnectionService.EnumerateAsync(database, query, callerCtx.TenantId ?? Constants.DefaultTenantId, null, McpToolHelpers.CallToken).ConfigureAwait(false);
                        case "chat_links":
                        case "chat_link":
                            return (object)await database.ChatLinks.EnumerateAsync(query, callerCtx.TenantId ?? Constants.DefaultTenantId, null, request.EmployeeId).ConfigureAwait(false);
                        case "chat_people":
                        case "chat_person":
                            return (object)await database.ChatPeople.EnumerateAsync(query, callerCtx.TenantId ?? Constants.DefaultTenantId, null, ChatPeopleService.ShownTo(callerCtx, null)).ConfigureAwait(false);
                        case "chat_posts":
                        case "chat_post":
                            ChatPostService.RequireReader(callerCtx);
                            ChatPostStateEnum? postState = null;
                            if (!String.IsNullOrWhiteSpace(query.Status))
                            {
                                if (!Armada.Core.EnumNames.TryParse(query.Status.Trim(), true, out ChatPostStateEnum parsedPost)) return (object)McpToolError.InvalidArgument("status is one of " + String.Join(", ", Enum.GetNames<ChatPostStateEnum>()));
                                postState = parsedPost;
                            }

                            return (object)await database.ChatPosts.EnumerateAsync(query, callerCtx.TenantId ?? Constants.DefaultTenantId, null, postState).ConfigureAwait(false);
                        case "trigger_fires":
                        case "trigger_fire":
                            if (String.IsNullOrWhiteSpace(request.TriggerId)) return (object)McpToolError.InvalidArgument("triggerId is required");
                            Trigger? firing = await database.Triggers.ReadAsync(callerCtx.TenantId ?? Constants.DefaultTenantId, request.TriggerId.Trim()).ConfigureAwait(false);
                            if (firing == null) return (object)McpToolError.NotFound("Trigger not found: " + request.TriggerId + ". List them with entityType triggers.");
                            TriggerEnumerateRequest fireQuery = new TriggerEnumerateRequest { Status = request.Status, TriggerId = firing.Id };
                            return (object)await database.TriggerFires.EnumerateAsync(query, firing.TenantId, fireQuery.ToCriteria()).ConfigureAwait(false);
                        case "secrets":
                        case "secret":
                            // The tenant's secrets by name and kind. A value is never listed, and no tool reveals one.
                            return (object)await database.VaultSecrets.EnumerateAsync(query, callerCtx.TenantId ?? Constants.DefaultTenantId).ConfigureAwait(false);
                        case "artifacts":
                        case "artifact":
                            if (!String.IsNullOrWhiteSpace(request.EmployeeId)) query.Employee = request.EmployeeId;
                            query.LineageId = request.LineageId;
                            query.ConversationId = request.ConversationId;
                            if (artifacts == null) return (object)McpToolError.Unavailable("Artifacts are not available on this server.");
                            return (object)await artifacts.EnumerateAsync(callerCtx, query).ConfigureAwait(false);
                        case "scratch_workspaces":
                        case "scratch_workspace":
                            if (!String.IsNullOrWhiteSpace(request.EmployeeId)) query.Employee = request.EmployeeId;
                            if (scratchWorkspaces == null) return (object)McpToolError.Unavailable("Scratch workspaces are not available on this server.");
                            return (object)await scratchWorkspaces.EnumerateAsync(callerCtx, query).ConfigureAwait(false);
                        case "reports":
                        case "report":
                            // Reports the caller may read; a status filters the health.
                            if (reports == null) return (object)McpToolError.Unavailable("Reports are not available on this server.");
                            ReportEnumerateRequest reportQuery = JsonSerializer.Deserialize<ReportEnumerateRequest>(JsonSerializer.Serialize(query)) ?? new ReportEnumerateRequest();
                            reportQuery.EmployeeId = request.EmployeeId;
                            if (!String.IsNullOrWhiteSpace(query.Status))
                            {
                                if (!Armada.Core.EnumNames.TryParse(query.Status.Trim(), true, out ReportHealthEnum reportHealth))
                                    return (object)McpToolError.InvalidArgument("Unknown report health: " + query.Status + " (Healthy, AtRisk, Unhealthy or Unknown)");
                                reportQuery.Health = reportHealth;
                            }

                            return (object)await reports.EnumerateAsync(callerCtx, reportQuery).ConfigureAwait(false);
                        case "notification_endpoints":
                        case "notification_endpoint":
                            // The tenant's endpoints, without any secret. Tenant admins only, as on REST.
                            if (!callerCtx.IsAdmin && !callerCtx.IsTenantAdmin || !String.IsNullOrEmpty(callerCtx.EmployeeId))
                                return (object)McpToolError.Forbidden("Notification endpoints are listed for tenant admins.");
                            return (object)await database.NotificationEndpoints.EnumerateAsync(callerCtx.IsAdmin ? null : callerCtx.TenantId ?? Constants.DefaultTenantId, query).ConfigureAwait(false);
                        default:
                            return (object)McpToolError.InvalidArgument("Unknown entity type: " + entityType + ". Valid types: inbox, cli_permission_rules, cli_permission_requests, fleets, vessels, captains, missions, voyages, docks, events, merge_queue, executives, conversations, conversation_messages, conversation_tool_calls, proposals, employees, employee_revisions, lineages, freezes, guard_events, budgets, team_connections, trials, peers, agent_audit, agent_tasks, consults, messages, message_threads, escalations, disputes, findings, standing_orders, wakes, prompt_templates, pipelines, playbooks, workflow_profiles, project_profiles, skills, check_runs, releases, jobs, model_endpoints, vessel_import_batch, fleet_action, fleet_action_run, fleet_action_run_target, vessel_health, blackbox, reveals, secrets, secret_grants, secret_uses, artifacts, scratch_workspaces, propagations, outward_posts, registries, publish_intents, tool_servers, reports, notification_endpoints, triggers, trigger_fires, chat_connections, chat_links, chat_people, chat_posts");
                    }
                });
        }

        private static string? ViewerUserIdOf(AuthContext ctx)
        {
            // Configuration entities a regular user sees: the tenant-wide ones plus their own (ScopedVisibility.CanView),
            // applied in the data source before counting.
            return ctx.IsAdmin || ctx.IsTenantAdmin ? null : ctx.UserId;
        }

        /// <summary>
        /// Owner scope for owned entities whose query carries TenantId/UserId (the same rule REST applies): a global
        /// admin is unscoped, a tenant admin is scoped to the tenant, and a regular user to their own records.
        /// </summary>
        private static void ApplyOwnerScope(AuthContext ctx, out string? tenantId, out string? userId)
        {
            tenantId = null;
            userId = null;
            if (ctx.IsAdmin) return;
            tenantId = ctx.TenantId ?? Constants.DefaultTenantId;
            if (!ctx.IsTenantAdmin) userId = ctx.UserId;
        }

        // "source" is one argument with a value set per entity type.
        private static T? ParseSource<T>(string? value) where T : struct, Enum
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            if (Armada.Core.EnumNames.TryParse(value.Trim(), true, out T parsed)) return parsed;
            throw new ArgumentException("source must be one of " + String.Join(", ", Enum.GetNames<T>()) + ".");
        }

        private static DateTime? SelectionDate(string? value)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            if (!DateTimeOffset.TryParse(value, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal, out DateTimeOffset result))
                throw new ArgumentException("Selection date filters must be ISO 8601 timestamps.");
            return result.UtcDateTime;
        }
    }
}
