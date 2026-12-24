namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-2.2 and AG-2.3: the decision table row by row, and the authority service over a real organization, with the rule that a
    /// grant never outlives its grantor's rights.
    /// </summary>
    public sealed class AuthorityDecisionTableSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.AuthorityDecisionTable";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Pure("every_row_decides", "Each row of the table decides for some caller, and every combination of facts has an answer", TestTags.Positive, EveryRowDecides),
                Pure("rules_hold_for_every_fact", "No facts let an employee do a person's act, change itself, or act with no item and no duty", TestTags.Negative, RulesHold),
                Pure("every_kind_is_declared", "The seventeen kinds have a row, and each of them can be granted", TestTags.Positive, EveryKindIsDeclared),
                Case("workspace_kinds", "An item that names the Dock kind does not cover Scratch work, and one without a kind covers both", TestTags.Positive, WorkspaceKindsAsync),
                Case("grant_covers_its_scope", "An item covers a vessel, a fleet or any, and nothing else", TestTags.Positive, GrantCoversItsScopeAsync),
                Case("choices_need_their_own_kind", "A dispatch that names a pipeline or a captain needs those kinds too", TestTags.Negative, ChoicesNeedTheirOwnKindAsync),
                Case("hire_limits", "Hiring stops at the headcount, at another duty and under another manager", TestTags.Negative, HireLimitsAsync),
                Case("parallel_limit_fails_closed", "An item with a parallel limit covers nothing until work can be counted", TestTags.Negative, ParallelLimitAsync),
                Case("tree_is_respected", "Nobody changes itself, its manager or another team, and a move is no retuning", TestTags.Negative, TreeIsRespectedAsync),
                Case("lost_permission_stops_items", "An item stops when its grantor loses the role, and the owner is told once", TestTags.Negative, LostPermissionAsync),
                Case("removed_user_stops_items", "An item stops when its grantor is deactivated, deleted or leaves the tenant", TestTags.Negative, RemovedUserAsync),
                Case("expired_and_revoked_items", "An item stops at its expiry and at its revocation", TestTags.Negative, ExpiredAndRevokedAsync),
                Case("passed_down_items_follow_their_source", "An item passed down stops with the item it came from", TestTags.Negative, PassedDownAsync),
                Case("out_of_scope_place_is_named", "A pending proposal whose permission does not reach the act carries that place with its name, so no client looks it up", TestTags.Positive, PlaceNamedAsync),
                Case("approvers_are_named", "The answer names the manager that may act for its team, then the owner, then the admins", TestTags.Positive, ApproversAsync),
                Case("person_behind_limits_the_run", "A run for a person without the role waits for an approver, whatever the employee holds", TestTags.Negative, PersonBehindAsync),
                Case("stage_work_keeps_to_its_duty", "A run that directs nobody calls the tools of its duty and reads nothing else", TestTags.Negative, StageWorkAsync),
                Case("grants_are_checked", "A grant needs a person who could do the act, a known scope and a kind that is in use", TestTags.Negative, GrantsAreCheckedAsync),
                Case("preview_says_it_plainly", "The preview lists every kind, judges drafts and writes nothing", TestTags.Positive, PreviewAsync),
                Case("other_tenant_sees_nothing", "Another tenant cannot read, grant, preview or revoke", TestTags.Negative, OtherTenantAsync),
                Case("harbor_probe_owner_or_server_admin", "A command on a Harbor runs only for its owner or a server admin, never for a colleague tenant admin", TestTags.Negative, HarborProbeAsync),
                Case("server_wide_acts_are_refused_to_runs", "A run, even for a tenant admin or a server admin, is refused a server-wide act at once and nothing waits for an approver", TestTags.Negative, ServerWideAsync),
                Case("host_commands_stay_at_the_admiral", "A command on a host is refused to a relayed person and to an account changed from outside, and allowed to the elevated person (O-26)", TestTags.Negative, HostCommandsAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Authority decision table (AG-2.2, AG-2.3)", cases);
        }

        private static void EveryRowDecides()
        {
            HashSet<AuthorityDecisionRow> decided = new HashSet<AuthorityDecisionRow>();
            foreach (AuthorityFacts facts in AuthorityFactsWalk.All()) decided.Add(AuthorityDecisionTable.Find(facts));
            List<string> silent = AuthorityDecisionTable.Rows.Where(r => !decided.Contains(r)).Select(r => r.When).ToList();
            AssertEqual("", String.Join("; ", silent), "rows that never decide");
            AssertEqual(AuthorityDecisionTable.Rows.Count, AuthorityDecisionTable.Rows.Select(r => r.Reason + " " + r.When).Distinct().Count(), "rows are distinct");
            foreach (AuthorityReasonEnum reason in Enum.GetValues<AuthorityReasonEnum>())
                AssertTrue(AuthorityDecisionTable.Rows.Any(r => r.Reason == reason), "a row gives " + reason);
            foreach (AuthorityDecisionRow row in AuthorityDecisionTable.Rows)
            {
                if (row.Outcome == AuthorityOutcomeEnum.Allowed) AssertNull(row.Code, row.When);
                if (row.Outcome == AuthorityOutcomeEnum.NeedsApproval) AssertEqual(AuthorityDecisionTable.AuthorityRequiredCode, row.Code, row.When);
            }
        }

        private static void RulesHold()
        {
            foreach (AuthorityFacts facts in AuthorityFactsWalk.All())
            {
                AuthorityDecisionRow row = AuthorityDecisionTable.Find(facts);
                bool allowed = row.Outcome == AuthorityOutcomeEnum.Allowed;
                if (facts.Caller != AuthorityCallerEnum.Employee)
                {
                    AssertTrue(row.Outcome != AuthorityOutcomeEnum.NeedsApproval, "only an employee's act waits for approval");
                    if (!facts.IsPersonOnly || !allowed) continue;
                    bool open = facts.Caller == AuthorityCallerEnum.Person && (!facts.NeedsElevation || facts.IsElevated)
                        || facts.Caller == AuthorityCallerEnum.Harness && facts.IsLent
                        || facts.Caller == AuthorityCallerEnum.Provisioning && facts.AllowsProvisioning;
                    AssertTrue(open && facts.HasRole, "a person's act by " + facts.Caller);
                    if (facts.Caller == AuthorityCallerEnum.Person) AssertFalse(facts.IsRelayed || facts.IsAccountHeld, "a person's act that stays at the Admiral, relayed or held");
                    continue;
                }

                if (facts.IsPersonOnly || !facts.IsDeclared || facts.Audience == ToolAudienceEnum.PeopleOnly) AssertEqual(AuthorityOutcomeEnum.Refused, row.Outcome, row.When);
                if (facts.IsServerWide) AssertEqual(AuthorityOutcomeEnum.Refused, row.Outcome, "a server-wide act by a run: " + row.When);
                if (facts.Audience == ToolAudienceEnum.Holder && facts.IsFrozen) AssertEqual(AuthorityOutcomeEnum.Refused, row.Outcome, row.When);
                if ((facts.Audience == ToolAudienceEnum.RunsOnly || facts.Audience == ToolAudienceEnum.Holder) || !allowed || facts.IsRead) continue;
                AssertTrue(facts.Target == AuthorityTargetEnum.None || facts.Target == AuthorityTargetEnum.Below, row.When);
                AssertTrue(facts.IsDutyTool || facts.IsFreeze && facts.Target == AuthorityTargetEnum.Below && facts.PersonBehindCan || facts.Coverage == AuthorityCoverageEnum.Covered && facts.PersonBehindCan, row.When);
            }
        }

        private static void EveryKindIsDeclared()
        {
            AssertEqual(String.Join(",", Enum.GetNames<AuthorityKindEnum>()), String.Join(",", AuthorityKindCatalog.Rows.Select(r => r.Kind)), "one row for each kind, in order");
            AssertEqual(17, AuthorityKindCatalog.Rows.Count);
            AssertEqual("", String.Join(",", AuthorityKindCatalog.Rows.Where(r => r.ArrivesWith != null).Select(r => r.Kind)));
            AssertEqual("UseToolServer", String.Join(",", AuthorityKindCatalog.Rows.Where(r => r.HeldThrough != null).Select(r => r.Kind)), "held through tool grants, not as an item");
            foreach (AuthorityKindDefinition row in AuthorityKindCatalog.Rows) AssertTrue(row.RequiredScopes.All(row.Scopes.Contains), row.Kind + " requires a scope it takes");
        }

        private static async Task WorkspaceKindsAsync(AuthorityFixture fx)
        {
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Dispatch, null, new AuthorityScope(AuthorityScopeKindEnum.Vessel, fx.Vessel1.Id));
            string scratch = JsonHelper.Serialize(new { vesselId = fx.Vessel1.Id, title = "t", workspaceKind = "Scratch" });
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.CoveredByItem, await fx.EvaluateAsync(fx.Vp, "create_mission", scratch));
            await fx.GrantAsync(fx.Director, AuthorityKindEnum.Dispatch, null, new AuthorityScope(AuthorityScopeKindEnum.Vessel, fx.Vessel1.Id), new AuthorityScope(AuthorityScopeKindEnum.WorkspaceKind, "Dock"));
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.CoveredByItem, await fx.DispatchAsync(fx.Director, fx.Vessel1.Id));
            AuthorityDecision kind = await fx.EvaluateAsync(fx.Director, "create_mission", scratch);
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.OutOfScope, kind);
            AssertTrue(kind.MissingScopes.Any(s => s.Kind == AuthorityScopeKindEnum.WorkspaceKind && s.Value == "Scratch"), "the kind it lacks is named");
        }

        private static async Task GrantCoversItsScopeAsync(AuthorityFixture fx)
        {
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.NotGranted, await fx.DispatchAsync(fx.Vp, fx.Vessel1.Id));
            AuthorityItem one = await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Dispatch, null, new AuthorityScope(AuthorityScopeKindEnum.Vessel, fx.Vessel1.Id));
            AuthorityDecision covered = await fx.DispatchAsync(fx.Vp, fx.Vessel1.Id);
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.CoveredByItem, covered);
            AssertEqual(one.Id, covered.ItemIds.Single(), "the answer names the item");
            AuthorityDecision outside = await fx.DispatchAsync(fx.Vp, fx.Vessel2.Id);
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.OutOfScope, outside);
            AssertEqual(AuthorityKindEnum.Dispatch, outside.MissingKind);
            AssertEqual("Vessel " + fx.Vessel2.Id, String.Join(",", outside.MissingScopes.Select(s => s.Kind + " " + s.Value)), "as narrow as the act");
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.OutOfScope, await fx.DispatchAsync(fx.Vp, "vsl_unknown"), "a vessel that is not there");

            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Dispatch, null, new AuthorityScope(AuthorityScopeKindEnum.Fleet, fx.Fleet2.Id));
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.CoveredByItem, await fx.DispatchAsync(fx.Vp, fx.Vessel2.Id), "by its fleet");
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.NotGranted, await fx.DispatchAsync(fx.Director, fx.Vessel1.Id), "a report holds nothing of its manager's");
            await fx.GrantAsync(fx.Director, AuthorityKindEnum.Dispatch, null, new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any));
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.CoveredByItem, await fx.DispatchAsync(fx.Director, fx.Vessel2.Id), "any vessel");
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.NoKindCovers, await fx.EvaluateAsync(fx.Director, "dispatch", "{\"vesselId\":" + 5 + "}"), "arguments that cannot be read");
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.NoKindCovers, await fx.EvaluateAsync(fx.Director, "dispatch", JsonHelper.Serialize(new { vesselId = fx.Vessel1.Id, approvalOptions = new { approveAll = true } })), "work that never asks");
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.NoKindCovers, await fx.EvaluateAsync(fx.Director, "create_release", "{}"), "a tool with no kind");
            AssertDecision(AuthorityOutcomeEnum.Refused, AuthorityReasonEnum.Undeclared, await fx.EvaluateAsync(fx.Director, "no_such_tool", "{}"));
        }

        private static async Task ChoicesNeedTheirOwnKindAsync(AuthorityFixture fx)
        {
            AuthorityScope any = new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any);
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Dispatch, null, any);
            Captain claude = await fx.Employees.CaptainAsync("claude");
            Captain other = await fx.Employees.CaptainAsync("other");
            string named = JsonHelper.Serialize(new { vesselId = fx.Vessel1.Id, missions = new object[] { new { title = "t", requestedCaptainId = claude.Id } } });
            AuthorityDecision missing = await fx.EvaluateAsync(fx.Vp, "dispatch", named);
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.NotGranted, missing);
            AssertEqual(AuthorityKindEnum.ChooseCaptain, missing.MissingKind);
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.ChooseCaptain, null, new AuthorityScope(AuthorityScopeKindEnum.Captain, claude.Id));
            AuthorityDecision both = await fx.EvaluateAsync(fx.Vp, "dispatch", named);
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.CoveredByItem, both);
            AssertEqual(2, both.ItemIds.Count, "one item for each kind");
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.OutOfScope, await fx.EvaluateAsync(fx.Vp, "dispatch", named.Replace(claude.Id, other.Id, StringComparison.Ordinal)));
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.OutOfScope, await fx.EvaluateAsync(fx.Vp, "dispatch", JsonHelper.Serialize(new { vesselId = fx.Vessel1.Id, captainAssignments = new object[] { new { employeeName = "Worker", fallbackTier = "Premium" } } })), "a tier");
            AuthorityDecision pipeline = await fx.EvaluateAsync(fx.Vp, "dispatch", JsonHelper.Serialize(new { vesselId = fx.Vessel1.Id, pipeline = "Nowhere" }));
            AssertEqual(AuthorityKindEnum.ChoosePipeline, pipeline.MissingKind);
        }

        private static async Task HireLimitsAsync(AuthorityFixture fx)
        {
            await fx.GrantAsync(fx.Director, AuthorityKindEnum.Hire, r => { r.HeadcountLimit = 2; r.DepthLimit = 1; }, new AuthorityScope(AuthorityScopeKindEnum.Duty, "Build"));
            string hire = JsonHelper.Serialize(new { name = "New", parentEmployeeId = fx.Director.Id, duties = new[] { "Build" } });
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.CoveredByItem, await fx.EvaluateAsync(fx.Director, "hire_employee", hire));
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.OutOfScope, await fx.EvaluateAsync(fx.Director, "hire_employee", hire.Replace("[\"Build\"]", "[\"Build\",\"Plan\"]", StringComparison.Ordinal)), "every duty must be covered");
            AssertDecision(AuthorityOutcomeEnum.Refused, AuthorityReasonEnum.OutsideSubtree, await fx.EvaluateAsync(fx.Director, "hire_employee", hire.Replace(fx.Director.Id, fx.Vp.Id, StringComparison.Ordinal)));
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.CoveredByItem, await fx.EvaluateAsync(fx.Director, "hire_employee", "{\"name\":\"Mine\",\"duties\":[\"Build\"]}"), "with no manager the hire goes under the hirer");
            string preview = JsonHelper.Serialize(new { name = "New", duties = new[] { "Build" } });
            AssertEqual(AuthorityOutcomeEnum.Allowed, (await fx.EvaluateAsync(fx.Director, "preview_hire", preview)).Outcome, "the name of a new employee is nobody outside the team");
            AssertEqual(AuthorityOutcomeEnum.Allowed, (await fx.EvaluateAsync(fx.Director, "preview_hire", hire)).Outcome, "a place under the hirer");
            AssertEqual(AuthorityKindEnum.ReadAcross, (await fx.EvaluateAsync(fx.Director, "preview_hire", hire.Replace(fx.Director.Id, fx.Other.Id, StringComparison.Ordinal))).MissingKind, "a place in another team");
            AssertDecision(AuthorityOutcomeEnum.Refused, AuthorityReasonEnum.PersonOnly, await fx.EvaluateAsync(fx.Director, "create_employee", hire), "create_employee stays a person's act");
            await fx.Employees.HireAsync(fx.Admin, "Second", fx.Director);
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.LimitReached, await fx.EvaluateAsync(fx.Director, "hire_employee", hire));
        }

        private static async Task ParallelLimitAsync(AuthorityFixture fx)
        {
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Dispatch, r => r.ParallelLimit = 2, new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any));
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.LimitReached, await fx.DispatchAsync(fx.Vp, fx.Vessel1.Id), "unknown use");
            FixedAuthorityUsage usage = new FixedAuthorityUsage { Running = 1 };
            fx.Authority.Usage = usage;
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.CoveredByItem, await fx.DispatchAsync(fx.Vp, fx.Vessel1.Id));
            usage.Running = 2;
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.LimitReached, await fx.DispatchAsync(fx.Vp, fx.Vessel1.Id));
        }

        private static async Task TreeIsRespectedAsync(AuthorityFixture fx)
        {
            await fx.GrantAsync(fx.Director, AuthorityKindEnum.Retune, null);
            await fx.GrantAsync(fx.Director, AuthorityKindEnum.Retire, null);
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.CoveredByItem, await fx.EvaluateAsync(fx.Director, "update_employee", JsonHelper.Serialize(new { employeeId = fx.Builder.Id, title = "t" })));
            AssertDecision(AuthorityOutcomeEnum.Refused, AuthorityReasonEnum.OwnDefinition, await fx.EvaluateAsync(fx.Director, "update_employee", JsonHelper.Serialize(new { employeeId = fx.Director.Id, title = "t" })));
            AssertDecision(AuthorityOutcomeEnum.Refused, AuthorityReasonEnum.OwnDefinition, await fx.EvaluateAsync(fx.Director, "retire_employee", JsonHelper.Serialize(new { employeeId = fx.Vp.Id })));
            AssertDecision(AuthorityOutcomeEnum.Refused, AuthorityReasonEnum.OutsideSubtree, await fx.EvaluateAsync(fx.Director, "retire_employee", JsonHelper.Serialize(new { employeeId = fx.Other.Id })));
            AssertDecision(AuthorityOutcomeEnum.Refused, AuthorityReasonEnum.OutsideSubtree, await fx.EvaluateAsync(fx.Director, "retire_employee", JsonHelper.Serialize(new { employeeId = fx.Builder.Id, successorId = fx.Other.Id })), "the team may not go to another");
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.NoKindCovers, await fx.EvaluateAsync(fx.Director, "update_employee", "{\"employeeId\":\"" + fx.Builder.Id + "\",\"parentEmployeeId\":null}"), "making a report a root");
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.ReadByDirector, await fx.EvaluateAsync(fx.Director, "get_employee", JsonHelper.Serialize(new { employeeId = fx.Vp.Id })));
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.NotGranted, await fx.EvaluateAsync(fx.Director, "get_employee", JsonHelper.Serialize(new { employeeId = fx.Other.Id })), "reading across");
            await fx.GrantAsync(fx.Director, AuthorityKindEnum.ReadAcross, null, new AuthorityScope(AuthorityScopeKindEnum.Subtree, fx.Other.Id));
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.CoveredByItem, await fx.EvaluateAsync(fx.Director, "get_employee", JsonHelper.Serialize(new { employeeId = fx.Other.Id })));
        }

        private static async Task LostPermissionAsync(AuthorityFixture fx)
        {
            AuthorityItem item = await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Dispatch, null, new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any));
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.CoveredByItem, await fx.DispatchAsync(fx.Vp, fx.Vessel1.Id));
            UserMaster grantor = (await fx.Db.Users.ReadByIdAsync(fx.Grantor.UserId!))!;
            grantor.IsTenantAdmin = false;
            await fx.Db.Users.UpdateAsync(grantor);
            AssertEqual(1, await fx.Authority.NoticeGrantorAsync(grantor.Id), "the change is noticed at once");
            for (int i = 0; i < 3; i++) AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.GrantorLostRights, await fx.DispatchAsync(fx.Vp, fx.Vessel1.Id));
            EnumerationResult<ArmadaEvent> told = await fx.Db.Events.EnumerateAsync(new EnumerationQuery(50) { EventType = AuthorityService.StoppedEvent });
            AssertEqual(1, told.Objects.Count, "the owner is told once");
            AssertEqual(fx.Admin.UserId, told.Objects[0].UserId, "the owner of the root");
            AssertEqual(EmployeeFixture.TenantA, told.Objects[0].TenantId);
            EnumerationResult<AuthorityItem> listed = (await fx.Grants.EnumerateAsync(fx.Admin, fx.Vp.Id, new EnumerationQuery()))!;
            AssertEqual(AuthorityItemStateEnum.Stopped, listed.Objects.Single(i => i.Id == item.Id).State);
        }

        private static async Task RemovedUserAsync(AuthorityFixture fx)
        {
            AuthorityScope any = new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any);
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Dispatch, null, any);
            UserMaster grantor = (await fx.Db.Users.ReadByIdAsync(fx.Grantor.UserId!))!;
            grantor.Active = false;
            await fx.Db.Users.UpdateAsync(grantor);
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.GrantorLostRights, await fx.DispatchAsync(fx.Vp, fx.Vessel1.Id), "deactivated");
            grantor.Active = true;
            await fx.Db.Users.UpdateAsync(grantor);
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.CoveredByItem, await fx.DispatchAsync(fx.Vp, fx.Vessel1.Id));
            foreach (ArmadaEvent written in (await fx.Db.Events.EnumerateAsync(grantor.TenantId)).Where(e => e.UserId == grantor.Id)) await fx.Db.Events.DeleteAsync(grantor.TenantId, written.Id);
            await fx.Db.Users.DeleteAsync(grantor.TenantId, grantor.Id);
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.GrantorLostRights, await fx.DispatchAsync(fx.Vp, fx.Vessel1.Id), "deleted");

            AuthorityItem foreign = new AuthorityItem { TenantId = EmployeeFixture.TenantA, EmployeeId = fx.Director.Id, Kind = AuthorityKindEnum.Dispatch, GrantedByUserId = fx.Employees.AdminB.UserId, Scopes = new List<AuthorityScope> { any } };
            UserMaster elsewhere = (await fx.Db.Users.ReadByIdAsync(fx.Employees.AdminB.UserId!))!;
            elsewhere.IsTenantAdmin = true;
            await fx.Db.Users.UpdateAsync(elsewhere);
            await fx.Db.AuthorityItems.CreateAsync(foreign);
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.GrantorLostRights, await fx.DispatchAsync(fx.Director, fx.Vessel1.Id), "an admin of another tenant");
        }

        private static async Task ExpiredAndRevokedAsync(AuthorityFixture fx)
        {
            AuthorityScope any = new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any);
            await fx.Db.AuthorityItems.CreateAsync(new AuthorityItem
            {
                TenantId = EmployeeFixture.TenantA, EmployeeId = fx.Vp.Id, Kind = AuthorityKindEnum.Dispatch, GrantedByUserId = fx.Grantor.UserId,
                ExpiresUtc = DateTime.UtcNow.AddMinutes(-1), Scopes = new List<AuthorityScope> { any }
            });
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.Expired, await fx.DispatchAsync(fx.Vp, fx.Vessel1.Id));
            AuthorityItem item = await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Dispatch, r => r.ExpiresUtc = DateTime.UtcNow.AddHours(1), any);
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.CoveredByItem, await fx.DispatchAsync(fx.Vp, fx.Vessel1.Id));
            AuthorityResult<AuthorityItem> revoked = await fx.Grants.RevokeAsync(fx.Admin, fx.Vp.Id, item.Id);
            AssertEqual(AuthorityItemStateEnum.Revoked, revoked.Value!.State);
            AssertEqual(fx.Admin.UserId, revoked.Value.RevokedByUserId);
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.Expired, await fx.DispatchAsync(fx.Vp, fx.Vessel1.Id), "only the expired one is left");
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await fx.Grants.RevokeAsync(fx.Admin, fx.Vp.Id, item.Id)).Status, "revoking twice is harmless");
            AssertEqual(EmployeeWriteStatusEnum.NotFound, (await fx.Grants.RevokeAsync(fx.Admin, fx.Director.Id, item.Id)).Status, "under another employee");
        }

        private static async Task PassedDownAsync(AuthorityFixture fx)
        {
            AuthorityScope any = new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any);
            AuthorityItem source = await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Dispatch, r => r.Delegable = true, any);
            await fx.Db.AuthorityItems.CreateAsync(new AuthorityItem
            {
                TenantId = EmployeeFixture.TenantA, EmployeeId = fx.Director.Id, Kind = AuthorityKindEnum.Dispatch, GrantedByUserId = fx.Grantor.UserId,
                GrantedByEmployeeId = fx.Vp.Id, SourceItemId = source.Id, Scopes = new List<AuthorityScope> { any }
            });
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.CoveredByItem, await fx.DispatchAsync(fx.Director, fx.Vessel1.Id));
            await fx.Grants.RevokeAsync(fx.Admin, fx.Vp.Id, source.Id);
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.GrantorLostRights, await fx.DispatchAsync(fx.Director, fx.Vessel1.Id));
        }

        private static async Task PlaceNamedAsync(AuthorityFixture fx)
        {
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Dispatch, null, new AuthorityScope(AuthorityScopeKindEnum.Vessel, fx.Vessel1.Id));
            ProposalRules rules = new ProposalRules(fx.Db, fx.Authority);
            Proposal asked = OutOfScope(fx, fx.Vessel2.Id);
            List<AuthorityPlace> place = (await rules.NameMissingPlaceAsync(asked, null))!;
            AssertNotNull(place, "the place it does not reach");
            AssertEqual("Vessel " + fx.Vessel2.Id + " " + fx.Vessel2.Name, String.Join(",", place.Select(p => p.Kind + " " + p.Value + " " + p.Name)), "named, as narrow as the act");

            List<AuthorityPlace> gone = await new AuthorityPlaceNamer(fx.Db).NameAsync(fx.Vp.TenantId!, new[] { new AuthorityScope(AuthorityScopeKindEnum.Vessel, "vsl_unknown"), new AuthorityScope(AuthorityScopeKindEnum.Duty, "Build") });
            AssertEqual("vsl_unknown,Build", String.Join(",", gone.Select(p => p.Value)));
            AssertNull(gone[0].Name, "a vessel that is not there keeps its id");
            AssertNull(gone[1].Name, "a word needs no name");
            List<AuthorityPlace> foreign = await new AuthorityPlaceNamer(fx.Db).NameAsync("ten_other", new[] { new AuthorityScope(AuthorityScopeKindEnum.Vessel, fx.Vessel2.Id) });
            AssertNull(foreign.Single().Name, "never the name of a record of another tenant");

            Proposal other = OutOfScope(fx, fx.Vessel2.Id);
            other.Reason = AuthorityReasonEnum.NotGranted;
            AssertNull(await rules.NameMissingPlaceAsync(other, null), "only when the permission does not reach the act");
            asked.Status = ProposalStatusEnum.Executed;
            AssertNull(await rules.NameMissingPlaceAsync(asked, null), "only while it waits");
        }

        private static Proposal OutOfScope(AuthorityFixture fx, string vesselId)
        {
            return new Proposal
            {
                TenantId = fx.Vp.TenantId,
                EmployeeId = fx.Vp.Id,
                Source = ProposalSourceEnum.Captain,
                ToolName = "dispatch",
                ArgumentsText = JsonHelper.Serialize(new { vesselId = vesselId, title = "t" }),
                Status = ProposalStatusEnum.Pending,
                Reason = AuthorityReasonEnum.OutOfScope,
                MissingKind = AuthorityKindEnum.Dispatch
            };
        }

        private static async Task ApproversAsync(AuthorityFixture fx)
        {
            AuthorityScope any = new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any);
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.ActForTeam, null);
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Dispatch, null, any);
            AuthorityDecision alone = await fx.DispatchAsync(fx.Director, fx.Vessel1.Id);
            AssertFalse(alone.Approvers.Any(a => a.Kind == AuthorityApproverKindEnum.Employee), "the manager may not pass this item down");
            AssertEqual(fx.Admin.UserId, alone.Approvers[0].Id, "the owner comes first among people");
            AssertTrue(alone.Approvers.Any(a => a.Id == fx.Grantor.UserId), "a tenant admin");
            AssertFalse(alone.Approvers.Any(a => a.Id == fx.Employees.UserA.UserId), "a user who could not do it");
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Dispatch, r => r.Delegable = true, any);
            AuthorityDecision managed = await fx.DispatchAsync(fx.Director, fx.Vessel1.Id);
            AssertEqual(fx.Vp.Id, managed.Approvers[0].Id, "the nearest manager that may act for its team");
            AuthorityErrorDetail detail = AuthorityErrorDetail.From(managed);
            AssertEqual("AuthorityRequired", detail.Code);
            AssertEqual(managed.Approvers.Count, detail.Approvers.Count);
        }

        private static async Task PersonBehindAsync(AuthorityFixture fx)
        {
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Dispatch, null, new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any));
            FixedLineagePeople people = new FixedLineagePeople();
            people.UserIds.Add(fx.Admin.UserId!);
            fx.Authority.LineagePeople = people;
            AuthContext run = fx.RunOf(fx.Vp);
            run.LineageId = "lin_test";
            string json = JsonHelper.Serialize(new { vesselId = fx.Vessel1.Id });
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.CoveredByItem, await fx.Authority.EvaluateAsync(run, AuthorityAct.ForTool("dispatch", json)));
            people.UserIds.Add(fx.Employees.UserA.UserId!);
            AuthorityDecision limited = await fx.Authority.EvaluateAsync(run, AuthorityAct.ForTool("dispatch", json));
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.PersonBehindCannot, limited, "what all of them could do");
            AssertFalse(limited.Approvers.Any(a => a.Kind == AuthorityApproverKindEnum.Employee), "no manager can take it on");
        }

        private static async Task StageWorkAsync(AuthorityFixture fx)
        {
            AuthContext run = await fx.MissionRunAsync(fx.Builder, DutyEnum.Build, false);
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.DutyTool, await fx.Authority.EvaluateAsync(run, AuthorityAct.ForTool("mission_status", "{}")));
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.RunPlumbing, await fx.Authority.EvaluateAsync(run, AuthorityAct.ForTool("cli_permission_prompt", "{}")));
            AssertDecision(AuthorityOutcomeEnum.Refused, AuthorityReasonEnum.NotInDuty, await fx.Authority.EvaluateAsync(run, AuthorityAct.ForTool("get_captain_log", "{}")));

            // The gap of 1.8.0: these passed on the role of the mission's owner.
            AuthContext owned = await fx.MissionRunAsync(fx.Builder, DutyEnum.Build, true);
            foreach (string tool in new[] { "create_release", "run_check", "dispatch", "delete_vessel" })
                AssertEqual(AuthorityOutcomeEnum.NeedsApproval, (await fx.Authority.EvaluateAsync(owned, AuthorityAct.ForTool(tool, "{}"))).Outcome, tool);
            AssertDecision(AuthorityOutcomeEnum.Refused, AuthorityReasonEnum.PersonOnly, await fx.Authority.EvaluateAsync(owned, AuthorityAct.ForTool("approve_deployment", "{}")));
            HashSet<string> shown = await fx.Authority.ListToolsAsync(owned, McpToolAuthorizationRegistry.GetDeclaredTools());
            AssertTrue(shown.Contains("mission_status") && shown.Contains("armada_submit_result"), "the tools of the duty");
            AssertFalse(shown.Contains("dispatch") || shown.Contains("get_captain_log") || shown.Contains("armada_submit_plan") || shown.Contains("approve_deployment"), String.Join(",", shown));
            HashSet<string> manager = await fx.Authority.ListToolsAsync(fx.RunOf(fx.Director), McpToolAuthorizationRegistry.GetDeclaredTools());
            AssertTrue(manager.Contains("get_captain_log") && !manager.Contains("dispatch"), "a manager reads, and sees the act tools it holds an authority for");

            // A model calls only what it is shown, so a turn must see the tools it assigns, reports and ends a wake with.
            AuthContext turn = fx.RunOf(fx.Director);
            turn.ConversationId = "ath_tools_test";
            turn.TurnId = "trn_tools_test";
            HashSet<string> inTurn = await fx.Authority.ListToolsAsync(turn, McpToolAuthorizationRegistry.GetDeclaredTools());
            foreach (string tool in new[] { "assign_work", "file_report", "armada_submit_wake_outcome", "read_incoming", "whoami", "request_authority" })
                AssertTrue(inTurn.Contains(tool), "a turn sees " + tool);
            foreach (string tool in new[] { "armada_submit_plan", "armada_submit_result", "armada_submit_verdict", "publish_package" })
                AssertFalse(inTurn.Contains(tool), "a turn holds no stage, so it does not see " + tool);
        }

        private static async Task GrantsAreCheckedAsync(AuthorityFixture fx)
        {
            await Refused(EmployeeWriteStatusEnum.Forbidden, fx.AsToken(fx.Admin), new AuthorityGrantRequest { Kind = AuthorityKindEnum.Retire }, "a token");
            await Refused(EmployeeWriteStatusEnum.Forbidden, fx.RunOf(fx.Vp), new AuthorityGrantRequest { Kind = AuthorityKindEnum.Retire }, "a run");
            await Refused(EmployeeWriteStatusEnum.Forbidden, AuthorityFixture.AsPerson(fx.Employees.UserA), new AuthorityGrantRequest { Kind = AuthorityKindEnum.Retire }, "a user and a tenant-wide employee");
            await Refused(EmployeeWriteStatusEnum.Invalid, fx.Admin, new AuthorityGrantRequest(), "no kind");
            await Refused(EmployeeWriteStatusEnum.Invalid, fx.Admin, new AuthorityGrantRequest { Kind = AuthorityKindEnum.Dispatch }, "a wide grant is written out");
            await Refused(EmployeeWriteStatusEnum.Invalid, fx.Admin, Scoped(AuthorityKindEnum.Dispatch, AuthorityScopeKindEnum.Vessel, "vsl_none"), "an unknown vessel");
            await Refused(EmployeeWriteStatusEnum.Invalid, fx.Admin, Scoped(AuthorityKindEnum.Dispatch, AuthorityScopeKindEnum.Channel, "*"), "a scope of another kind");
            await Refused(EmployeeWriteStatusEnum.Invalid, fx.Admin, Scoped(AuthorityKindEnum.Publish, AuthorityScopeKindEnum.Vessel, "*"), "a publish grant that names no registry");
            await Refused(EmployeeWriteStatusEnum.Invalid, fx.Admin, Scoped(AuthorityKindEnum.Retune, AuthorityScopeKindEnum.Subtree, fx.Other.Id), "another team");
            await Refused(EmployeeWriteStatusEnum.Invalid, fx.Admin, new AuthorityGrantRequest { Kind = AuthorityKindEnum.Retire, ParallelLimit = 2 }, "a limit of another kind");
            await Refused(EmployeeWriteStatusEnum.Invalid, fx.Admin, new AuthorityGrantRequest { Kind = AuthorityKindEnum.Retire, ExpiresUtc = DateTime.UtcNow.AddDays(-1) }, "a past expiry");
            AssertEqual(0, (await fx.Grants.EnumerateAsync(fx.Admin, fx.Vp.Id, new EnumerationQuery()))!.Objects.Count, "nothing was stored");

            async Task Refused(EmployeeWriteStatusEnum status, AuthContext caller, AuthorityGrantRequest request, string context)
            {
                AssertEqual(status, (await fx.Grants.GrantAsync(caller, fx.Vp.Id, request)).Status, context);
            }
        }

        private static async Task PreviewAsync(AuthorityFixture fx)
        {
            AuthorityPreviewRequest request = new AuthorityPreviewRequest { Tool = "dispatch", Arguments = JsonHelper.Serialize(new { vesselId = fx.Vessel1.Id }) };
            AuthorityPreview before = (await fx.Grants.PreviewAsync(fx.Admin, fx.Vp.Id, request)).Value!;
            AssertEqual(17, before.Lines.Count);
            AssertTrue(before.Lines.All(l => !l.WithoutAsking && l.Text.Length > 0));
            AssertEqual(AuthorityOutcomeEnum.NeedsApproval, before.Decision!.Outcome);
            AssertTrue(before.NotCovered.Count > 0, "it says what authority does not cover");
            request.Drafts.Add(Scoped(AuthorityKindEnum.Dispatch, AuthorityScopeKindEnum.Vessel, fx.Vessel1.Id));
            AuthorityPreview draft = (await fx.Grants.PreviewAsync(fx.Admin, fx.Vp.Id, request)).Value!;
            AssertEqual(AuthorityOutcomeEnum.Allowed, draft.Decision!.Outcome);
            AssertEqual("VP may start, change, restart and cancel voyages and missions without asking for vessel " + fx.Vessel1.Name + ".", draft.Lines[0].Text);
            AssertEqual(0, (await fx.Grants.EnumerateAsync(fx.Admin, fx.Vp.Id, new EnumerationQuery()))!.Objects.Count, "a preview writes nothing");
            AssertDecision(AuthorityOutcomeEnum.NeedsApproval, AuthorityReasonEnum.NotGranted, await fx.DispatchAsync(fx.Vp, fx.Vessel1.Id));
        }

        private static async Task OtherTenantAsync(AuthorityFixture fx)
        {
            AuthorityItem item = await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Retire, null);
            AuthContext other = AuthorityFixture.AsPerson(fx.Employees.AdminB);
            AssertNull(await fx.Grants.EnumerateAsync(other, fx.Vp.Id, new EnumerationQuery()));
            AssertEqual(EmployeeWriteStatusEnum.NotFound, (await fx.Grants.GrantAsync(other, fx.Vp.Id, new AuthorityGrantRequest { Kind = AuthorityKindEnum.Retire })).Status);
            AssertEqual(EmployeeWriteStatusEnum.NotFound, (await fx.Grants.PreviewAsync(other, fx.Vp.Id, null)).Status);
            AssertEqual(EmployeeWriteStatusEnum.NotFound, (await fx.Grants.RevokeAsync(other, fx.Vp.Id, item.Id)).Status);
        }

        private static AuthorityGrantRequest Scoped(AuthorityKindEnum kind, AuthorityScopeKindEnum scope, string value)
        {
            return new AuthorityGrantRequest { Kind = kind, Scopes = new List<AuthorityScope> { new AuthorityScope(scope, value) } };
        }

        private static void AssertDecision(AuthorityOutcomeEnum outcome, AuthorityReasonEnum reason, AuthorityDecision decision, string context = "")
        {
            AssertEqual(outcome + " " + reason, decision.Outcome + " " + decision.Reason, context + " " + decision.Act + ": " + decision.Message);
        }

        private static async Task HarborProbeAsync(AuthorityFixture fx)
        {
            const string route = "/api/v1/harbors/{id}/probe";
            AuthContext owner = AuthorityFixture.AsPerson(AuthContext.Authenticated("ten_probe", "usr_owner", false, true, "Bearer"));
            AuthContext colleague = AuthorityFixture.AsPerson(AuthContext.Authenticated("ten_probe", "usr_colleague", false, true, "Bearer"));
            AuthContext serverAdmin = AuthorityFixture.AsPerson(AuthContext.Authenticated("ten_other", "usr_root", true, true, "Bearer"));

            AssertDecision(AuthorityOutcomeEnum.Refused, AuthorityReasonEnum.ForeignHarbor, await fx.Authority.EvaluateAsync(colleague, AuthorityAct.ForRoute("POST", route, null).OnHarbor("usr_owner")), "a colleague tenant admin");
            AssertDecision(AuthorityOutcomeEnum.Refused, AuthorityReasonEnum.ForeignHarbor, await fx.Authority.EvaluateAsync(owner, AuthorityAct.ForRoute("POST", route, null).OnHarbor(null)), "a Harbor with no owner");
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.SignedInPerson, await fx.Authority.EvaluateAsync(owner, AuthorityAct.ForRoute("POST", route, null).OnHarbor("usr_owner")), "its owner");
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.SignedInPerson, await fx.Authority.EvaluateAsync(serverAdmin, AuthorityAct.ForRoute("POST", route, null).OnHarbor("usr_owner")), "a server admin");
        }

        // Fuzz finding 2: a proposal for an act only a server administrator may do waited for nobody, because no tenant admin may
        // approve it and no server administrator reads another tenant's proposals.
        private static async Task ServerWideAsync(AuthorityFixture fx)
        {
            fx.Vp.HasOffice = true;
            await fx.Db.Employees.UpdateAsync(fx.Vp, null, null);
            AuthContext turn = fx.RunOf(fx.Vp);
            turn.UserId = fx.Grantor.UserId;
            turn.ConversationId = "cnv_server_wide";
            turn.TurnId = "trn_server_wide";
            AuthContext adminRun = fx.RunOf(fx.Vp);
            adminRun.ConversationId = "cnv_server_wide_admin";
            adminRun.TurnId = "trn_server_wide_admin";
            List<string> serverWide = McpToolAuthorizationRegistry.GetDeclaredTools().Where(n => McpToolAuthorizationRegistry.GetOrDefault(n).Level == PermissionLevel.AdminOnly && !HostCommandRule.StoresCommand(n)).OrderBy(n => n, StringComparer.Ordinal).ToList();
            foreach (string tool in new[] { "backup", "stop_server", "purge_blackbox", "run_blackbox_gc" }) AssertTrue(serverWide.Contains(tool), tool + " is server-wide");
            foreach (string tool in new[] { "create_battery_pack", "update_battery_pack_manifest", "write_battery_pack_file" })
            {
                AssertFalse(serverWide.Contains(tool), tool + " stores a command, which has its own path to a person");
                AuthorityDecision stores = await fx.Authority.EvaluateAsync(turn, AuthorityAct.ForTool(tool, "{}"));
                AssertTrue(stores.Reason != AuthorityReasonEnum.ServerAdminOnly, tool + " is not refused as server-wide: " + stores.Outcome + " " + stores.Reason);
            }
            HashSet<string> shown = await fx.Authority.ListToolsAsync(turn, McpToolAuthorizationRegistry.GetDeclaredTools());
            AssertEqual("", String.Join(",", serverWide.Where(shown.Contains)), "a run is not offered what it is refused");
            foreach (string tool in serverWide)
            {
                foreach (AuthContext run in new[] { turn, adminRun, fx.RunOf(fx.Builder) })
                {
                    AuthorityDecision decision = await fx.Authority.EvaluateAsync(run, AuthorityAct.ForTool(tool, "{}"));
                    AssertEqual("Refused ServerAdminOnly ServerAdminOnly", decision.Outcome + " " + decision.Reason + " " + decision.Code, tool + " by the run of " + run.EmployeeId + " for " + run.UserId + ": " + decision.Message);
                    AssertEqual(0, decision.Approvers.Count, "nobody is asked");
                    AssertContains("Only a server administrator can do this: " + tool + ".", decision.Message ?? "", "the refusal says who can");
                }
            }

            AuthContext serverAdmin = AuthorityFixture.AsPerson(AuthContext.Authenticated(EmployeeFixture.TenantA, "usr_root", true, true, "Session"));
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.CallerPermission, await fx.Authority.EvaluateAsync(serverAdmin, AuthorityAct.ForTool("backup", "{}")), "a server administrator's own call");
            AssertDecision(AuthorityOutcomeEnum.Refused, AuthorityReasonEnum.RoleRequired, await fx.Authority.EvaluateAsync(fx.Grantor, AuthorityAct.ForTool("backup", "{}")), "a tenant admin's own call");
        }

        private static async Task HostCommandsAsync(AuthorityFixture fx)
        {
            AuthorityAct exec = AuthorityAct.ForRoute("POST", "/api/v1/workspace/vessels/{vesselId}/exec", "{\"Command\":\"id\"}");
            AuthContext person = AuthorityFixture.AsPerson(AuthContext.Authenticated("ten_host", "usr_host", false, true, "Bearer"));
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.SignedInPerson, await fx.Authority.EvaluateAsync(person, exec), "the elevated person");

            AuthContext relayed = AuthorityFixture.AsPerson(AuthContext.Authenticated("ten_host", "usr_host", false, true, "Bearer"));
            relayed.IsRelayed = true;
            AuthorityDecision through = await fx.Authority.EvaluateAsync(relayed, exec);
            AssertDecision(AuthorityOutcomeEnum.Refused, AuthorityReasonEnum.Relayed, through, "through the Proxy");
            AssertEqual(AuthorityDecisionTable.PersonOnlyCode, through.Code);
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.SignedInPerson, await fx.Authority.EvaluateAsync(relayed, AuthorityAct.ForRoute("POST", "/api/v1/credentials", null)), "an act that does not stay at the Admiral passes the relay rule");

            await fx.Db.AccountNotices.CreateAsync(new AccountNotice { TenantId = "ten_host", UserId = "usr_host", Email = "host@x.test", HeldUntilUtc = DateTime.UtcNow.AddHours(1), CreatedUtc = DateTime.UtcNow });
            AuthorityDecision held = await fx.Authority.EvaluateAsync(person, exec);
            AssertDecision(AuthorityOutcomeEnum.Refused, AuthorityReasonEnum.AccountHeld, held, "an account changed from outside");
            AssertEqual(AuthorityDecisionTable.AccountHeldCode, held.Code);
            AssertContains("run commands on hosts", held.Message, "the hold says when");
            AssertDecision(AuthorityOutcomeEnum.Allowed, AuthorityReasonEnum.CallerPermission, await fx.Authority.EvaluateAsync(person, AuthorityAct.ForRoute("POST", "/api/v1/check-runs", "{\"Type\":\"Build\"}")), "a check of the profile's command is no act of a person");
            AssertDecision(AuthorityOutcomeEnum.Refused, AuthorityReasonEnum.AccountHeld, await fx.Authority.EvaluateAsync(person, AuthorityAct.ForTool("run_check", "{\"commandOverride\":\"id\"}")), "the tool with a command override");
        }

        private static TestCaseDescriptor Pure(string id, string name, string tag, Action body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, ct =>
            {
                body();
                return Task.CompletedTask;
            }, tags: new List<string> { tag });
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<AuthorityFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fixture = await AuthorityFixture.CreateAsync();
                await body(fixture);
            }, tags: new List<string> { tag, TestTags.Database });
        }
    }
}
