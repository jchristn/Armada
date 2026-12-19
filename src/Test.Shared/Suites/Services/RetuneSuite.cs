namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-3.6: retuning an employee by class, with the origin the server derives, evidence, locks, the retune guards and
    /// project overrides.
    /// </summary>
    public sealed class RetuneSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Retune";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("person_retune_activates", "A person's retune of the instructions writes an active revision with origin Person and the text it was given", TestTags.Positive, PersonRetuneActivatesAsync),
                Case("preview_changes_nothing", "A preview names the classes, the diff and the effect, and writes nothing", TestTags.Positive, PreviewChangesNothingAsync),
                Case("agent_reach", "An agent never retunes itself or anyone outside its team", TestTags.Negative, AgentReachAsync),
                Case("self_initiated_needs_evidence", "A self-initiated retune without evidence, or with evidence about someone else, is refused with EvidenceRequired", TestTags.Negative, SelfInitiatedNeedsEvidenceAsync),
                Case("evidence_guard_counts_finished_missions", "A self-initiated retune needs RetuneEvidence finished missions and trips RetuneInterval without them", TestTags.Negative, EvidenceGuardAsync),
                Case("interval_and_oscillation", "A second self-initiated retune within the interval trips RetuneInterval, and bringing back an old revision trips RetuneOscillation", TestTags.Negative, IntervalAndOscillationAsync),
                Case("person_directed_cites_a_message", "An agent citing a person's message in its conversation retunes with origin PersonDirected and no guard", TestTags.Positive, PersonDirectedAsync),
                Case("locks", "A lock is a person's act, and a retune that touches a locked field is refused with Locked", TestTags.Negative, LocksAsync),
                Case("authority_trial_required_and_limit", "Retune authority with TrialRequired refuses a direct retune, and RetuneLimit caps retunes per period", TestTags.Negative, AuthorityLimitsAsync),
                Case("vessel_retune_writes_override", "A retune aimed at a vessel writes a project profile override and no revision", TestTags.Positive, VesselOverrideAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Retuning (AG-3.6)", cases);
        }

        private static async Task PersonRetuneActivatesAsync(EmployeeFixture fx)
        {
            RetuneService retunes = Retunes(fx);
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A");
            RetuneResult result = await retunes.RetuneAsync(fx.AdminA, worker.Id, new RetuneRequest { Instructions = "Run the tests before you submit.", Reason = "Missed tests." });
            AssertEqual(RetuneEffectEnum.Activates, result.Preview.Effect);
            AssertEqual(EmployeeRevisionOriginEnum.Person, result.Revision!.Origin);
            AssertEqual(EmployeeRevisionStateEnum.Active, result.Revision.State);
            AssertEqual("Run the tests before you submit.", result.Revision.Definition.PromptTemplateContent);
            AssertTrue(result.Preview.Classes.SequenceEqual(new[] { RetuneClassEnum.Instructions }), "one class");
            Employee read = (await fx.Db.Employees.ReadAsync(worker.Id))!;
            AssertEqual(result.Revision.Id, read.CurrentRevisionId);
            PromptTemplate? template = await fx.Db.PromptTemplates.ReadByNameAsync(EmployeeFixture.TenantA, read.PromptTemplateName!);
            AssertEqual("Run the tests before you submit.", template?.Content, "the instructions are the employee's own template");
        }

        private static async Task PreviewChangesNothingAsync(EmployeeFixture fx)
        {
            RetuneService retunes = Retunes(fx);
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A");
            RetunePreview preview = await retunes.PreviewAsync(fx.AdminA, worker.Id, new RetuneRequest { Duties = new List<DutyEnum> { DutyEnum.Build, DutyEnum.Judge } });
            AssertTrue(preview.Allowed, String.Join("; ", preview.Refusals.Select(r => r.Message)));
            AssertTrue(preview.Classes.SequenceEqual(new[] { RetuneClassEnum.Duties }), "duties");
            AssertEqual("Duties", preview.Changes.Single().Field);
            AssertEqual(worker.CurrentRevisionId, (await fx.Db.Employees.ReadAsync(worker.Id))!.CurrentRevisionId, "no revision written");
        }

        private static async Task AgentReachAsync(EmployeeFixture fx)
        {
            RetuneService retunes = Retunes(fx);
            Employee lead = await fx.HireAsync(fx.AdminA, "Lead");
            Employee outsider = await fx.HireAsync(fx.AdminA, "Outsider");
            AuthContext agent = AgentOf(fx, lead);
            RetunePreview self = await retunes.PreviewAsync(agent, lead.Id, new RetuneRequest { Instructions = "Me.", Evidence = new List<string> { "msn_x" } });
            AssertTrue(self.Refusals.Any(r => r.Code == "Forbidden"), "never itself");
            RetunePreview outside = await retunes.PreviewAsync(agent, outsider.Id, new RetuneRequest { Instructions = "You.", Evidence = new List<string> { "msn_x" } });
            AssertTrue(outside.Refusals.Any(r => r.Code == "Forbidden"), "never outside its team");
            AssertEqual(RetuneEffectEnum.Refused, outside.Effect);
        }

        private static async Task SelfInitiatedNeedsEvidenceAsync(EmployeeFixture fx)
        {
            RetuneService retunes = Retunes(fx);
            Employee lead = await fx.HireAsync(fx.AdminA, "Lead");
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A", lead);
            Employee other = await fx.HireAsync(fx.AdminA, "Other");
            AuthContext agent = AgentOf(fx, lead);
            await AssertCodeAsync(() => retunes.RetuneAsync(agent, worker.Id, new RetuneRequest { Instructions = "Better." }), "EvidenceRequired");
            Mission othersMission = await MissionAsync(fx, other, MissionStatusEnum.Failed);
            RetunePreview preview = await retunes.PreviewAsync(agent, worker.Id, new RetuneRequest { Instructions = "Better.", Evidence = new List<string> { othersMission.Id, "msn_missing" } });
            AssertEqual(EmployeeRevisionOriginEnum.SelfInitiated, preview.Origin);
            AssertEqual(2, preview.Refusals.Count(r => r.Code == "EvidenceRequired"), "both cited records are refused");
            AssertTrue(preview.Evidence.Any(e => e.Id == othersMission.Id && e.Found && !e.ConcernsEmployee), "found, about someone else");
        }

        private static async Task EvidenceGuardAsync(EmployeeFixture fx)
        {
            RetuneService retunes = Retunes(fx);
            Employee lead = await fx.HireAsync(fx.AdminA, "Lead");
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A", lead);
            Mission failed = await MissionAsync(fx, worker, MissionStatusEnum.Failed);
            RetuneRequest request = new RetuneRequest { Instructions = "Read the brief twice.", Evidence = new List<string> { failed.Id } };
            await AssertCodeAsync(() => retunes.RetuneAsync(AgentOf(fx, lead), worker.Id, request), "GuardTripped");
            for (int i = 0; i < 9; i++) await MissionAsync(fx, worker, MissionStatusEnum.Complete);
            RetuneResult result = await retunes.RetuneAsync(AgentOf(fx, lead), worker.Id, request);
            AssertEqual(EmployeeRevisionOriginEnum.SelfInitiated, result.Revision!.Origin, "ten finished missions are enough");
            AssertEqual(lead.Id, result.Revision.AuthorEmployeeId);
            ArmadaEvent? recorded = (await fx.Db.Events.EnumerateByEntityAsync(EmployeeFixture.TenantA, "employee", worker.Id)).FirstOrDefault(e => e.EventType == "employee.retuned");
            AssertNotNull(recorded, "the retune is an event");
            AssertEqual(lead.Id, recorded.EmployeeId, "attributed to the employee that retuned");
            AssertEqual(result.Revision.Id, recorded.RevisionId, "with the revision it wrote");
            AssertEqual(lead.Id, recorded.ExecutiveId, "under the root of the tree");
            AssertEqual(WorkTriggerKindEnum.Employee, recorded.TriggerKind, "an employee's act");
        }

        private static async Task IntervalAndOscillationAsync(EmployeeFixture fx)
        {
            ArmadaSettings settings = new ArmadaSettings();
            settings.Guards.RetuneEvidence.Enabled = false;
            RetuneService retunes = new RetuneService(fx.Db, fx.Employees, settings);
            Employee lead = await fx.HireAsync(fx.AdminA, "Lead");
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A", lead);
            Mission failed = await MissionAsync(fx, worker, MissionStatusEnum.Failed);
            List<string> evidence = new List<string> { failed.Id };
            await retunes.RetuneAsync(AgentOf(fx, lead), worker.Id, new RetuneRequest { Duties = new List<DutyEnum> { DutyEnum.Judge }, Evidence = evidence });
            GuardTrippedException interval = await CatchAsync<GuardTrippedException>(() => retunes.RetuneAsync(AgentOf(fx, lead), worker.Id, new RetuneRequest { Duties = new List<DutyEnum> { DutyEnum.Lint }, Evidence = evidence }));
            AssertEqual(GuardEnum.RetuneInterval, interval.Guard);

            settings.Guards.RetuneInterval.Enabled = false;
            RetunePreview back = await retunes.PreviewAsync(AgentOf(fx, lead), worker.Id, new RetuneRequest { Duties = worker.Duties.ToList(), Evidence = evidence });
            AssertEqual(1, back.MatchesRevision, "it brings back revision 1");
            AssertTrue(back.NeedsApproval, "a person decides");
            AssertEqual(RetuneEffectEnum.BecomesRequest, back.Effect);
            GuardTrippedException oscillation = await CatchAsync<GuardTrippedException>(() => retunes.RetuneAsync(AgentOf(fx, lead), worker.Id, new RetuneRequest { Duties = worker.Duties.ToList(), Evidence = evidence }));
            AssertEqual(GuardEnum.RetuneOscillation, oscillation.Guard);
            RetuneResult person = await retunes.RetuneAsync(fx.AdminA, worker.Id, new RetuneRequest { Duties = worker.Duties.ToList() });
            AssertEqual(EmployeeRevisionOriginEnum.Person, person.Revision!.Origin, "a person may go back");
        }

        private static async Task PersonDirectedAsync(EmployeeFixture fx)
        {
            RetuneService retunes = Retunes(fx);
            Employee lead = await fx.HireAsync(fx.AdminA, "Lead");
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A", lead);
            Conversation conversation = await fx.Db.Conversations.CreateAsync(new Conversation { TenantId = EmployeeFixture.TenantA, UserId = fx.AdminA.UserId, EmployeeId = lead.Id, Title = "Tune" });
            await fx.Db.ConversationMessages.CreateAsync(new ConversationMessage
            {
                TenantId = EmployeeFixture.TenantA, ConversationId = conversation.Id, Role = ConversationMessageRoleEnum.Assistant, ContentText = "This is the change I would make."
            }, false);
            ConversationMessage accepted = await fx.Db.ConversationMessages.CreateAsync(new ConversationMessage
            {
                TenantId = EmployeeFixture.TenantA, ConversationId = conversation.Id, Role = ConversationMessageRoleEnum.User, ContentText = "Yes, make that change."
            }, false);
            AuthContext agent = AgentOf(fx, lead);
            agent.ConversationId = conversation.Id;
            RetunePreview shown = await retunes.PreviewAsync(agent, worker.Id, new RetuneRequest { Instructions = "Ask before deleting files." });
            AssertContains("confirmationMessageId", shown.Explanation, "the preview says how a change a person asked for goes on");
            RetuneResult result = await retunes.RetuneAsync(agent, worker.Id, new RetuneRequest { Instructions = "Ask before deleting files.", ConfirmationMessageId = accepted.Id });
            AssertEqual(EmployeeRevisionOriginEnum.PersonDirected, result.Revision!.Origin);
            RetunePreview forged = await retunes.PreviewAsync(agent, worker.Id, new RetuneRequest { Instructions = "Something else.", ConfirmationMessageId = "amg_forged" });
            AssertTrue(forged.Refusals.Any(r => r.Code == "EvidenceRequired"), "a message that is not a person's is refused");
        }

        private static async Task LocksAsync(EmployeeFixture fx)
        {
            RetuneService retunes = Retunes(fx);
            Employee lead = await fx.HireAsync(fx.AdminA, "Lead");
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A", lead);
            await CatchAsync<PersonOnlyException>(() => retunes.LockAsync(fx.AdminA, worker.Id, new EmployeeLockRequest { Fields = new List<string> { "Duties" } }));
            await CatchAsync<PersonOnlyException>(() => retunes.LockAsync(AgentOf(fx, lead), worker.Id, new EmployeeLockRequest()));
            EmployeeLocks locks = await retunes.LockAsync(PersonOf(fx.AdminA), worker.Id, new EmployeeLockRequest { Fields = new List<string> { "Duties" }, Reason = "Fixed by hand." });
            AssertEqual("Duties", locks.Locks.Single().Field);
            await AssertCodeAsync(() => retunes.RetuneAsync(fx.AdminA, worker.Id, new RetuneRequest { Duties = new List<DutyEnum> { DutyEnum.Lint } }), "Locked");
            RetuneResult other = await retunes.RetuneAsync(fx.AdminA, worker.Id, new RetuneRequest { Instructions = "Unlocked field." });
            AssertNotNull(other.Revision, "another field is free");
            await retunes.LockAsync(PersonOf(fx.AdminA), worker.Id, new EmployeeLockRequest());
            await AssertCodeAsync(() => retunes.RetuneAsync(fx.AdminA, worker.Id, new RetuneRequest { Instructions = "Again." }), "Locked");
            EmployeeLocks cleared = await retunes.UnlockAsync(PersonOf(fx.AdminA), worker.Id, null);
            AssertEqual(0, cleared.Locks.Count);
            await AssertCodeAsync(() => retunes.LockAsync(PersonOf(fx.AdminA), worker.Id, new EmployeeLockRequest { Fields = new List<string> { "Name" } }), "InvalidRequest");
        }

        private static async Task AuthorityLimitsAsync(EmployeeFixture fx)
        {
            ArmadaSettings settings = new ArmadaSettings();
            settings.Guards.RetuneEvidence.Enabled = false;
            settings.Guards.RetuneInterval.Enabled = false;
            RetuneService retunes = new RetuneService(fx.Db, fx.Employees, settings) { Trials = new TrialService(fx.Db, fx.Employees, settings) };
            Employee lead = await fx.HireAsync(fx.AdminA, "Lead");
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A", lead);
            Employee helper = await fx.HireAsync(fx.AdminA, "Helper", lead);
            Mission workerMission = await MissionAsync(fx, worker, MissionStatusEnum.Failed);
            Mission helperMission = await MissionAsync(fx, helper, MissionStatusEnum.Failed);
            AuthorityItem item = await fx.Db.AuthorityItems.CreateAsync(new AuthorityItem
            {
                TenantId = EmployeeFixture.TenantA, EmployeeId = lead.Id, Kind = AuthorityKindEnum.Retune, GrantedByUserId = fx.AdminA.UserId, TrialRequired = true,
                Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Subtree, lead.Id) }
            });
            RetunePreview direct = await retunes.PreviewAsync(AgentOf(fx, lead), worker.Id, new RetuneRequest { Instructions = "Direct.", Evidence = new List<string> { workerMission.Id } });
            AssertTrue(direct.Refusals.Any(r => r.Code == "TrialRequired"), "TrialRequired refuses a direct retune");
            RetunePreview tried = await retunes.PreviewAsync(AgentOf(fx, lead), worker.Id, new RetuneRequest { Instructions = "Tried.", Evidence = new List<string> { workerMission.Id }, Trial = new RetuneTrialOptions() });
            AssertFalse(tried.Refusals.Any(r => r.Code == "TrialRequired"), "a trial satisfies it");

            await fx.Db.AuthorityItems.RevokeAsync(EmployeeFixture.TenantA, item.Id, fx.AdminA.UserId, DateTime.UtcNow);
            await fx.Db.AuthorityItems.CreateAsync(new AuthorityItem
            {
                TenantId = EmployeeFixture.TenantA, EmployeeId = lead.Id, Kind = AuthorityKindEnum.Retune, GrantedByUserId = fx.AdminA.UserId, RetuneLimit = 1, RetunePeriodHours = 24,
                Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Subtree, lead.Id) }
            });
            await retunes.RetuneAsync(AgentOf(fx, lead), worker.Id, new RetuneRequest { Instructions = "First.", Evidence = new List<string> { workerMission.Id } });
            await AssertCodeAsync(() => retunes.RetuneAsync(AgentOf(fx, lead), helper.Id, new RetuneRequest { Instructions = "Second.", Evidence = new List<string> { helperMission.Id } }), "RetuneLimitReached");
        }

        private static async Task VesselOverrideAsync(EmployeeFixture fx)
        {
            RetuneService retunes = Retunes(fx);
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A");
            Fleet fleet = await fx.Db.Fleets.CreateAsync(new Fleet("retune-fleet") { TenantId = EmployeeFixture.TenantA, UserId = fx.AdminA.UserId });
            Vessel vessel = await fx.Db.Vessels.CreateAsync(new Vessel("retune-vessel", "https://example.com/r.git") { TenantId = EmployeeFixture.TenantA, UserId = fx.AdminA.UserId, FleetId = fleet.Id });
            RetuneResult result = await retunes.RetuneAsync(fx.AdminA, worker.Id, new RetuneRequest { AdditionalInstructions = "Use pnpm here.", VesselId = vessel.Id });
            AssertEqual(RetuneEffectEnum.WritesProjectOverride, result.Preview.Effect);
            AssertNotNull(result.ProjectProfile, "a profile holds the override");
            AssertNull(result.Revision, "no revision of the employee");
            AssertEqual(worker.CurrentRevisionId, (await fx.Db.Employees.ReadAsync(worker.Id))!.CurrentRevisionId);
        }

        private static RetuneService Retunes(EmployeeFixture fx)
        {
            return new RetuneService(fx.Db, fx.Employees, new ArmadaSettings());
        }

        private static async Task<Mission> MissionAsync(EmployeeFixture fx, Employee employee, MissionStatusEnum status)
        {
            Mission mission = new Mission("Work of " + employee.Name, "Do it.") { TenantId = EmployeeFixture.TenantA, UserId = fx.AdminA.UserId, EmployeeId = employee.Id, Status = status };
            return await fx.Db.Missions.CreateAsync(mission);
        }

        private static AuthContext AgentOf(EmployeeFixture fx, Employee employee)
        {
            return new AuthContext { IsAuthenticated = true, TenantId = EmployeeFixture.TenantA, UserId = fx.AdminA.UserId, IsTenantAdmin = true, EmployeeId = employee.Id, RunTokenId = "rtk_test" };
        }

        private static AuthContext PersonOf(AuthContext caller)
        {
            return new AuthContext { IsAuthenticated = true, TenantId = caller.TenantId, UserId = caller.UserId, IsTenantAdmin = caller.IsTenantAdmin, AuthMethod = "Session", CredentialKind = CredentialKindEnum.Session, ElevatedUntilUtc = DateTime.UtcNow.AddMinutes(10) };
        }

        private static async Task AssertCodeAsync(Func<Task> act, string code)
        {
            try
            {
                await act();
            }
            catch (Exception ex) when (ex is not AssertionException)
            {
                string actual = ex is OrganizationRefusedException refused ? refused.Code
                    : ex is GuardTrippedException ? GuardTrippedException.ErrorCode
                    : ex is ArgumentException ? "InvalidRequest" : ex.GetType().Name;
                AssertEqual(code, actual, ex.Message);
                return;
            }

            throw new AssertionException("expected the refusal " + code);
        }

        private static async Task<T> CatchAsync<T>(Func<Task> act) where T : Exception
        {
            try
            {
                await act();
            }
            catch (T ex)
            {
                return ex;
            }

            throw new AssertionException("expected " + typeof(T).Name);
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<EmployeeFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using EmployeeFixture fixture = await EmployeeFixture.CreateAsync();
                await body(fixture);
            }, tags: new List<string> { tag, TestTags.Database });
        }
    }
}
