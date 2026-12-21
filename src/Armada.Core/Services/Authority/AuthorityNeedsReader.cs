namespace Armada.Core.Services.Authority
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Chat;
    using Armada.Core.Services.Publishing;
    using Armada.Core.Settings;

    /// <summary>
    /// Works out which authorities a tool call needs, and what they concern, from the tool's declaration and arguments. What
    /// cannot be read stays unknown, and only an item that is not narrowed there covers it.
    /// </summary>
    internal sealed class AuthorityNeedsReader
    {
        #region Private-Members

        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        internal AuthorityNeedsReader(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Internal-Members

        internal const string FreezeTool = "freeze";

        internal const string SetSliceTargetTool = "set_slice_target";

        internal const string PreviewHireTool = "preview_hire";

        internal ArmadaSettings? Settings { get; set; } = null;

        #endregion

        #region Internal-Methods

        internal async Task<AuthorityNeeds> ReadAsync(AuthorityAct act, string tenantId, string? employeeId, CancellationToken token)
        {
            AuthorityNeeds needs = new AuthorityNeeds();
            AuthorizationRequirement? requirement = act.Requirement;
            if (requirement == null) return needs;
            AuthorityToolArguments? args = act.NamesUndeclared ? null : AuthorityToolArguments.Read(act.Json);
            bool read = requirement.ActionClass == ToolActionClassEnum.Read;
            if (act.Name == FreezeTool)
            {
                needs.Target = await ReadFreezeAsync(act.Json, tenantId, employeeId, token).ConfigureAwait(false);
                return needs;
            }

            if (args == null)
            {
                // The handler may read what this reader could not, so nothing covers the call.
                return needs;
            }

            if (act.Name == PreviewHireTool)
            {
                // The name is the one the new employee would get. What a preview reads is the place under the manager.
                args.Name = null;
                args.EmployeeId = args.ParentEmployeeId;
            }

            if (String.Equals(requirement.ResourceType, "Employee", StringComparison.Ordinal))
            {
                await ReadEmployeeAsync(needs, requirement.Authority, args, tenantId, employeeId, read, token).ConfigureAwait(false);
                return needs;
            }

            if (String.Equals(requirement.ResourceType, "StandingOrder", StringComparison.Ordinal))
            {
                await ReadStandingOrderAsync(needs, act.Name, args, tenantId, employeeId, token).ConfigureAwait(false);
                return needs;
            }

            if (!requirement.Authority.HasValue) return needs;
            if (act.Name == SetSliceTargetTool)
            {
                // Who does a slice, and on what: each of the captain and the tier it names, or the bare act for an employee.
                needs.Demands.AddRange(await CaptainDemandsAsync(args.CaptainTarget, args.Tier, tenantId, token).ConfigureAwait(false));
                return needs;
            }

            // Work that runs without asking is never an employee's to start.
            if (args.ApprovalOptions != null && (args.ApprovalOptions.ApproveAll || args.ApprovalOptions.TimeoutDecision == ApprovalTimeoutDecisionEnum.Approve)) return needs;

            AuthorityDemand demand = new AuthorityDemand(requirement.Authority.Value) { AddsWork = act.Name != "cancel_mission" && act.Name != "cancel_voyage" && act.Name != "update_mission" && act.Name != "compose_pipeline" };
            needs.Demands.Add(demand);
            if (requirement.Authority.Value == AuthorityKindEnum.CreateVessel)
            {
                demand.With(AuthorityScopeKindEnum.Account, String.IsNullOrWhiteSpace(args.Account) ? AccountOf(args.RepoUrl) : args.Account.Trim());
                demand.With(AuthorityScopeKindEnum.Visibility, args.Visibility);

                // A public repository is covered only by an item that names its visibility (AG-6.16).
                if (String.Equals(args.Visibility, RepositoryVisibilityEnum.Public.ToString(), StringComparison.OrdinalIgnoreCase)) demand.Named.Add(AuthorityScopeKindEnum.Visibility);
                return needs;
            }

            if (requirement.Authority.Value == AuthorityKindEnum.UseChat)
            {
                // Where people from outside read along it is a post to strangers, whatever the grant for the channel says.
                needs.Demands.Clear();
                ChatLink? link = await ChatVoice.FindLinkAsync(_Database, tenantId, ChatVoice.ChannelOf(act.Json), token).ConfigureAwait(false);
                if (link != null)
                    needs.Demands.Add(new AuthorityDemand(link.HasOutsidePeople ? AuthorityKindEnum.PostOutward : AuthorityKindEnum.UseChat).With(AuthorityScopeKindEnum.Channel, link.Id).With(AuthorityScopeKindEnum.Channel, link.ConnectionId));
                return needs;
            }

            if (requirement.Authority.Value == AuthorityKindEnum.PostOutward)
            {
                // What cannot be read names no channel, and then only an item for every channel could cover it: nothing does.
                if (!await AddChannelAsync(demand, act.Json, tenantId, token).ConfigureAwait(false)) needs.Demands.Clear();
                return needs;
            }

            LandingModeEnum? landing = await AddPlaceAsync(demand, args, tenantId, token).ConfigureAwait(false);

            // Landing by pull request publishes a proposal and merges nothing, unless the pull requests merge by themselves.
            if (requirement.Authority.Value == AuthorityKindEnum.Land && String.Equals(requirement.ResourceType, "Mission", StringComparison.Ordinal) && landing == LandingModeEnum.PullRequest)
            {
                if (!await MergesPullRequestsAsync(args.MissionId, tenantId, token).ConfigureAwait(false)) needs.Demands.Clear();
                AuthorityDemand open = new AuthorityDemand(AuthorityKindEnum.OpenPullRequest);
                foreach (AuthorityScopeKindEnum place in new[] { AuthorityScopeKindEnum.Vessel, AuthorityScopeKindEnum.Fleet })
                {
                    if (demand.Subjects.TryGetValue(place, out List<string>? ids)) ids.ForEach(id => open.With(place, id));
                }

                needs.Demands.Add(open);
            }

            if (requirement.Authority.Value == AuthorityKindEnum.Dispatch) await AddWorkspaceKindsAsync(needs, demand, args, tenantId, token).ConfigureAwait(false);
            if (requirement.Authority.Value == AuthorityKindEnum.Dispatch) await AddChoicesAsync(needs, args, tenantId, token).ConfigureAwait(false);
            return needs;
        }

        // The vessel a call concerns, or null when the arguments name none or more than one.
        internal async Task<string?> ReadVesselIdAsync(string? json, string tenantId, CancellationToken token)
        {
            AuthorityToolArguments? args = AuthorityToolArguments.Read(json);
            if (args == null) return null;
            AuthorityDemand demand = new AuthorityDemand(AuthorityKindEnum.Dispatch);
            await AddPlaceAsync(demand, args, tenantId, token).ConfigureAwait(false);
            return demand.Subjects.TryGetValue(AuthorityScopeKindEnum.Vessel, out List<string>? vessels) ? vessels[0] : null;
        }

        // What choosing a captain target and a tier needs: one demand each, or a plain ChooseCaptain when neither is named.
        internal async Task<List<AuthorityDemand>> CaptainDemandsAsync(CaptainTarget? target, CaptainTierEnum? tier, string tenantId, CancellationToken token)
        {
            AuthorityNeeds needs = new AuthorityNeeds();
            if (target != null) await AddCaptainAsync(needs, target, null, tenantId, token).ConfigureAwait(false);
            if (tier.HasValue) await AddCaptainAsync(needs, null, tier, tenantId, token).ConfigureAwait(false);
            if (needs.Demands.Count == 0) needs.Demands.Add(new AuthorityDemand(AuthorityKindEnum.ChooseCaptain));
            return needs.Demands;
        }

        // What choosing a captain concerns.
        internal static void Describe(AuthorityDemand demand, Captain captain, bool withModel = true)
        {
            demand.With(AuthorityScopeKindEnum.Captain, captain.Id).With(AuthorityScopeKindEnum.Login, captain.LoginId).With(AuthorityScopeKindEnum.Runtime, captain.Runtime.ToString());
            if (withModel) demand.With(AuthorityScopeKindEnum.Model, captain.Model);
            demand.With(AuthorityScopeKindEnum.Tier, (captain.Tier ?? captain.ProfileTier)?.ToString());
        }

        #endregion

        #region Private-Methods

        private async Task ReadEmployeeAsync(AuthorityNeeds needs, AuthorityKindEnum? kind, AuthorityToolArguments args, string tenantId, string? selfId, bool read, CancellationToken token)
        {
            if (kind == AuthorityKindEnum.Hire)
            {
                // A hire with no manager goes under the hirer. A manager further down is below the hirer too.
                string? manager = String.IsNullOrEmpty(args.ParentEmployeeId) ? selfId : args.ParentEmployeeId;
                bool below = selfId != null && manager != null
                    && (String.Equals(manager, selfId, StringComparison.Ordinal) || (await _Database.Employees.EnumerateChainAsync(tenantId, manager, token).ConfigureAwait(false)).Any(e => e.Id == selfId));
                needs.Target = below ? AuthorityTargetEnum.Below : AuthorityTargetEnum.Outside;
                List<DutyEnum> named = args.Duties ?? new List<DutyEnum>();
                EmployeeTemplate? template = String.IsNullOrEmpty(args.TemplateId) ? null : await Hiring.EmployeeTemplateService.FindAsync(_Database, tenantId, args.TemplateId, token).ConfigureAwait(false);
                if (named.Count == 0 && template != null) named = template.Duties;
                List<DutyEnum?> duties = named.Count == 0 ? new List<DutyEnum?> { null } : named.Distinct().Select(d => (DutyEnum?)d).ToList();
                foreach (DutyEnum? duty in duties)
                {
                    AuthorityDemand hire = new AuthorityDemand(AuthorityKindEnum.Hire).With(AuthorityScopeKindEnum.Duty, duty?.ToString());
                    hire.With(AuthorityScopeKindEnum.Captain, args.DefaultCaptainId);
                    needs.Demands.Add(hire);
                }

                // A template's own routing is its author's suggestion, unless it names a captain or a login.
                await AddRoutingAsync(needs, args.DefaultCaptainId, args.CaptainPriorities ?? template?.SuggestedRouting.Where(m => m.CaptainId != null || m.LoginId != null), tenantId, token).ConfigureAwait(false);
                return;
            }

            if (String.IsNullOrEmpty(args.EmployeeId) && String.IsNullOrEmpty(args.Name)) return;
            Employee? target = !String.IsNullOrEmpty(args.EmployeeId)
                ? await _Database.Employees.ReadAsync(tenantId, args.EmployeeId, token).ConfigureAwait(false)
                : read ? await _Database.Employees.ReadByNameAsync(tenantId, args.Name!, token).ConfigureAwait(false) : null;
            List<Employee> chain = target == null ? new List<Employee>() : await _Database.Employees.EnumerateChainAsync(tenantId, target.Id, token).ConfigureAwait(false);
            needs.Target = await PlaceAsync(target, chain, tenantId, selfId, token).ConfigureAwait(false);
            AuthorityDemand? demand = null;
            if (kind.HasValue) demand = new AuthorityDemand(kind.Value);
            else if (read && needs.Target == AuthorityTargetEnum.Outside) demand = new AuthorityDemand(AuthorityKindEnum.ReadAcross);
            if (demand == null) return;

            // Retuning changes a definition. A move, another owner or another audience is no part of it.
            if (kind == AuthorityKindEnum.Retune && args.ChangesPlace) return;

            // Who takes over the reports of a retired employee must be below the caller too.
            if (kind == AuthorityKindEnum.Retire && !String.IsNullOrEmpty(args.SuccessorId) && !String.Equals(args.SuccessorId, selfId, StringComparison.Ordinal))
            {
                List<Employee> successorChain = await _Database.Employees.EnumerateChainAsync(tenantId, args.SuccessorId, token).ConfigureAwait(false);
                if (!successorChain.Any(e => String.Equals(e.Id, selfId, StringComparison.Ordinal))) needs.Target = AuthorityTargetEnum.Outside;
            }

            // Consulting outside is scoped by the remote employee alone, wherever it sits in the tree (AG-4.13).
            if (kind == AuthorityKindEnum.ConsultOutside)
            {
                if (target != null) demand.With(AuthorityScopeKindEnum.RemoteEmployee, target.Id);
                needs.Target = AuthorityTargetEnum.Below;
                needs.Demands.Add(demand);
                return;
            }

            if (target != null) demand.With(AuthorityScopeKindEnum.Subtree, target.Id);
            foreach (Employee above in chain) demand.With(AuthorityScopeKindEnum.Subtree, above.Id);

            // A retune needs each class it touches: an item that reaches only Instructions does not cover Routing.
            if (kind == AuthorityKindEnum.Retune && args.RetuneClasses.Count > 0)
            {
                foreach (RetuneClassEnum retuneClass in args.RetuneClasses)
                {
                    AuthorityDemand classDemand = new AuthorityDemand(AuthorityKindEnum.Retune).With(AuthorityScopeKindEnum.RetuneClass, retuneClass.ToString());
                    if (target != null) classDemand.With(AuthorityScopeKindEnum.Subtree, target.Id);
                    foreach (Employee above in chain) classDemand.With(AuthorityScopeKindEnum.Subtree, above.Id);
                    needs.Demands.Add(classDemand);
                }

                RetuneRouting? routing = args.Routing;
                IEnumerable<EmployeeCaptainPriority> matchers = (routing?.CaptainPriorities ?? args.CaptainPriorities ?? new List<EmployeeCaptainPriority>()).Concat(routing?.Ladder ?? args.Ladder ?? new List<EmployeeCaptainPriority>());
                await AddRoutingAsync(needs, routing?.DefaultCaptainId ?? args.DefaultCaptainId, matchers, tenantId, token).ConfigureAwait(false);
                return;
            }

            needs.Demands.Add(demand);
        }

        // An employee sets its own standing orders under SetStandingOrders, and those of its team as a retune of the one below.
        private async Task ReadStandingOrderAsync(AuthorityNeeds needs, string tool, AuthorityToolArguments args, string tenantId, string? selfId, CancellationToken token)
        {
            string? targetId = args.EmployeeId;
            if (!String.IsNullOrEmpty(args.StandingOrderId))
            {
                StandingOrder? order = await _Database.StandingOrders.ReadAsync(args.StandingOrderId, token).ConfigureAwait(false);
                targetId = order != null && String.Equals(order.TenantId, tenantId, StringComparison.Ordinal) ? order.EmployeeId : null;
            }

            Employee? target = String.IsNullOrEmpty(targetId) ? null : await _Database.Employees.ReadAsync(tenantId, targetId, token).ConfigureAwait(false);
            if (target == null && !String.IsNullOrEmpty(targetId) && String.IsNullOrEmpty(args.StandingOrderId))
                target = await EmployeeNameLookup.ReadAsync(_Database, tenantId, targetId, token).ConfigureAwait(false);
            if (target != null && String.Equals(target.Id, selfId, StringComparison.Ordinal))
            {
                needs.Demands.Add(new AuthorityDemand(AuthorityKindEnum.SetStandingOrders).With(AuthorityScopeKindEnum.Subtree, target.Id));
                return;
            }

            List<Employee> chain = target == null ? new List<Employee>() : await _Database.Employees.EnumerateChainAsync(tenantId, target.Id, token).ConfigureAwait(false);
            needs.Target = await PlaceAsync(target, chain, tenantId, selfId, token).ConfigureAwait(false);
            // Pausing, resuming or waking an order tunes its wakes; anything else changes the order.
            bool tuning = tool == "pause_standing_order" || tool == "resume_standing_order" || tool == "wake_standing_order";
            AuthorityDemand retune = new AuthorityDemand(AuthorityKindEnum.Retune).With(AuthorityScopeKindEnum.RetuneClass, tuning ? "WakeTuning" : "StandingOrder");
            if (target != null) retune.With(AuthorityScopeKindEnum.Subtree, target.Id);
            foreach (Employee above in chain) retune.With(AuthorityScopeKindEnum.Subtree, above.Id);
            needs.Demands.Add(retune);
        }

        // Whom a freeze would stop. A tenant, the server and a lineage of nobody below are no place in the tree, so a person decides.
        private async Task<AuthorityTargetEnum> ReadFreezeAsync(string? json, string tenantId, string? selfId, CancellationToken token)
        {
            FreezeRequest? request = null;
            try
            {
                request = String.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<FreezeRequest>(json, _Json);
            }
            catch (JsonException)
            {
                return AuthorityTargetEnum.None;
            }

            string? targetId = request?.ScopeId?.Trim();
            if (String.IsNullOrEmpty(targetId)) return AuthorityTargetEnum.None;
            bool lineage = request!.Scope == FreezeScopeEnum.Lineage;
            if (!lineage && request.Scope != FreezeScopeEnum.Employee && request.Scope != FreezeScopeEnum.Subtree) return AuthorityTargetEnum.None;
            if (lineage) targetId = (await _Database.Lineages.ReadAsync(targetId, token).ConfigureAwait(false))?.RootEmployeeId;
            Employee? target = targetId == null ? null : await _Database.Employees.ReadAsync(tenantId, targetId, token).ConfigureAwait(false);
            List<Employee> chain = target == null ? new List<Employee>() : await _Database.Employees.EnumerateChainAsync(tenantId, target.Id, token).ConfigureAwait(false);
            AuthorityTargetEnum place = await PlaceAsync(target, chain, tenantId, selfId, token).ConfigureAwait(false);
            return lineage && place != AuthorityTargetEnum.Below ? AuthorityTargetEnum.None : place;
        }

        private async Task<AuthorityTargetEnum> PlaceAsync(Employee? target, List<Employee> chain, string tenantId, string? selfId, CancellationToken token)
        {
            if (target == null || String.IsNullOrEmpty(selfId)) return AuthorityTargetEnum.Outside;
            if (String.Equals(target.Id, selfId, StringComparison.Ordinal)) return AuthorityTargetEnum.OwnDefinition;
            if (chain.Any(e => String.Equals(e.Id, selfId, StringComparison.Ordinal))) return AuthorityTargetEnum.Below;
            List<Employee> above = await _Database.Employees.EnumerateChainAsync(tenantId, selfId, token).ConfigureAwait(false);
            return above.Any(e => String.Equals(e.Id, target.Id, StringComparison.Ordinal)) ? AuthorityTargetEnum.OwnDefinition : AuthorityTargetEnum.Outside;
        }

        // The channel a post goes to, read from the vessel's repository exactly as the post service reads it.
        private async Task<bool> AddChannelAsync(AuthorityDemand demand, string? json, string tenantId, CancellationToken token)
        {
            OutwardPostRequest? request;
            try
            {
                request = String.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<OutwardPostRequest>(json, _Json);
            }
            catch (JsonException)
            {
                return false;
            }

            if (request?.Kind == null || String.IsNullOrEmpty(request.VesselId)) return false;
            Vessel? vessel = await _Database.Vessels.ReadAsync(tenantId, request.VesselId, token).ConfigureAwait(false);
            string? channel = vessel == null ? null : OutwardChannels.Of(vessel, request.Kind.Value);
            if (channel == null) return false;
            demand.With(AuthorityScopeKindEnum.Channel, channel).With(AuthorityScopeKindEnum.Channel, OutwardChannels.RepositoryOf(channel));
            return true;
        }

        private async Task<bool> MergesPullRequestsAsync(string? missionId, string tenantId, CancellationToken token)
        {
            Mission? mission = String.IsNullOrEmpty(missionId) ? null : await _Database.Missions.ReadAsync(tenantId, missionId, token).ConfigureAwait(false);
            Voyage? voyage = String.IsNullOrEmpty(mission?.VoyageId) ? null : await _Database.Voyages.ReadAsync(tenantId, mission.VoyageId, token).ConfigureAwait(false);
            return voyage?.AutoMergePullRequests ?? Settings?.AutoMergePullRequests ?? false;
        }

        // Returns the landing mode in effect, or null when the call has no one place.
        private async Task<LandingModeEnum?> AddPlaceAsync(AuthorityDemand demand, AuthorityToolArguments args, string tenantId, CancellationToken token)
        {
            // A call whose arguments lead to several vessels has no one place, so it stays unknown.
            HashSet<string> places = new HashSet<string>(StringComparer.Ordinal);
            LandingModeEnum? landing = args.LandingMode;
            if (!String.IsNullOrEmpty(args.VesselId)) places.Add(args.VesselId);
            string? voyageId = args.VoyageId;
            string? missionId = args.MissionId;
            if (!String.IsNullOrEmpty(args.EntryId))
            {
                MergeEntry? entry = await _Database.MergeEntries.ReadAsync(tenantId, args.EntryId, token).ConfigureAwait(false);
                if (entry == null) return null;
                if (String.IsNullOrEmpty(entry.VesselId)) return null;
                places.Add(entry.VesselId);
                missionId ??= entry.MissionId;
            }

            if (!String.IsNullOrEmpty(missionId))
            {
                Mission? mission = await _Database.Missions.ReadAsync(tenantId, missionId, token).ConfigureAwait(false);
                if (mission == null || String.IsNullOrEmpty(mission.VesselId)) return null;
                places.Add(mission.VesselId);
                voyageId ??= mission.VoyageId;
            }

            if (!String.IsNullOrEmpty(voyageId))
            {
                Voyage? voyage = await _Database.Voyages.ReadAsync(tenantId, voyageId, token).ConfigureAwait(false);
                if (voyage == null) return null;
                landing ??= voyage.LandingMode;
                if (places.Count == 0)
                {
                    List<Mission> missions = await _Database.Missions.EnumerateByVoyageAsync(tenantId, voyageId, token).ConfigureAwait(false);
                    foreach (Mission mission in missions)
                    {
                        if (String.IsNullOrEmpty(mission.VesselId)) return null;
                        places.Add(mission.VesselId);
                    }
                }
            }

            if (places.Count != 1) return null;
            Vessel? vessel = await _Database.Vessels.ReadAsync(tenantId, places.First(), token).ConfigureAwait(false);
            if (vessel == null) return null;
            demand.With(AuthorityScopeKindEnum.Vessel, vessel.Id).With(AuthorityScopeKindEnum.Fleet, vessel.FleetId);
            LandingModeEnum effective = landing ?? EffectiveLanding.Configured(null, vessel, Settings);
            demand.With(AuthorityScopeKindEnum.LandingMode, effective.ToString());
            return effective;
        }

        // AG-6.7: an item can name the workspace kinds it allows. Every kind the call starts work in is asked for on its own,
        // because the values of one subject are names of the same thing.
        private async Task AddWorkspaceKindsAsync(AuthorityNeeds needs, AuthorityDemand demand, AuthorityToolArguments args, string tenantId, CancellationToken token)
        {
            List<WorkspaceKindEnum> kinds = new List<WorkspaceKindEnum>();
            if (args.Missions != null && args.Missions.Count > 0) kinds.AddRange(args.Missions.Where(m => m != null).Select(m => m.WorkspaceKind ?? WorkspaceKindEnum.Dock));
            else if (args.WorkspaceKind.HasValue) kinds.Add(args.WorkspaceKind.Value);
            else if (!String.IsNullOrEmpty(args.MissionId))
            {
                Mission? mission = await _Database.Missions.ReadAsync(tenantId, args.MissionId, token).ConfigureAwait(false);
                if (mission == null) return;
                kinds.Add(mission.WorkspaceKind);
            }
            else if (!String.IsNullOrEmpty(args.VoyageId) && String.IsNullOrEmpty(args.VesselId))
            {
                kinds.AddRange((await _Database.Missions.EnumerateByVoyageAsync(tenantId, args.VoyageId, token).ConfigureAwait(false)).Select(m => m.WorkspaceKind));
            }
            if (kinds.Count == 0) kinds.Add(WorkspaceKindEnum.Dock);
            kinds = kinds.Distinct().ToList();
            demand.With(AuthorityScopeKindEnum.WorkspaceKind, kinds[0].ToString());
            foreach (WorkspaceKindEnum kind in kinds.Skip(1))
            {
                AuthorityDemand another = new AuthorityDemand(demand.Kind) { AddsWork = false };
                foreach (KeyValuePair<AuthorityScopeKindEnum, List<string>> subject in demand.Subjects)
                {
                    if (subject.Key == AuthorityScopeKindEnum.WorkspaceKind) continue;
                    foreach (string value in subject.Value) another.With(subject.Key, value);
                }
                needs.Demands.Add(another.With(AuthorityScopeKindEnum.WorkspaceKind, kind.ToString()));
            }
        }

        private async Task AddChoicesAsync(AuthorityNeeds needs, AuthorityToolArguments args, string tenantId, CancellationToken token)
        {
            foreach (string name in new[] { args.PipelineId, args.Pipeline }.Where(n => !String.IsNullOrWhiteSpace(n)).Select(n => n!))
            {
                Pipeline? pipeline = await _Database.Pipelines.ReadAsync(name, token).ConfigureAwait(false) ?? await _Database.Pipelines.ReadByNameAsync(tenantId, name, token).ConfigureAwait(false);
                needs.Demands.Add(new AuthorityDemand(AuthorityKindEnum.ChoosePipeline).With(AuthorityScopeKindEnum.Pipeline, pipeline?.Id).With(AuthorityScopeKindEnum.Pipeline, pipeline?.Name));
            }

            List<AuthorityToolMission> missions = new List<AuthorityToolMission>(args.Missions ?? new List<AuthorityToolMission>());
            missions.Add(new AuthorityToolMission { RequestedCaptainId = args.RequestedCaptainId, CaptainTarget = args.CaptainTarget, Tier = args.Tier });
            foreach (AuthorityToolMission mission in missions)
            {
                if (mission == null) continue;
                if (!String.IsNullOrWhiteSpace(mission.RequestedCaptainId)) await AddCaptainAsync(needs, new CaptainTarget { CaptainId = mission.RequestedCaptainId }, null, tenantId, token).ConfigureAwait(false);
                if (mission.CaptainTarget != null) await AddCaptainAsync(needs, mission.CaptainTarget, null, tenantId, token).ConfigureAwait(false);
                if (mission.Tier.HasValue) await AddCaptainAsync(needs, null, mission.Tier, tenantId, token).ConfigureAwait(false);
            }

            foreach (CaptainAssignmentOverride assignment in args.CaptainAssignments ?? new List<CaptainAssignmentOverride>())
            {
                if (assignment == null) continue;
                CaptainTarget? target = assignment.ToTarget();
                if (target != null) await AddCaptainAsync(needs, target, null, tenantId, token).ConfigureAwait(false);
                if (assignment.FallbackTier.HasValue) await AddCaptainAsync(needs, null, assignment.FallbackTier, tenantId, token).ConfigureAwait(false);
            }
        }

        // Routing written into a definition chooses captains as a dispatch does, so it stays inside the captains the caller may choose.
        private async Task AddRoutingAsync(AuthorityNeeds needs, string? defaultCaptainId, IEnumerable<EmployeeCaptainPriority>? matchers, string tenantId, CancellationToken token)
        {
            if (!String.IsNullOrEmpty(defaultCaptainId)) await AddCaptainAsync(needs, new CaptainTarget { CaptainId = defaultCaptainId }, null, tenantId, token).ConfigureAwait(false);
            foreach (EmployeeCaptainPriority matcher in (matchers ?? Array.Empty<EmployeeCaptainPriority>()).Where(m => m != null))
            {
                CaptainTarget target = new CaptainTarget { CaptainId = matcher.CaptainId, LoginId = matcher.LoginId, Runtime = matcher.Runtime, Model = matcher.Model };
                await AddCaptainAsync(needs, target, matcher.MinimumTier, tenantId, token).ConfigureAwait(false);
            }
        }

        private async Task AddCaptainAsync(AuthorityNeeds needs, CaptainTarget? target, CaptainTierEnum? tier, string tenantId, CancellationToken token)
        {
            AuthorityDemand demand = new AuthorityDemand(AuthorityKindEnum.ChooseCaptain);
            needs.Demands.Add(demand);
            demand.With(AuthorityScopeKindEnum.Tier, tier?.ToString());
            if (target == null) return;
            demand.With(AuthorityScopeKindEnum.Model, target.Model);
            if (!String.IsNullOrEmpty(target.CaptainId))
            {
                Captain? captain = await _Database.Captains.ReadAsync(tenantId, target.CaptainId, token).ConfigureAwait(false);
                if (captain == null) return;
                Describe(demand, captain, String.IsNullOrEmpty(target.Model));
                return;
            }

            demand.With(AuthorityScopeKindEnum.Login, target.LoginId);
            if (!String.IsNullOrEmpty(target.LoginId))
            {
                RuntimeLogin? login = await _Database.RuntimeLogins.ReadAsync(tenantId, target.LoginId, token).ConfigureAwait(false);
                demand.With(AuthorityScopeKindEnum.Runtime, login?.Runtime.ToString());
                return;
            }

            demand.With(AuthorityScopeKindEnum.Runtime, target.Runtime?.ToString());
        }

        private static string? AccountOf(string? repoUrl)
        {
            if (String.IsNullOrWhiteSpace(repoUrl)) return null;
            string text = repoUrl.Trim();
            int scheme = text.IndexOf("://", StringComparison.Ordinal);
            int colon = text.IndexOf(':');
            string path;
            if (scheme >= 0) path = Uri.TryCreate(text, UriKind.Absolute, out Uri? uri) && !uri.IsFile ? uri.AbsolutePath : String.Empty;
            else path = colon > 1 && text.IndexOf('@') >= 0 ? text.Substring(colon + 1) : String.Empty;
            string[] parts = path.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length >= 2 ? parts[0] : null;
        }

        #endregion
    }
}
