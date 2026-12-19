namespace Armada.Core.Services.Authority
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What an employee does with authority itself: read its own, pass a delegable item down, ask for more, and judge
    /// whether it may take on a request of its team. It never gives an employee more than a person granted.
    /// </summary>
    public sealed class AuthorityDelegation
    {
        #region Public-Members

        /// <summary>
        /// The tool that asks a person for an authority. Its proposals are answered by granting or by a denial.
        /// </summary>
        public const string RequestTool = "request_authority";

        #endregion

        #region Private-Members

        private const string _NoEmployee = "This run works for no employee.";
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private readonly DatabaseDriver _Database;
        private readonly AuthorityService _Authority;
        private readonly AuthorityGrantService _Grants;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="authority">Authority service.</param>
        /// <param name="grants">Grant service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public AuthorityDelegation(DatabaseDriver database, AuthorityService authority, AuthorityGrantService grants)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Authority = authority ?? throw new ArgumentNullException(nameof(authority));
            _Grants = grants ?? throw new ArgumentNullException(nameof(grants));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// What the calling run is: its employee, what that may do, and the work it belongs to.
        /// </summary>
        /// <param name="caller">A run.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The description, or NotFound when the run has no employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="caller"/> is null.</exception>
        public async Task<AuthorityResult<EmployeeSelf>> WhoAmIAsync(AuthContext caller, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            AuthorityActor actor = await _Authority.ReadActorAsync(caller, null, token).ConfigureAwait(false);
            if (actor.Employee == null) return AuthorityResult<EmployeeSelf>.Fail(EmployeeWriteStatusEnum.NotFound, _NoEmployee);
            EmployeeSelf self = new EmployeeSelf
            {
                Employee = actor.Employee,
                MissionId = caller.MissionId,
                ConversationId = caller.ConversationId,
                TurnId = caller.TurnId,
                LineageId = caller.LineageId ?? actor.Mission?.LineageId
            };
            await _Grants.DescribeAsync(self.Authority, caller, actor.Employee, actor.Items, token).ConfigureAwait(false);
            await new EmployeeDirectoryService(_Database).DescribeSelfAsync(self, token).ConfigureAwait(false);
            return AuthorityResult<EmployeeSelf>.Success(self);
        }

        /// <summary>
        /// Pass an authority down to an employee below the caller. It takes an active item of the caller that a person marked as
        /// delegable, and the new item reaches no further than that one and ends with it.
        /// </summary>
        /// <param name="caller">The run of the manager.</param>
        /// <param name="employeeId">The employee to give it to.</param>
        /// <param name="request">What to give.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The item, or why not.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<AuthorityResult<AuthorityItem>> PassDownAsync(AuthContext caller, string employeeId, AuthorityGrantRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            CollectionBounds.Validate(request);
            AuthorityActor manager = await _Authority.ReadActorAsync(caller, null, token).ConfigureAwait(false);
            if (manager.Employee == null) return AuthorityResult<AuthorityItem>.Fail(EmployeeWriteStatusEnum.NotFound, _NoEmployee);
            List<Employee> chain = String.IsNullOrEmpty(employeeId) ? new List<Employee>() : await _Database.Employees.EnumerateChainAsync(manager.TenantId, employeeId, token).ConfigureAwait(false);
            Employee? employee = chain.FirstOrDefault(e => e.Id == employeeId);
            if (employee == null) return AuthorityResult<AuthorityItem>.Fail(EmployeeWriteStatusEnum.NotFound, "Employee not found: " + employeeId + ". List the employees to see their names and ids.");
            int levels = LevelsBelow(chain, employee, manager.Employee.Id);
            if (levels < 1) return AuthorityResult<AuthorityItem>.Fail(EmployeeWriteStatusEnum.Forbidden, "You pass authority down to employees below you only. " + employee.Name + " is not one.");
            if (employee.Status == EmployeeStatusEnum.Retired) return AuthorityResult<AuthorityItem>.Fail(EmployeeWriteStatusEnum.Invalid, employee.Name + " is retired.");

            AuthorityResult<AuthorityItem> built = await _Grants.BuildAsync(employee, request, token).ConfigureAwait(false);
            if (built.Value == null) return built;
            AuthorityItem item = built.Value;
            string allowed = AuthorityKindCatalog.For(item.Kind).Text;
            List<AuthorityItem> sources = manager.Items.Where(i => i.Kind == item.Kind && i.State == AuthorityItemStateEnum.Active).ToList();
            if (sources.Count == 0) return Lacks("You hold no authority to " + allowed + ", so you cannot pass it down.");
            sources = sources.Where(i => i.Delegable).ToList();
            if (sources.Count == 0) return Lacks("You may " + allowed + " yourself, but the person who granted it did not let you pass it down.");

            string refusal = "";
            AuthorityItem? source = null;
            foreach (AuthorityItem candidate in sources)
            {
                string? wider = await FindWiderAsync(candidate, item, levels, token).ConfigureAwait(false);
                if (wider == null)
                {
                    source = candidate;
                    break;
                }

                refusal = wider;
            }

            if (source == null) return Lacks("That is more than you may pass down. " + refusal);
            if (!await _Authority.PersonBehindCanAsync(caller, manager.TenantId, PermissionLevel.Authenticated, new List<AuthorityKindEnum> { item.Kind }, token).ConfigureAwait(false))
                return Lacks("A person this work is for could not " + allowed + " themselves, so you cannot pass it down for them.");

            item.SourceItemId = source.Id;
            item.GrantedByUserId = source.GrantedByUserId;
            item.GrantedByEmployeeId = manager.Employee.Id;
            item.ExpiresUtc ??= source.ExpiresUtc;
            await _Database.AuthorityItems.CreateAsync(item, token).ConfigureAwait(false);
            await _Grants.RecordPassedDownAsync(caller, employee, item, manager.Employee, token).ConfigureAwait(false);
            AgentActScope.Allowed(source.Id);
            return AuthorityResult<AuthorityItem>.Success(item);
        }

        /// <summary>
        /// The request an employee files for an authority it lacks. Nothing is stored and nothing is granted.
        /// </summary>
        /// <param name="caller">The run of the employee.</param>
        /// <param name="request">The kind, its scopes and why.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The proposal to file, or why not.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<AuthorityResult<Proposal>> DraftRequestAsync(AuthContext caller, AuthorityGrantRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            CollectionBounds.Validate(request);
            AuthorityActor actor = await _Authority.ReadActorAsync(caller, null, token).ConfigureAwait(false);
            if (actor.Employee == null) return AuthorityResult<Proposal>.Fail(EmployeeWriteStatusEnum.NotFound, _NoEmployee);
            if (actor.Employee.Status == EmployeeStatusEnum.Retired) return AuthorityResult<Proposal>.Fail(EmployeeWriteStatusEnum.Invalid, actor.Employee.Name + " is retired.");
            if (String.IsNullOrWhiteSpace(request.Reason)) return AuthorityResult<Proposal>.Fail(EmployeeWriteStatusEnum.Invalid, "Say why in reason. A person decides on it.");
            AuthorityResult<AuthorityItem> built = await _Grants.BuildAsync(actor.Employee, request, token).ConfigureAwait(false);
            if (built.Value == null) return AuthorityResult<Proposal>.Fail(built.Status, built.Message);

            // The ids are resolved now, so the person decides on the same things the employee named.
            AuthorityGrantRequest resolved = new AuthorityGrantRequest { Kind = built.Value.Kind, Scopes = built.Value.Scopes };
            return AuthorityResult<Proposal>.Success(new Proposal
            {
                TenantId = actor.TenantId,
                UserId = caller.UserId ?? actor.Mission?.UserId,
                ToolName = RequestTool,
                ArgumentsText = JsonSerializer.Serialize(resolved, _Json),
                SummaryText = "Let " + actor.Employee.Name + " " + AuthorityKindCatalog.For(built.Value.Kind).Text + " from now on" + await _Grants.DescribeAsync(built.Value, new Dictionary<string, string>(StringComparer.Ordinal), token).ConfigureAwait(false),
                Source = ProposalSourceEnum.Captain,
                Status = ProposalStatusEnum.Pending,
                EmployeeId = actor.Employee.Id,
                TurnId = caller.TurnId,
                LineageId = caller.LineageId ?? actor.Mission?.LineageId,
                MissionId = caller.MissionId,
                Reason = AuthorityReasonEnum.NotGranted,
                MissingKind = built.Value.Kind,
                ReasonText = built.Value.Reason
            });
        }

        /// <summary>
        /// What a request for an authority asks for.
        /// </summary>
        /// <param name="proposal">Proposal.</param>
        /// <returns>The kind and scopes, or null when the proposal asks for something else.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="proposal"/> is null.</exception>
        public static AuthorityGrantRequest? ReadRequest(Proposal proposal)
        {
            ArgumentNullException.ThrowIfNull(proposal);
            if (!String.Equals(proposal.ToolName, RequestTool, StringComparison.Ordinal)) return null;
            try
            {
                return JsonSerializer.Deserialize<AuthorityGrantRequest>(proposal.ArgumentsText, _Json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// Whether the calling manager may take a request on: it holds ActForTeam for the employee that asked, an item it may
        /// pass down covers the act, and the people the request is for could do it themselves.
        /// </summary>
        /// <param name="caller">The run of the manager.</param>
        /// <param name="proposal">The request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The manager, or why not.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<AuthorityResult<Employee>> CheckTakeOnAsync(AuthContext caller, Proposal proposal, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(proposal);
            AuthorityActor manager = await _Authority.ReadActorAsync(caller, null, token).ConfigureAwait(false);
            if (manager.Employee == null) return AuthorityResult<Employee>.Fail(EmployeeWriteStatusEnum.NotFound, _NoEmployee);
            List<Employee> chain = proposal.EmployeeId == null || proposal.TenantId != manager.TenantId ? new List<Employee>()
                : await _Database.Employees.EnumerateChainAsync(manager.TenantId, proposal.EmployeeId, token).ConfigureAwait(false);
            Employee? asker = chain.FirstOrDefault(e => e.Id == proposal.EmployeeId);
            if (asker == null || LevelsBelow(chain, asker, manager.Employee.Id) < 1)
                return AuthorityResult<Employee>.Fail(EmployeeWriteStatusEnum.NotFound, "No employee below you made this request.");
            if (manager.Employee.Status != EmployeeStatusEnum.Active) return AuthorityResult<Employee>.Fail(EmployeeWriteStatusEnum.Forbidden, manager.Employee.Name + " is not active.");
            AuthorityAct act = AuthorityAct.ForTool(proposal.ToolName, proposal.ArgumentsText);
            if (act.Requirement?.Audience != ToolAudienceEnum.Anyone) return AuthorityResult<Employee>.Fail(EmployeeWriteStatusEnum.Forbidden, "Only a person answers this request.", AuthorityDecisionTable.PersonOnlyCode);
            if (!await _Authority.CanTakeOnAsync(new AuthorityActor { TenantId = manager.TenantId, Employee = asker }, manager.Employee, act, token).ConfigureAwait(false))
                return AuthorityResult<Employee>.Fail(EmployeeWriteStatusEnum.Forbidden, "It takes ActForTeam for " + asker.Name + " and authority you may pass down that covers the act. An approver answers it otherwise.", AuthorityDecisionTable.AuthorityRequiredCode);

            AuthContext acting = AuthContext.Authenticated(manager.TenantId, proposal.UserId ?? caller.UserId ?? "", false, false, "Team");
            acting.EmployeeId = manager.Employee.Id;
            acting.TurnId = caller.TurnId;
            acting.LineageId = proposal.LineageId;
            acting.ConversationId = proposal.ConversationId.Length > 0 ? proposal.ConversationId : null;
            AuthorityDecision decision = await _Authority.EvaluateAsync(acting, act, null, token).ConfigureAwait(false);
            return decision.IsAllowed ? AuthorityResult<Employee>.Success(manager.Employee) : AuthorityResult<Employee>.Fail(EmployeeWriteStatusEnum.Forbidden, decision.Message, decision.Code);
        }

        /// <summary>
        /// List the open requests of the employees below the caller, and which of them it may take on.
        /// </summary>
        /// <param name="caller">The run of the manager.</param>
        /// <param name="query">The page to read.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page, oldest first, or NotFound when the run has no employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<AuthorityResult<EnumerationResult<TeamRequest>>> EnumerateTeamRequestsAsync(AuthContext caller, ProposalQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            AuthorityActor manager = await _Authority.ReadActorAsync(caller, null, token).ConfigureAwait(false);
            if (manager.Employee == null) return AuthorityResult<EnumerationResult<TeamRequest>>.Fail(EmployeeWriteStatusEnum.NotFound, _NoEmployee);
            query.TenantId = manager.TenantId;
            query.BelowEmployeeId = manager.Employee.Id;
            query.Status = ProposalStatusEnum.Pending;
            query.OpenAtUtc = DateTime.UtcNow;
            query.Order = EnumerationOrderEnum.CreatedAscending;
            EnumerationResult<Proposal> page = await _Database.Proposals.EnumerateAsync(query, token).ConfigureAwait(false);
            List<TeamRequest> requests = new List<TeamRequest>();
            foreach (Proposal proposal in page.Objects)
            {
                Employee? asker = await _Database.Employees.ReadAsync(manager.TenantId, proposal.EmployeeId!, token).ConfigureAwait(false);
                AuthorityResult<Employee> check = await CheckTakeOnAsync(caller, proposal, token).ConfigureAwait(false);
                requests.Add(new TeamRequest
                {
                    ProposalId = proposal.Id, EmployeeId = proposal.EmployeeId!, EmployeeName = asker?.Name ?? proposal.EmployeeId!, ToolName = proposal.ToolName, Summary = proposal.SummaryText,
                    ReasonText = proposal.ReasonText, MissingKind = proposal.MissingKind, CreatedUtc = proposal.CreatedUtc, CanTakeOn = check.Value != null, WhyNot = check.Value != null ? null : check.Message
                });
            }

            return AuthorityResult<EnumerationResult<TeamRequest>>.Success(EnumerationResult<TeamRequest>.Create(query, requests, page.TotalRecords));
        }

        #endregion

        #region Private-Methods

        private static AuthorityResult<AuthorityItem> Lacks(string message)
        {
            return AuthorityResult<AuthorityItem>.Fail(EmployeeWriteStatusEnum.Forbidden, message + " Ask a person with " + RequestTool + ".", AuthorityDecisionTable.AuthorityRequiredCode);
        }

        // How many levels the employee stands below the manager, or 0 when it does not.
        internal static int LevelsBelow(List<Employee> chain, Employee employee, string managerId)
        {
            Employee? at = employee;
            for (int levels = 0; at != null && levels <= chain.Count; levels++)
            {
                if (at.Id == managerId) return levels;
                at = chain.FirstOrDefault(e => e.Id == at.ParentEmployeeId);
            }

            return 0;
        }

        // Why the new item would reach further than the one it comes from, or null when it does not.
        internal async Task<string?> FindWiderAsync(AuthorityItem source, AuthorityItem item, int levels, CancellationToken token)
        {
            if (source.ParallelLimit.HasValue && !(item.ParallelLimit <= source.ParallelLimit)) return "Set parallelLimit to " + source.ParallelLimit + " or less.";
            if (source.HeadcountLimit.HasValue && !(item.HeadcountLimit <= source.HeadcountLimit)) return "Set headcountLimit to " + source.HeadcountLimit + " or less.";
            if (source.DepthLimit.HasValue)
            {
                int left = source.DepthLimit.Value - levels;
                if (left < 1) return "Your depth limit leaves no level below that employee.";
                if (!(item.DepthLimit <= left)) return "Set depthLimit to " + left + " or less.";
            }

            if (source.RetuneLimit.HasValue && !(item.RetuneLimit <= source.RetuneLimit)) return "Set retuneLimit to " + source.RetuneLimit + " or less.";
            if (source.RetuneLimit.HasValue && !(item.RetunePeriodHours >= (source.RetunePeriodHours ?? 24))) return "Set retunePeriodHours to " + (source.RetunePeriodHours ?? 24) + " or more.";
            if (source.TrialRequired && !item.TrialRequired) return "Set trialRequired: yours requires a trial.";
            if (source.RatePerHour.HasValue && !(item.RatePerHour <= source.RatePerHour)) return "Set ratePerHour to " + source.RatePerHour + " or less.";
            if (item.AfterUntrusted && !source.AfterUntrusted) return "Leave afterUntrusted off: yours does not allow a post after untrusted content.";
            if (source.ExpiresUtc.HasValue && item.ExpiresUtc > source.ExpiresUtc) return "Yours ends at " + source.ExpiresUtc.Value.ToUniversalTime().ToString("O") + ".";
            foreach (IGrouping<AuthorityScopeKindEnum, AuthorityScope> group in source.Scopes.GroupBy(s => AuthorityKindCatalog.GroupOf(s.Kind)))
            {
                if (group.Any(s => s.Value == AuthorityScope.Any)) continue;
                List<AuthorityScope> asked = item.Scopes.Where(s => AuthorityKindCatalog.GroupOf(s.Kind) == group.Key).ToList();
                string limit = "Yours reaches only " + String.Join(", ", group.Select(s => s.Kind + " " + s.Value)) + ".";
                if (asked.Count == 0) return limit;
                foreach (AuthorityScope scope in asked)
                {
                    if (scope.Value == AuthorityScope.Any || !group.Any(s => Same(s, scope)) && !await IsInsideAsync(group.ToList(), scope, source.TenantId!, token).ConfigureAwait(false)) return limit;
                }
            }

            return null;
        }

        private static bool Same(AuthorityScope held, AuthorityScope asked)
        {
            return held.Kind == asked.Kind && String.Equals(held.Value, asked.Value, StringComparison.OrdinalIgnoreCase);
        }

        // A vessel lies in its fleet, a captain in its login and runtime, and a team in the team above it.
        internal async Task<bool> IsInsideAsync(List<AuthorityScope> held, AuthorityScope asked, string tenantId, CancellationToken token)
        {
            AuthorityDemand reach = new AuthorityDemand();
            switch (asked.Kind)
            {
                case AuthorityScopeKindEnum.Vessel:
                    reach.With(AuthorityScopeKindEnum.Fleet, (await _Database.Vessels.ReadAsync(tenantId, asked.Value, token).ConfigureAwait(false))?.FleetId);
                    break;
                case AuthorityScopeKindEnum.Captain:
                    Captain? captain = await _Database.Captains.ReadAsync(tenantId, asked.Value, token).ConfigureAwait(false);
                    reach.With(AuthorityScopeKindEnum.Login, captain?.LoginId).With(AuthorityScopeKindEnum.Runtime, captain?.Runtime.ToString());
                    break;
                case AuthorityScopeKindEnum.Subtree:
                    foreach (Employee above in await _Database.Employees.EnumerateChainAsync(tenantId, asked.Value, token).ConfigureAwait(false)) reach.With(AuthorityScopeKindEnum.Subtree, above.Id);
                    break;
            }

            return held.Any(s => reach.Subjects.TryGetValue(s.Kind, out List<string>? names) && names.Contains(s.Value, StringComparer.OrdinalIgnoreCase));
        }

        #endregion
    }
}
