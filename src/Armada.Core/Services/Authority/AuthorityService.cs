namespace Armada.Core.Services.Authority
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Publishing;
    using Armada.Core.Settings;

    /// <summary>
    /// The one place that answers whether a caller may do something: a person, a credential or the run of an employee. It
    /// gathers the facts and <see cref="AuthorityDecisionTable"/> decides. Thread safe.
    /// </summary>
    public sealed class AuthorityService
    {
        #region Public-Members

        /// <summary>
        /// Event written when an item stops with its grantor's right, addressed to the owner of the employee's root.
        /// </summary>
        public const string StoppedEvent = "authority.stopped";

        /// <summary>
        /// Approvals lent to harness tokens.
        /// </summary>
        public ApprovalLendingService Lending { get; }

        /// <summary>
        /// Standing approvals of the proposals for commands on hosts.
        /// </summary>
        public StandingApprovalService Standing { get; }

        /// <summary>
        /// Counts running work for a parallel limit. While it is null, an item with the limit covers nothing.
        /// </summary>
        public IAuthorityUsage? Usage { get; set; } = null;

        /// <summary>
        /// Names the people behind a lineage. Null until lineages exist.
        /// </summary>
        public ILineagePeople? LineagePeople { get; set; } = null;

        /// <summary>
        /// Narrows the authority of the runs of a lineage that a trigger started to the part a person chose (AG-5.7), or null.
        /// </summary>
        public ILineageAuthorityLimit? AuthorityLimit { get; set; } = null;

        /// <summary>
        /// Server settings, for the landing mode of a vessel that names none. Null reads as the built-in default.
        /// </summary>
        public ArmadaSettings? Settings
        {
            get => _Needs.Settings;
            set => _Needs.Settings = value;
        }

        #endregion

        #region Private-Members

        private const int _MaxAdmins = 10;
        private readonly DatabaseDriver _Database;
        private readonly AuthorityItemResolver _Items;
        private readonly AuthorityNeedsReader _Needs;
        private readonly IFreezeGate _Freezes;
        private readonly OutwardLimits _Outward;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public AuthorityService(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Items = new AuthorityItemResolver(database);
            _Needs = new AuthorityNeedsReader(database);
            _Freezes = new FreezeGate(database);
            _Outward = new OutwardLimits(database);
            Lending = new ApprovalLendingService(database);
            Standing = new StandingApprovalService(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Answer whether a caller may perform an act. Nothing is recorded but the notice that an item stopped.
        /// </summary>
        /// <param name="actor">Caller.</param>
        /// <param name="act">What it asks for.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Allowed with the items that allow it, NeedsApproval with the missing kind and the approvers, or Refused.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<AuthorityDecision> EvaluateAsync(AuthContext actor, AuthorityAct act, CancellationToken token = default)
        {
            DateTime started = DateTime.UtcNow;
            AuthorityDecision decision = await EvaluateAsync(actor, act, null, token).ConfigureAwait(false);
            DecisionTelemetry.Decided(decision.Outcome, act.Requirement?.ActionClass, CallerKinds.Of(actor));
            if (CallerKinds.IsRun(actor)) LineageTrace.Record(LineageTrace.AuthoritySpan, RunWork.Of(actor), started, DateTime.UtcNow, TelemetryLabel.Name(decision.Outcome), "armada.act", act.Name);
            return decision;
        }

        /// <summary>
        /// Tell the owners about every item that stopped because a person lost a right. Call it when a user changes or goes.
        /// </summary>
        /// <param name="userId">The person.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number of items that no longer apply.</returns>
        public async Task<int> NoticeGrantorAsync(string userId, CancellationToken token = default)
        {
            List<AuthorityItem> items = await _Database.AuthorityItems.EnumerateByGrantorAsync(userId, token).ConfigureAwait(false);
            await ResolveAsync(items, DateTime.UtcNow, token).ConfigureAwait(false);
            return items.Count(i => i.State == AuthorityItemStateEnum.Stopped);
        }

        /// <summary>
        /// The tools a caller may call, for the list it is shown.
        /// </summary>
        /// <param name="actor">Caller.</param>
        /// <param name="toolNames">Registered tools.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The names to show. A tool that serves more than one kind of act is shown when some use of it is open to the
        /// caller, and an executive also sees the tools its authority could be widened to.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<HashSet<string>> ListToolsAsync(AuthContext actor, IEnumerable<string> toolNames, CancellationToken token = default)
        {
            if (actor == null) throw new ArgumentNullException(nameof(actor));
            if (toolNames == null) throw new ArgumentNullException(nameof(toolNames));
            AuthorityCallerEnum caller = CallerKinds.Of(actor);
            HashSet<string> shown = new HashSet<string>(StringComparer.Ordinal);
            AuthorityActor? employee = caller == AuthorityCallerEnum.Employee ? await ReadActorAsync(actor, null, token).ConfigureAwait(false) : null;
            List<LentApproval> lent = caller == AuthorityCallerEnum.Harness ? await Lending.ReadActiveAsync(actor, token).ConfigureAwait(false) : new List<LentApproval>();
            foreach (string name in toolNames)
            {
                AuthorizationRequirement requirement = McpToolAuthorizationRegistry.GetOrDefault(name);
                bool show = employee != null ? IsShown(actor, employee, name, requirement) : IsShown(actor, caller, lent, requirement);
                if (show) shown.Add(name);
            }

            return shown;
        }

        /// <summary>
        /// Which of its tools a caller is sent, and the tokens they may cost.
        /// </summary>
        /// <param name="actor">Caller.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The plan.</returns>
        /// <exception cref="ArgumentNullException">Thrown when actor is null.</exception>
        public async Task<ToolOfferPlan> PlanToolsAsync(AuthContext actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(actor);
            if (CallerKinds.Of(actor) != AuthorityCallerEnum.Employee) return ToolOffers.ForPerson();
            if (await IsConsultAsync(actor, token).ConfigureAwait(false)) return ToolOffers.ForConsult();
            AuthorityActor employee = await ReadActorAsync(actor, null, token).ConfigureAwait(false);
            HashSet<AuthorityKindEnum> kinds = employee.Items.Where(i => i.State == AuthorityItemStateEnum.Active).Select(i => i.Kind).ToHashSet();
            List<string> held = McpToolAuthorizationRegistry.GetDeclaredTools()
                .Where(name => McpToolAuthorizationRegistry.GetOrDefault(name).Authority is AuthorityKindEnum kind && kinds.Contains(kind))
                .OrderBy(name => name, StringComparer.Ordinal).ToList();
            return String.IsNullOrEmpty(actor.MissionId) ? ToolOffers.ForTurn(employee.Employee?.HasOffice == true, held) : ToolOffers.ForMission(employee.Mission, held);
        }

        /// <summary>
        /// Whether a caller answers a consult: it reads, and may ask somebody else.
        /// </summary>
        /// <param name="actor">Caller.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True for a consult.</returns>
        /// <exception cref="ArgumentNullException">Thrown when actor is null.</exception>
        public async Task<bool> IsConsultAsync(AuthContext actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(actor);
            return !String.IsNullOrEmpty(actor.TurnId) && String.IsNullOrEmpty(actor.ConversationId)
                && (await _Database.Turns.ReadAsync(actor.TurnId, token).ConfigureAwait(false))?.Kind == TurnKindEnum.Consult;
        }

        #endregion

        #region Internal-Methods

        internal async Task<AuthorityDecision> EvaluateAsync(AuthContext actor, AuthorityAct act, List<AuthorityItem>? drafts, CancellationToken token)
        {
            if (actor == null) throw new ArgumentNullException(nameof(actor));
            if (act == null) throw new ArgumentNullException(nameof(act));
            DateTime now = DateTime.UtcNow;
            AuthorizationRequirement? requirement = act.Requirement;
            AuthorityFacts facts = new AuthorityFacts
            {
                Caller = CallerKinds.Of(actor),
                IsDeclared = requirement?.ActionClass != null,
                IsRead = requirement?.ActionClass == ToolActionClassEnum.Read,
                Audience = requirement?.Audience ?? ToolAudienceEnum.Anyone,
                HasRole = AuthorityKindCatalog.Holds(requirement?.Level ?? PermissionLevel.AdminOnly, actor.IsAdmin, actor.IsTenantAdmin),
                IsServerWide = requirement?.ActionClass != null && requirement.Level == PermissionLevel.AdminOnly && !HostCommandRule.StoresCommand(act.Name),
                OnForeignHarbor = act.RunsOnHarbor && !actor.IsAdmin
                    && (act.HarborOwnerUserId == null || !String.Equals(act.HarborOwnerUserId, actor.UserId, StringComparison.Ordinal))
            };

            ActRefusal? held = null;
            if (act.PersonOnly != null)
            {
                facts.IsPersonOnly = true;
                facts.NeedsElevation = act.PersonOnly.NeedsElevation || (!act.PersonOnly.TakesPassword && CallerKinds.KeepsSessionOnDisk(actor.CredentialClient));
                facts.IsElevated = CallerKinds.IsElevated(actor, now);
                facts.AllowsProvisioning = act.PersonOnly.AllowsProvisioning;
                if (act.PersonOnly.StaysAtAdmiral && facts.Caller == AuthorityCallerEnum.Person)
                {
                    facts.IsRelayed = actor.IsRelayed;
                    held = await AccountChangeService.ReadHoldAsync(_Database, actor, now, token).ConfigureAwait(false);
                    facts.IsAccountHeld = held != null;
                }

                // A harness token works on MCP and nowhere else, so nothing lent to it counts on another surface.
                facts.IsLent = act.Surface == PersonOnlySurfaceEnum.Tool && facts.Caller == AuthorityCallerEnum.Harness && act.PersonOnly.LendableKind.HasValue
                    && await Lending.CoversAsync(actor, act.PersonOnly.LendableKind.Value, act.Json, token).ConfigureAwait(false);
            }

            if (facts.Caller == AuthorityCallerEnum.Employee && facts.Audience == ToolAudienceEnum.Holder) facts.IsFrozen = await IsFrozenAsync(actor, token).ConfigureAwait(false);

            AuthorityActor? employee = null;
            AuthorityCoverage coverage = new AuthorityCoverage();
            if (facts.Caller == AuthorityCallerEnum.Employee && facts.IsDeclared && !facts.IsPersonOnly && facts.Audience == ToolAudienceEnum.Anyone)
            {
                employee = await ReadActorAsync(actor, drafts, token).ConfigureAwait(false);
                AuthorityNeeds needs = await _Needs.ReadAsync(act, employee.TenantId, employee.Employee?.Id, token).ConfigureAwait(false);
                coverage = await CoverAsync(employee, needs, token).ConfigureAwait(false);
                facts.Target = needs.Target;
                facts.IsFreeze = act.Name == AuthorityNeedsReader.FreezeTool;
                facts.IsDutyTool = IsDutyTool(employee, act.Name) || await OwnNoteActs.IsAsync(_Database, employee, act, token).ConfigureAwait(false);
                facts.Directs = employee.Directs;
                facts.Coverage = coverage.State;
                facts.PersonBehindCan = await PersonBehindCanAsync(actor, employee.TenantId, requirement!.Level, needs.Demands.Select(d => d.Kind).ToList(), token).ConfigureAwait(false);
            }

            AuthorityDecisionRow row = AuthorityDecisionTable.Find(facts);
            AuthorityDecision decision = new AuthorityDecision { Outcome = row.Outcome, Reason = row.Reason, Code = row.Code, Act = act.Name, Directs = facts.Directs };
            if (row.Reason == AuthorityReasonEnum.CoveredByItem) decision.ItemIds = coverage.ItemIds;
            if (row.Reason == AuthorityReasonEnum.LentApproval) decision.LentKind = act.PersonOnly!.LendableKind;
            if (row.Outcome == AuthorityOutcomeEnum.NeedsApproval)
            {
                decision.MissingKind = coverage.Missing?.Kind;
                if (coverage.Missing != null) decision.MissingScopes = NarrowestScopes(coverage.Missing);
                decision.Approvers = await ApproversAsync(employee!, act, row.Reason, requirement!.Level, coverage.Missing, token).ConfigureAwait(false);
            }

            decision.Message = row.Reason == AuthorityReasonEnum.AccountHeld && held != null ? held.Message : AuthorityText.Explain(decision, act);
            return decision;
        }

        // Whether a run holds everything a list of demands asks for, under the same rules as a call.
        internal async Task<bool> HoldsAsync(AuthContext auth, AuthorityActor actor, IReadOnlyList<AuthorityDemand> demands, CancellationToken token)
        {
            AuthorityNeeds needs = new AuthorityNeeds();
            needs.Demands.AddRange(demands);
            if ((await CoverAsync(actor, needs, token).ConfigureAwait(false)).State != AuthorityCoverageEnum.Covered) return false;
            return await PersonBehindCanAsync(auth, actor.TenantId, PermissionLevel.Authenticated, demands.Select(d => d.Kind).ToList(), token).ConfigureAwait(false);
        }

        // Who may allow the landing of work that an employee asked for.
        internal async Task<List<AuthorityApprover>> LandingApproversAsync(string tenantId, string? employeeId, string missionId, AuthorityDemand missing, CancellationToken token)
        {
            AuthorityActor actor = new AuthorityActor { TenantId = tenantId };
            if (!String.IsNullOrEmpty(employeeId)) actor.Employee = await _Database.Employees.ReadAsync(tenantId, employeeId, token).ConfigureAwait(false);
            AuthorityAct act = AuthorityAct.ForTool("retry_landing", System.Text.Json.JsonSerializer.Serialize(new { missionId }));
            return await ApproversAsync(actor, act, AuthorityReasonEnum.NotGranted, act.Requirement!.Level, missing, token).ConfigureAwait(false);
        }

        internal async Task ResolveAsync(List<AuthorityItem> items, DateTime nowUtc, CancellationToken token)
        {
            foreach (AuthorityItem item in items)
            {
                item.State = await _Items.ResolveAsync(item, nowUtc, token).ConfigureAwait(false);
                if (item.State == AuthorityItemStateEnum.Stopped && !item.StoppedNoticeUtc.HasValue) await TellOwnerAsync(item, nowUtc, token).ConfigureAwait(false);
            }
        }

        internal Task<bool> PersonCanAsync(string? userId, string tenantId, PermissionLevel level, CancellationToken token)
        {
            return _Items.PersonCanAsync(userId, tenantId, level, token);
        }

        #endregion

        #region Private-Methods

        internal async Task<AuthorityActor> ReadActorAsync(AuthContext auth, List<AuthorityItem>? drafts, CancellationToken token)
        {
            AuthorityActor actor = new AuthorityActor { TenantId = String.IsNullOrEmpty(auth.TenantId) ? Constants.DefaultTenantId : auth.TenantId };
            if (!String.IsNullOrEmpty(auth.MissionId)) actor.Mission = await _Database.Missions.ReadAsync(actor.TenantId, auth.MissionId, token).ConfigureAwait(false);
            string? employeeId = !String.IsNullOrEmpty(auth.EmployeeId) ? auth.EmployeeId : actor.Mission?.EmployeeId;
            if (!String.IsNullOrEmpty(employeeId)) actor.Employee = await _Database.Employees.ReadAsync(actor.TenantId, employeeId, token).ConfigureAwait(false);
            actor.MissionId = auth.MissionId;
            actor.ConversationId = auth.ConversationId;
            actor.LineageId = auth.LineageId;
            actor.Directs = !String.IsNullOrEmpty(auth.TurnId) || !String.IsNullOrEmpty(auth.ConversationId);
            if (actor.Employee == null || actor.Employee.Status == EmployeeStatusEnum.Retired) return actor;

            actor.Items = await _Database.AuthorityItems.EnumerateHeldAsync(actor.TenantId, actor.Employee.Id, token).ConfigureAwait(false);
            await ResolveAsync(actor.Items, DateTime.UtcNow, token).ConfigureAwait(false);
            if (AuthorityLimit != null && !String.IsNullOrEmpty(auth.LineageId))
            {
                HashSet<AuthorityKindEnum>? allowed = await AuthorityLimit.ReadAllowedKindsAsync(actor.TenantId, auth.LineageId, token).ConfigureAwait(false);
                if (allowed != null) actor.Items = actor.Items.Where(i => allowed.Contains(i.Kind)).ToList();
            }

            if (drafts != null) actor.Items.AddRange(drafts);
            actor.Directs = actor.Directs || actor.Employee.HasOffice || actor.Items.Any(i => i.State == AuthorityItemStateEnum.Active);
            if (!actor.Directs)
            {
                List<Employee> below = await _Database.Employees.EnumerateSubtreeAsync(actor.TenantId, actor.Employee.Id, token).ConfigureAwait(false);
                actor.Directs = below.Any(e => e.Id != actor.Employee.Id && e.Status != EmployeeStatusEnum.Retired);
            }

            return actor;
        }

        // The run of a mission of 1.x names its employee and lineage only through the mission.
        private async Task<bool> IsFrozenAsync(AuthContext auth, CancellationToken token)
        {
            string tenantId = String.IsNullOrEmpty(auth.TenantId) ? Constants.DefaultTenantId : auth.TenantId;
            Mission? mission = String.IsNullOrEmpty(auth.MissionId) ? null : await _Database.Missions.ReadAsync(tenantId, auth.MissionId, token).ConfigureAwait(false);
            return await _Freezes.FindHoldAsync(tenantId, String.IsNullOrEmpty(auth.EmployeeId) ? mission?.EmployeeId : auth.EmployeeId, String.IsNullOrEmpty(auth.LineageId) ? mission?.LineageId : auth.LineageId, token).ConfigureAwait(false) != null;
        }

        // A mission has one duty, and the tools of that duty. A turn without a mission has no stage work. Every run stores and
        // reads artifacts (AG-6.9): the service keeps it to its own mission and lineage, the size limits and the redactor.
        private static bool IsDutyTool(AuthorityActor actor, string toolName)
        {
            if (DutyToolScope.ArtifactTools.Contains(toolName, StringComparer.Ordinal)) return true;
            return actor.Mission != null && DutyCatalog.For(DutyResolver.OfOrBuild(actor.Mission)).ToolScope.Contains(toolName, StringComparer.Ordinal);
        }

        private async Task<AuthorityCoverage> CoverAsync(AuthorityActor actor, AuthorityNeeds needs, CancellationToken token)
        {
            AuthorityCoverage coverage = new AuthorityCoverage();
            foreach (AuthorityDemand demand in needs.Demands)
            {
                AuthorityCoverageEnum best = AuthorityCoverageEnum.NotGranted;
                string? itemId = null;
                foreach (AuthorityItem item in actor.Items.Where(i => i.Kind == demand.Kind))
                {
                    AuthorityCoverageEnum state = await CoverAsync(actor, item, demand, token).ConfigureAwait(false);
                    if (Rank(state) > Rank(best)) best = state;
                    if (state != AuthorityCoverageEnum.Covered) continue;
                    itemId = item.Id;
                    break;
                }

                if (best != AuthorityCoverageEnum.Covered)
                {
                    coverage.State = best;
                    coverage.Missing = demand;
                    coverage.ItemIds.Clear();
                    return coverage;
                }

                coverage.State = AuthorityCoverageEnum.Covered;
                if (!String.IsNullOrEmpty(itemId) && !coverage.ItemIds.Contains(itemId)) coverage.ItemIds.Add(itemId);
            }

            return coverage;
        }

        private async Task<AuthorityCoverageEnum> CoverAsync(AuthorityActor actor, AuthorityItem item, AuthorityDemand demand, CancellationToken token)
        {
            if (!AuthorityKindCatalog.Reaches(item.Scopes, demand)) return item.State == AuthorityItemStateEnum.Active ? AuthorityCoverageEnum.OutOfScope : AuthorityCoverageEnum.NotGranted;
            switch (item.State)
            {
                case AuthorityItemStateEnum.Active when item.Kind == AuthorityKindEnum.PostOutward || item.Kind == AuthorityKindEnum.UseChat:
                    if (!await _Outward.IsWithinRateAsync(actor, item, demand, token).ConfigureAwait(false)) return AuthorityCoverageEnum.LimitReached;
                    if (item.Kind == AuthorityKindEnum.UseChat) return AuthorityCoverageEnum.Covered;
                    return item.AfterUntrusted || !await _Outward.HasReadUntrustedAsync(actor, token).ConfigureAwait(false) ? AuthorityCoverageEnum.Covered : AuthorityCoverageEnum.ReadUntrusted;
                case AuthorityItemStateEnum.Active: return await IsWithinLimitsAsync(actor, item, demand, token).ConfigureAwait(false) ? AuthorityCoverageEnum.Covered : AuthorityCoverageEnum.LimitReached;
                case AuthorityItemStateEnum.Expired: return AuthorityCoverageEnum.Expired;
                case AuthorityItemStateEnum.Stopped: return AuthorityCoverageEnum.GrantorLostRights;
                default: return AuthorityCoverageEnum.NotGranted;
            }
        }

        private static int Rank(AuthorityCoverageEnum state)
        {
            switch (state)
            {
                case AuthorityCoverageEnum.Covered: return 6;
                case AuthorityCoverageEnum.LimitReached: return 5;
                case AuthorityCoverageEnum.ReadUntrusted: return 4;
                case AuthorityCoverageEnum.GrantorLostRights: return 3;
                case AuthorityCoverageEnum.Expired: return 2;
                case AuthorityCoverageEnum.OutOfScope: return 1;
                default: return 0;
            }
        }

        private async Task<bool> IsWithinLimitsAsync(AuthorityActor actor, AuthorityItem item, AuthorityDemand demand, CancellationToken token)
        {
            string employeeId = actor.Employee!.Id;
            if (item.ParallelLimit.HasValue && demand.AddsWork)
            {
                if (Usage == null) return false;
                if (await Usage.CountRunningAsync(actor.TenantId, employeeId, token).ConfigureAwait(false) >= item.ParallelLimit.Value) return false;
            }

            if (!item.HeadcountLimit.HasValue && !item.DepthLimit.HasValue) return true;
            List<Employee> below = (await _Database.Employees.EnumerateSubtreeAsync(actor.TenantId, employeeId, token).ConfigureAwait(false))
                .Where(e => e.Id != employeeId && e.Status != EmployeeStatusEnum.Retired).ToList();
            if (item.HeadcountLimit.HasValue && below.Count >= item.HeadcountLimit.Value) return false;

            // A hire is a direct report, so it stands one level below the caller.
            return !item.DepthLimit.HasValue || item.DepthLimit.Value >= 1;
        }

        internal async Task<bool> PersonBehindCanAsync(AuthContext auth, string tenantId, PermissionLevel level, List<AuthorityKindEnum> kinds, CancellationToken token)
        {
            List<PermissionLevel> levels = kinds.Select(k => AuthorityKindCatalog.For(k).GrantorLevel).Append(level).Distinct().ToList();
            if (LineagePeople != null && !String.IsNullOrEmpty(auth.LineageId))
            {
                foreach (string userId in await LineagePeople.ReadUserIdsAsync(tenantId, auth.LineageId, token).ConfigureAwait(false))
                {
                    foreach (PermissionLevel needed in levels)
                    {
                        if (!await _Items.PersonCanAsync(userId, tenantId, needed, token).ConfigureAwait(false)) return false;
                    }
                }

                return true;
            }

            // A turn is always somebody's request. Until its lineage is recorded, that is the owner of its conversation.
            if (!String.IsNullOrEmpty(auth.ConversationId) && !String.IsNullOrEmpty(auth.UserId))
            {
                foreach (PermissionLevel needed in levels)
                {
                    if (!await _Items.PersonCanAsync(auth.UserId, tenantId, needed, token).ConfigureAwait(false)) return false;
                }

                return true;
            }

            // A mission or conversation token of 1.x carries the roles of the person it was made for.
            if (String.IsNullOrEmpty(auth.RunTokenId) && String.IsNullOrEmpty(auth.EmployeeId)) return levels.All(l => AuthorityKindCatalog.Holds(l, auth.IsAdmin, auth.IsTenantAdmin));
            return true;
        }

        private async Task<List<AuthorityApprover>> ApproversAsync(AuthorityActor actor, AuthorityAct act, AuthorityReasonEnum reason, PermissionLevel level, AuthorityDemand? missing, CancellationToken token)
        {
            List<AuthorityApprover> approvers = new List<AuthorityApprover>();
            List<Employee> above = new List<Employee>();
            if (actor.Employee != null)
            {
                Dictionary<string, Employee> chain = (await _Database.Employees.EnumerateChainAsync(actor.TenantId, actor.Employee.Id, token).ConfigureAwait(false)).ToDictionary(e => e.Id, StringComparer.Ordinal);
                Employee? next = actor.Employee;
                while (next != null && next.ParentEmployeeId != null && chain.Remove(next.ParentEmployeeId, out Employee? parent))
                {
                    above.Add(parent);
                    next = parent;
                }
            }

            // The limit of the person behind follows the request up the tree, so no manager can take such an act on.
            if (reason != AuthorityReasonEnum.PersonBehindCannot && missing != null)
            {
                foreach (Employee manager in above.Where(e => e.Status == EmployeeStatusEnum.Active))
                {
                    if (await CanTakeOnAsync(actor, manager, act, token).ConfigureAwait(false))
                        approvers.Add(new AuthorityApprover { Kind = AuthorityApproverKindEnum.Employee, Id = manager.Id, Name = manager.Name, Because = "A manager that may act for its team" });
                }
            }

            List<PermissionLevel> levels = new List<PermissionLevel> { level };
            if (missing != null) levels.Add(AuthorityKindCatalog.For(missing.Kind).GrantorLevel);
            string? ownerId = (above.LastOrDefault() ?? actor.Employee)?.OwnerUserId;
            HashSet<string> added = new HashSet<string>(StringComparer.Ordinal);
            if (!String.IsNullOrEmpty(ownerId)) await AddApproverAsync(approvers, added, await _Database.Users.ReadByIdAsync(ownerId, token).ConfigureAwait(false), actor.TenantId, levels, "Owner of the organization the employee belongs to", token).ConfigureAwait(false);

            // One page is enough to name someone, because the list is for the caller to read and not the check itself.
            EnumerationResult<UserMaster> users = await _Database.Users.EnumerateAsync(actor.TenantId, new EnumerationQuery(200) { Order = EnumerationOrderEnum.CreatedAscending }, token).ConfigureAwait(false);
            foreach (UserMaster user in users.Objects.Where(u => u.IsTenantAdmin || u.IsAdmin))
            {
                if (added.Count > _MaxAdmins) break;
                await AddApproverAsync(approvers, added, user, actor.TenantId, levels, "Tenant admin", token).ConfigureAwait(false);
            }

            return approvers;
        }

        internal async Task<bool> CanTakeOnAsync(AuthorityActor actor, Employee manager, AuthorityAct act, CancellationToken token)
        {
            AuthorityActor above = new AuthorityActor { TenantId = actor.TenantId, Employee = manager };
            above.Items = await _Database.AuthorityItems.EnumerateHeldAsync(actor.TenantId, manager.Id, token).ConfigureAwait(false);
            if (!above.Items.Any(i => i.Kind == AuthorityKindEnum.ActForTeam)) return false;
            await ResolveAsync(above.Items, DateTime.UtcNow, token).ConfigureAwait(false);
            AuthorityDemand forTeam = new AuthorityDemand(AuthorityKindEnum.ActForTeam);
            foreach (Employee employee in await _Database.Employees.EnumerateChainAsync(actor.TenantId, actor.Employee!.Id, token).ConfigureAwait(false)) forTeam.With(AuthorityScopeKindEnum.Subtree, employee.Id);
            if (!above.Items.Any(i => i.Kind == AuthorityKindEnum.ActForTeam && i.State == AuthorityItemStateEnum.Active && AuthorityKindCatalog.Reaches(i.Scopes, forTeam))) return false;

            // The act is judged again as the manager's own, under the items it may pass down.
            above.Items = above.Items.Where(i => i.Delegable).ToList();
            AuthorityNeeds needs = await _Needs.ReadAsync(act, actor.TenantId, manager.Id, token).ConfigureAwait(false);
            if (needs.Target == AuthorityTargetEnum.Outside || needs.Target == AuthorityTargetEnum.OwnDefinition) return false;
            return (await CoverAsync(above, needs, token).ConfigureAwait(false)).State == AuthorityCoverageEnum.Covered;
        }

        private async Task AddApproverAsync(List<AuthorityApprover> approvers, HashSet<string> added, UserMaster? user, string tenantId, List<PermissionLevel> levels, string because, CancellationToken token)
        {
            if (user == null || added.Contains(user.Id)) return;
            foreach (PermissionLevel level in levels)
            {
                if (!await _Items.PersonCanAsync(user.Id, tenantId, level, token).ConfigureAwait(false)) return;
            }

            added.Add(user.Id);
            string name = (user.FirstName + " " + user.LastName).Trim();
            approvers.Add(new AuthorityApprover { Kind = AuthorityApproverKindEnum.Person, Id = user.Id, Name = name.Length > 0 ? name : user.Email, Because = because });
        }

        private async Task TellOwnerAsync(AuthorityItem item, DateTime nowUtc, CancellationToken token)
        {
            if (!await _Database.AuthorityItems.MarkStoppedNoticeAsync(item.Id, nowUtc, token).ConfigureAwait(false)) return;
            item.StoppedNoticeUtc = nowUtc;
            List<Employee> chain = await _Database.Employees.EnumerateChainAsync(item.TenantId!, item.EmployeeId, token).ConfigureAwait(false);
            Employee? holder = chain.FirstOrDefault(e => e.Id == item.EmployeeId);
            Employee? root = chain.FirstOrDefault(e => String.IsNullOrEmpty(e.ParentEmployeeId));
            ArmadaEvent notice = new ArmadaEvent(StoppedEvent, (holder?.Name ?? "An employee") + " may no longer " + AuthorityKindCatalog.For(item.Kind).Text
                + " without asking, because the person who granted it can no longer do it. Grant it again to bring it back.")
            {
                TenantId = item.TenantId,
                UserId = root?.OwnerUserId,
                EntityType = "employee",
                EntityId = item.EmployeeId,
                Payload = System.Text.Json.JsonSerializer.Serialize(new AuthorityEventPayload { ItemId = item.Id, Kind = item.Kind, UserId = item.GrantedByUserId })
            };
            await _Database.Events.CreateAsync(notice, token).ConfigureAwait(false);
            _Database.Changes.Raise(new RecordChange(RecordChange.AuthorityChanged, item.TenantId, item.Id, item.EmployeeId));
        }

        // The narrowest item that would cover the act: the first name of each thing it concerns.
        private static List<AuthorityScope> NarrowestScopes(AuthorityDemand demand)
        {
            AuthorityKindDefinition kind = AuthorityKindCatalog.For(demand.Kind);
            List<AuthorityScope> scopes = kind.Scopes.Where(demand.Subjects.ContainsKey).Select(s => new AuthorityScope(s, demand.Subjects[s][0])).ToList();
            if (scopes.Any(s => s.Kind == AuthorityScopeKindEnum.Vessel)) scopes.RemoveAll(s => s.Kind == AuthorityScopeKindEnum.Fleet);
            // A named vessel means a dock of it, so only another workspace kind is worth a scope of its own.
            if (scopes.Any(s => s.Kind == AuthorityScopeKindEnum.Vessel)) scopes.RemoveAll(s => s.Kind == AuthorityScopeKindEnum.WorkspaceKind && s.Value == nameof(WorkspaceKindEnum.Dock));
            if (scopes.Any(s => s.Kind == AuthorityScopeKindEnum.Captain)) scopes.RemoveAll(s => s.Kind != AuthorityScopeKindEnum.Captain && s.Kind != AuthorityScopeKindEnum.Duty);
            return scopes;
        }

        private static bool IsShown(AuthContext actor, AuthorityCallerEnum caller, List<LentApproval> lent, AuthorizationRequirement requirement)
        {
            if (requirement.Audience == ToolAudienceEnum.RunsOnly) return false;
            if (!AuthorityKindCatalog.Holds(requirement.Level, actor.IsAdmin, actor.IsTenantAdmin)) return false;
            if (caller == AuthorityCallerEnum.Person) return true;
            return requirement.PersonOnly.All(o => !o.IsWholeOperation || lent.Any(l => l.Kind == o.Act.LendableKind));
        }

        // A tool for runs that the duty does not name. A model calls only what it is shown, so a turn sees what it assigns,
        // reports and ends a wake with; the submit tools of stages and releases stay out of its list.
        private static bool IsRunToolShown(AuthContext actor, AuthorityActor employee, AuthorizationRequirement requirement)
        {
            if (requirement.ResourceType == "CliPermission") return true;
            // Whoever answers a person in a conversation may ask that person.
            if (requirement.ResourceType == "ConversationQuestion") return !String.IsNullOrEmpty(actor.ConversationId);
            if (employee.Mission != null) return employee.Directs && (requirement.ResourceType == "Proposal" || requirement.ResourceType == "Employee");
            return String.IsNullOrEmpty(actor.ConversationId) || employee.Directs && requirement.ResourceType != "Mission" && requirement.ResourceType != "Release";
        }

        private static bool IsShown(AuthContext actor, AuthorityActor employee, string name, AuthorizationRequirement requirement)
        {
            // What the table refuses a run outright is not shown: the tools for people and those that concern the whole server.
            if (requirement.ActionClass == null || requirement.Audience == ToolAudienceEnum.PeopleOnly || (requirement.Level == PermissionLevel.AdminOnly && !HostCommandRule.StoresCommand(name))) return false;
            if (IsDutyTool(employee, name)) return true;
            // Every employee may ask another one, write to it, and ask to be woken itself.
            if (requirement.ResourceType == "Consult" || requirement.ResourceType == "AgentMessage" || requirement.ResourceType == "OneTimeWake") return true;
            if (requirement.Audience == ToolAudienceEnum.RunsOnly) return IsRunToolShown(actor, employee, requirement);

            if (requirement.Audience == ToolAudienceEnum.Holder) return employee.Directs;

            // What a turn may not do itself it may propose, so it sees the tools of every kind it could be granted, and those that
            // only a person's approval covers.
            if (!String.IsNullOrEmpty(actor.ConversationId) && requirement.ActionClass != ToolActionClassEnum.Read) return requirement.PersonOnly.All(o => !o.IsWholeOperation);
            if (requirement.ActionClass == ToolActionClassEnum.Read) return employee.Directs && (requirement.Level == PermissionLevel.Authenticated || String.IsNullOrEmpty(actor.MissionId) || AuthorityKindCatalog.Holds(requirement.Level, actor.IsAdmin, actor.IsTenantAdmin));
            if (name == AuthorityNeedsReader.FreezeTool) return employee.Directs;
            if (!requirement.Authority.HasValue) return false;
            return employee.Employee?.HasOffice == true || employee.Items.Any(i => i.Kind == requirement.Authority.Value && i.State == AuthorityItemStateEnum.Active);
        }

        #endregion
    }
}
