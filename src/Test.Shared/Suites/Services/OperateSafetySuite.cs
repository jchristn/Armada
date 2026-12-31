namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What an Operate stage must not do twice, what its result must say, which captains may take it, and what a person's
    /// choices about the DevOps Engineer survive. Each negative case runs the same steps with a Build stage first, so it shows
    /// that the steps do start a stage again where that is allowed.
    /// </summary>
    public sealed class OperateSafetySuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.OperateSafety";

        private const string _Unlaunched = "unlaunched";
        private const string _Intent = "intent";
        private const string _Running = "running";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("duty_values_and_json", "Operate is the last duty and moves no other; it is read and written by name, and a captain's allowed duties read as omitted, null, empty or named", TestTags.Positive, (db, token) => { DutyJson(); return Task.CompletedTask; }),
                Case("submission_sections", "armada_submit_result refuses an Operate result that lacks any one of its four sections and takes a complete one with no version or notes", TestTags.Negative, SubmissionAsync),
                Case("restart_operate_unlaunched", "An Admiral restart puts an Operate stage whose captain never launched back in the queue", TestTags.Positive, (db, token) => RestartAsync(db, DutyEnum.Operate, _Unlaunched, token)),
                Case("restart_operate_launch_intent", "An Admiral restart fails an Operate stage whose agent may have started, though no process was recorded", TestTags.Negative, (db, token) => RestartAsync(db, DutyEnum.Operate, _Intent, token)),
                Case("restart_operate_running", "An Admiral restart fails an Operate stage that was running, and launches nothing", TestTags.Negative, (db, token) => RestartAsync(db, DutyEnum.Operate, _Running, token)),
                Case("restart_build_running", "The same restart launches a running Build stage again", TestTags.Positive, (db, token) => RestartAsync(db, DutyEnum.Build, _Running, token)),
                Case("orphaned_operate_is_not_requeued", "A stage whose process is gone while its captain moved on goes back to the queue as Build work and fails as Operate work", TestTags.Negative, OrphanAsync),
                Case("orphaned_operate_launch_intent", "An orphaned Operate launch intent is not proof that no command ran", TestTags.Negative, OrphanIntentAsync),
                Case("operate_launch_error_after_effect", "An Operate launch callback that changes something and then throws must not return the mission to the queue", TestTags.Negative, LaunchAfterEffectAsync),
                Case("operate_launch_canceled_after_effect", "An Operate launch that is canceled after its agent may have started fails and is not requeued", TestTags.Negative, (db, token) => LaunchFailureAsync(db, DutyEnum.Operate, new OperationCanceledException("The Admiral is stopping."), false, true, MissionStatusEnum.Failed, token)),
                Case("operate_launch_shutdown_after_effect", "The same holds when the caller's own token is canceled: the cancellation goes on to the caller", TestTags.Negative, (db, token) => LaunchShutdownAsync(db, false, token)),
                Case("operate_launch_shutdown_proven_unstarted", "A shutdown that provably came before the agent started gives the Operate mission back to the queue", TestTags.Positive, (db, token) => LaunchShutdownAsync(db, true, token)),
                Case("orphan_sweep_leaves_a_launch_in_flight", "The orphan sweep does not fail an Operate stage that this Admiral is still launching: the launch decides", TestTags.Negative, OrphanInFlightAsync),
                Case("operate_launch_proven_unstarted", "An Operate launch that provably started no agent goes back to the queue", TestTags.Positive, (db, token) => LaunchFailureAsync(db, DutyEnum.Operate, new IOException("no process"), true, true, MissionStatusEnum.Pending, token)),
                Case("operate_launch_admission_refused", "An Operate mission whose admission is refused before the launcher is called goes back to the queue", TestTags.Positive, (db, token) => LaunchFailureAsync(db, DutyEnum.Operate, new IOException("not reached"), false, false, MissionStatusEnum.Pending, token)),
                Case("build_launch_error_requeues", "The same unproven launch failure sends Build work back to the queue", TestTags.Positive, (db, token) => LaunchFailureAsync(db, DutyEnum.Build, new IOException("lost answer"), false, true, MissionStatusEnum.Pending, token)),
                Case("no_tier_up", "A stronger captain takes up failed Build work and never failed Operate work", TestTags.Negative, TierUpAsync),
                Case("allowed_duties_block_with_a_reason", "An Operate mission that no captain may take names the duty as the reason; Operate on the list, or no list, lets a captain take it", TestTags.Negative, AllowedDutiesAsync),
                new TestCaseDescriptor(SuiteId, "removed_or_edited_stays", "A DevOps Engineer that was retired or lost its duty is not made again, one that a person edited keeps the edit, and its edited template stays", async token => await ChoicesAsync(token), tags: new List<string> { TestTags.Negative, TestTags.Database })
            };
            return new TestSuiteDescriptor(SuiteId, "Operate stages: once, reported, and by choice", cases);
        }

        private static void DutyJson()
        {
            DutyEnum[] all = Enum.GetValues<DutyEnum>();
            AssertEqual(DutyEnum.Operate, all[all.Length - 1], "the last value");
            AssertEqual((int)DutyEnum.Release + 1, (int)DutyEnum.Operate, "right after Release");
            AssertEqual("General,Plan,Specify,Build,Test,Lint,ReviewUsability,Judge,Record,Manage,Converse,Research,Triage,Release,Operate",
                String.Join(",", all.OrderBy(d => (int)d)), "no earlier value moved");

            AssertEqual("\"Operate\"", JsonSerializer.Serialize(DutyEnum.Operate), "written by name");
            AssertEqual(DutyEnum.Operate, JsonSerializer.Deserialize<Mission>("{\"Title\":\"t\",\"Duty\":\"Operate\"}")!.Duty, "read by name");
            AssertNull(JsonSerializer.Deserialize<Mission>("{\"Title\":\"t\"}")!.Duty, "omitted");
            AssertNull(JsonSerializer.Deserialize<Mission>("{\"Title\":\"t\",\"Duty\":null}")!.Duty, "null");
            foreach (string wrong in new[] { "", "   ", "Operation" })
                AssertThrows<JsonException>(() => JsonSerializer.Deserialize<Mission>("{\"Title\":\"t\",\"Duty\":\"" + wrong + "\"}"), "'" + wrong + "' is no duty");

            foreach (string open in new[] { "{\"Name\":\"c\"}", "{\"Name\":\"c\",\"AllowedDuties\":null}", "{\"Name\":\"c\",\"AllowedDuties\":[]}", "{\"Name\":\"c\",\"AllowedDuties\":[\"Operate\"]}" })
                AssertTrue(DutyResolver.Allows(JsonSerializer.Deserialize<Captain>(open)!, DutyEnum.Operate), open);
            Captain limited = JsonSerializer.Deserialize<Captain>("{\"Name\":\"c\",\"AllowedDuties\":[\"Build\",\"Release\"]}")!;
            AssertFalse(DutyResolver.Allows(limited, DutyEnum.Operate), "a list without it, also one that has Release");
        }

        private static async Task SubmissionAsync(DatabaseDriver db, CancellationToken token)
        {
            string[] headings = { "Commands Run", "Outcome", "Verification", "Residual Risks" };
            Mission mission = await db.Missions.CreateAsync(new Mission("Push", "Push the images.")
            {
                Duty = DutyEnum.Operate, Status = MissionStatusEnum.InProgress, StartedUtc = DateTime.UtcNow, TenantId = Constants.DefaultTenantId
            }, token);
            StageSubmissionService service = new StageSubmissionService(db, LocalLogging.Create());
            foreach (string left in headings)
            {
                StageSubmitResult refused = await service.SubmitAsync(mission, StageSubmissionKindEnum.Result, ResultJson(headings.Where(h => h != left)), StageSubmissionSourceEnum.Mcp);
                AssertFalse(refused.Accepted, "without " + left);
                AssertContains(left, String.Join("; ", refused.Errors), "the error names the section");
            }

            AssertEqual(0, (await db.StageSubmissions.EnumerateByMissionAsync(mission.Id, token)).Count, "a refused result is not stored");
            StageSubmitResult accepted = await service.SubmitAsync(mission, StageSubmissionKindEnum.Result, ResultJson(headings), StageSubmissionSourceEnum.Mcp);
            AssertTrue(accepted.Accepted, String.Join("; ", accepted.Errors));
        }

        private static async Task RestartAsync(DatabaseDriver db, DutyEnum duty, string state, CancellationToken token)
        {
            StallTestFixture fixture = await StallTestFixture.CreateAsync(db, Settings(), DateTime.UtcNow);
            int gone = 2000000007;
            Mission mission = fixture.Mission;
            mission.Duty = duty;
            mission.Status = state == _Running ? MissionStatusEnum.InProgress : MissionStatusEnum.Assigned;
            mission.ProcessId = state == _Running ? gone : null;
            mission.StartedUtc = state == _Running ? DateTime.UtcNow.AddMinutes(-2) : null;
            mission.LaunchIntentUtc = state == _Intent ? DateTime.UtcNow.AddMinutes(-2) : null;
            await db.Missions.UpdateAsync(mission, token);
            Captain captain = (await db.Captains.ReadAsync(fixture.Captain.Id, token))!;
            captain.Assignment = mission;
            captain.ProcessId = mission.ProcessId;
            await CaptainAssignmentFixture.UpdateAsync(db, captain);
            fixture.Processes.Tracked = pid => pid == 4242; // The agent the fixture launches lives; the one before the restart is gone.

            await fixture.Admiral.CleanupStaleCaptainsAsync(token);
            await fixture.Admiral.CleanupStaleCaptainsAsync(token);

            Mission after = (await db.Missions.ReadAsync(mission.Id, token))!;
            if (state == _Unlaunched)
            {
                AssertEqual(MissionStatusEnum.Pending, after.Status, "no command ran");
                AssertEqual(0, after.RedispatchAttempts, "nothing is spent");
                AssertNull(after.CaptainId, "any captain may take it");
                return;
            }

            if (duty == DutyEnum.Build)
            {
                AssertEqual(1, fixture.Launched.Count, "the restart does launch a stage again");
                AssertNotEqual(MissionStatusEnum.Failed, after.Status);
                return;
            }

            AssertEqual(MissionStatusEnum.Failed, after.Status, state);
            AssertContains("never started again on its own", after.FailureReason ?? "", state);
            AssertEqual(0, fixture.Launched.Count, "nothing is launched");
            AssertEqual(0, after.RedispatchAttempts, "no allowance is spent");
        }

        private static async Task OrphanAsync(DatabaseDriver db, CancellationToken token)
        {
            foreach (DutyEnum duty in new[] { DutyEnum.Build, DutyEnum.Operate })
            {
                StallTestFixture fixture = await StallTestFixture.CreateAsync(db, Settings(), DateTime.UtcNow);
                Mission orphan = await db.Missions.CreateAsync(new Mission("Orphan " + duty)
                {
                    VesselId = fixture.Mission.VesselId, CaptainId = fixture.Captain.Id, Duty = duty, Status = MissionStatusEnum.InProgress,
                    ProcessId = 2000000009, StartedUtc = DateTime.UtcNow.AddMinutes(-10)
                }, token);

                await fixture.Admiral.Recovery.RecoverOrphanedMissionAsync(orphan, token);

                Mission after = (await db.Missions.ReadAsync(orphan.Id, token))!;
                if (duty == DutyEnum.Build)
                {
                    AssertEqual(MissionStatusEnum.Pending, after.Status, "the sweep saw the orphan");
                    continue;
                }

                AssertEqual(MissionStatusEnum.Failed, after.Status, "an operation is not repeated");
                AssertContains("never started again on its own", after.FailureReason ?? "");
            }
        }

        private static async Task OrphanIntentAsync(DatabaseDriver db, CancellationToken token)
        {
            StallTestFixture fixture = await StallTestFixture.CreateAsync(db, Settings(), DateTime.UtcNow);
            Mission orphan = await db.Missions.CreateAsync(new Mission("Orphaned operations launch")
            {
                VesselId = fixture.Mission.VesselId, CaptainId = fixture.Captain.Id, Duty = DutyEnum.Operate,
                Status = MissionStatusEnum.Assigned, LaunchIntentUtc = DateTime.UtcNow.AddMinutes(-10)
            }, token);
            Mission unlaunched = await db.Missions.CreateAsync(new Mission("Orphan that never launched")
            {
                VesselId = fixture.Mission.VesselId, CaptainId = fixture.Captain.Id, Duty = DutyEnum.Operate, Status = MissionStatusEnum.Assigned
            }, token);
            // CreateAsync stamps LastUpdateUtc. Let the real grace period expire before reading the stored orphan.
            await Task.Delay(AdmiralService.AssignedOrphanRecoveryGracePeriod + TimeSpan.FromMilliseconds(100), token);
            Mission saved = (await db.Missions.ReadAsync(orphan.Id, token))!;
            AssertNotNull(saved.LaunchIntentUtc, "the uncertainty survives storage");
            AssertNull(saved.ProcessId);
            AssertNull(saved.StartedUtc);
            AssertFalse((await db.Captains.ReadAsync(fixture.Captain.Id, token))!.HoldsMission(saved.Id));

            await fixture.Admiral.Recovery.RecoverOrphanedMissionAsync(saved, token);

            Mission after = (await db.Missions.ReadAsync(saved.Id, token))!;
            AssertEqual(MissionStatusEnum.Failed, after.Status, "a recorded launch intent must wait for a person");
            AssertContains("never started again on its own", after.FailureReason ?? "");

            await fixture.Admiral.Recovery.RecoverOrphanedMissionAsync((await db.Missions.ReadAsync(unlaunched.Id, token))!, token);
            AssertEqual(MissionStatusEnum.Pending, (await db.Missions.ReadAsync(unlaunched.Id, token))!.Status, "without a launch intent no command ran");
        }

        private static async Task LaunchAfterEffectAsync(DatabaseDriver db, CancellationToken token)
        {
            OperateLaunchRig rig = await OperateLaunchRig.CreateAsync(db, Settings(), DutyEnum.Operate, token);
            Mission mission = rig.Mission;
            ArmadaSettings settings = rig.Settings;
            string effect = Path.Combine(settings.LogDirectory, "operation-took-effect.txt");
            int launches = 0;
            rig.Captains.OnLaunchAgent = async (captain, assigned, dock) =>
            {
                Mission launching = (await db.Missions.ReadAsync(assigned.Id, token))!;
                AssertNotNull(launching.LaunchIntentUtc, "fault injection reached the real launch boundary");
                launches++;
                await File.WriteAllTextAsync(effect, "The operation ran before launch bookkeeping failed.", token);
                throw new IOException("Injected failure after the operation took effect.");
            };

            AssertFalse(await rig.Missions.TryAssignAsync(mission, rig.Vessel, token));
            AssertEqual(1, launches, "the launch callback ran");
            AssertTrue(File.Exists(effect), "the simulated external effect survives the failed launch");
            Mission after = (await db.Missions.ReadAsync(mission.Id, token))!;
            AssertEqual(MissionStatusEnum.Failed, after.Status, "an ambiguous launch failure must wait for a person");
            AssertNotNull(after.LaunchIntentUtc, "the record that an agent may have started stays");
            AssertContains("never started again on its own", after.FailureReason ?? "");
            AssertContains("Injected failure", after.FailureReason ?? "", "the reason keeps the cause");
            AssertFalse((await db.Captains.ReadAsync(rig.Captain.Id, token))!.HoldsMission(after.Id), "the captain is free again");
            MissionReviewService.ResetForRestart(after, null);
            AssertNull(after.LaunchIntentUtc, "a restart by a person begins without the old intent");
        }

        private static async Task LaunchFailureAsync(DatabaseDriver db, DutyEnum duty, Exception failure, bool provenUnstarted, bool admitted, MissionStatusEnum expected, CancellationToken token)
        {
            OperateLaunchRig rig = await OperateLaunchRig.CreateAsync(db, Settings(), duty, token);
            if (!admitted)
            {
                // The admission receipt is asked for only for work of a tenant. This mission has none, so it is refused.
                rig.Mission.TenantId = Constants.DefaultTenantId;
                await db.Missions.UpdateAsync(rig.Mission, token);
            }
            int launches = 0;
            rig.Captains.OnLaunchAgent = (captain, assigned, dock) =>
            {
                launches++;
                if (provenUnstarted) LaunchEvidence.MarkNotStarted(failure);
                throw failure;
            };

            AssertFalse(await rig.Missions.TryAssignAsync(rig.Mission, rig.Vessel, token));
            AssertEqual(admitted ? 1 : 0, launches, "launcher calls");
            Mission after = (await db.Missions.ReadAsync(rig.Mission.Id, token))!;
            AssertEqual(expected, after.Status, after.FailureReason);
            if (expected == MissionStatusEnum.Pending) AssertNull(after.LaunchIntentUtc, "nothing is left of the launch");
            else AssertNotNull(after.LaunchIntentUtc);
        }

        private static async Task LaunchShutdownAsync(DatabaseDriver db, bool provenUnstarted, CancellationToken token)
        {
            OperateLaunchRig rig = await OperateLaunchRig.CreateAsync(db, Settings(), DutyEnum.Operate, token);
            using CancellationTokenSource stopping = CancellationTokenSource.CreateLinkedTokenSource(token);
            rig.Captains.OnLaunchAgent = (captain, assigned, dock) =>
            {
                stopping.Cancel();
                OperationCanceledException canceled = new OperationCanceledException(stopping.Token);
                if (provenUnstarted) LaunchEvidence.MarkNotStarted(canceled);
                throw canceled;
            };

            await AssertThrowsAsync<OperationCanceledException>(() => rig.Missions.TryAssignAsync(rig.Mission, rig.Vessel, stopping.Token), "the caller learns of the cancellation");
            Mission after = (await db.Missions.ReadAsync(rig.Mission.Id, token))!;
            AssertEqual(provenUnstarted ? MissionStatusEnum.Pending : MissionStatusEnum.Failed, after.Status, after.FailureReason);
            AssertEqual(!provenUnstarted, after.LaunchIntentUtc.HasValue, "the intent stays only when an agent may have started");
        }

        private static async Task OrphanInFlightAsync(DatabaseDriver db, CancellationToken token)
        {
            OperateLaunchRig rig = await OperateLaunchRig.CreateAsync(db, Settings(), DutyEnum.Operate, token);
            LoggingModule logging = LocalLogging.Create();
            AdmiralService admiral = new AdmiralService(logging, db, rig.Settings, rig.Captains, rig.Missions, new VoyageService(logging, db),
                new DockService(logging, db, rig.Settings, new StubGitService()));
            MissionStatusEnum? duringSweep = null;
            rig.Captains.OnLaunchAgent = async (captain, assigned, dock) =>
            {
                // The captain row lost the mission while the launch still runs, and the grace period is over.
                await db.Captains.TryReleaseFromMissionAsync(rig.Captain.Id, assigned.Id, token);
                Mission seen = (await db.Missions.ReadAsync(assigned.Id, token))!;
                AssertNotNull(seen.LaunchIntentUtc, "the sweep meets a recorded launch intent");
                AssertFalse((await db.Captains.ReadAsync(rig.Captain.Id, token))!.HoldsMission(seen.Id), "the sweep meets an orphan");
                AssertTrue(rig.Missions.IsLaunchInFlight(seen.Id));
                seen.LastUpdateUtc = DateTime.UtcNow - AdmiralService.AssignedOrphanRecoveryGracePeriod - TimeSpan.FromMinutes(1);

                await admiral.Recovery.RecoverOrphanedMissionAsync(seen, token);

                duringSweep = (await db.Missions.ReadAsync(assigned.Id, token))!.Status;
                IOException failure = new IOException("no process");
                LaunchEvidence.MarkNotStarted(failure);
                throw failure;
            };

            AssertFalse(await rig.Missions.TryAssignAsync(rig.Mission, rig.Vessel, token));
            AssertEqual(MissionStatusEnum.Assigned, duringSweep, "the sweep left the launch alone");
            AssertEqual(MissionStatusEnum.Pending, (await db.Missions.ReadAsync(rig.Mission.Id, token))!.Status, "the launch proved that nothing ran");
        }

        private static async Task TierUpAsync(DatabaseDriver db, CancellationToken token)
        {
            foreach (string name in new[] { "Worker", BuiltInEmployeeNames.DevOpsEngineer })
            {
                await db.Employees.CreateAsync(new Employee(name, "employee.worker")
                {
                    Ladder = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Model = "qwen3.8" }, new EmployeeCaptainPriority { Model = "gpt-6.1" } }
                }, token);
            }

            Captain weak = await CaptainAssignmentFixture.CreateAsync(db, new Captain("weak", AgentRuntimeEnum.ClaudeCode) { Model = "qwen3.8", State = CaptainStateEnum.Idle });
            Captain strong = await CaptainAssignmentFixture.CreateAsync(db, new Captain("strong", AgentRuntimeEnum.ClaudeCode) { Model = "gpt-6.1", State = CaptainStateEnum.Idle });
            MissionService missions = Missions(db, Settings());
            AssertEqual(strong.Id, (await missions.ChooseTierUpAsync(new Mission("Build", "x") { EmployeeName = "Worker", Duty = DutyEnum.Build }, weak.Id, token))?.Captain.Id, "a stronger captain is free");
            AssertNull(await missions.ChooseTierUpAsync(new Mission("Push", "x") { EmployeeName = BuiltInEmployeeNames.DevOpsEngineer, Duty = DutyEnum.Operate }, weak.Id, token), "by employee and duty");
            AssertNull(await missions.ChooseTierUpAsync(new Mission("Push", "x") { EmployeeName = "Worker", Duty = DutyEnum.Operate }, weak.Id, token), "the duty decides, not the name");
        }

        private static async Task AllowedDutiesAsync(DatabaseDriver db, CancellationToken token)
        {
            Vessel vessel = await db.Vessels.CreateAsync(new Vessel("operate-vessel", "https://github.com/test/repo.git"), token);
            Mission mission = await db.Missions.CreateAsync(new Mission("Push", "Push the images.") { VesselId = vessel.Id, Duty = DutyEnum.Operate, Status = MissionStatusEnum.Pending }, token);
            Captain captain = await CaptainAssignmentFixture.CreateAsync(db, new Captain("limited") { State = CaptainStateEnum.Idle, AllowedDuties = new List<DutyEnum> { DutyEnum.Build, DutyEnum.Release } });
            MissionService missions = Missions(db, Settings());

            MissionAssignmentBlocker? blocker = await missions.GetAssignmentBlockerAsync(mission);
            AssertEqual(MissionAssignmentBlockerReasonEnum.NoEligibleCaptain, blocker!.Reason, "it does not wait without a word");
            AssertContains("duty not allowed", blocker.Captains.Single().Detail ?? "");

            foreach (List<DutyEnum> allowed in new[] { new List<DutyEnum> { DutyEnum.Operate }, new List<DutyEnum>() })
            {
                captain = (await db.Captains.ReadAsync(captain.Id, token))!;
                captain.AllowedDuties = allowed;
                await db.Captains.UpdateAsync(captain, token);
                AssertEqual(allowed.Count, (await db.Captains.ReadAsync(captain.Id, token))!.AllowedDuties.Count, "the list is stored");
                blocker = await missions.GetAssignmentBlockerAsync(mission);
                AssertFalse(blocker?.Reason == MissionAssignmentBlockerReasonEnum.NoEligibleCaptain, allowed.Count + " allowed duties: " + blocker?.Reason);
            }
        }

        private static async Task ChoicesAsync(CancellationToken token)
        {
            using EmployeeFixture fixture = await EmployeeFixture.CreateAsync();
            PromptTemplateService templates = new PromptTemplateService(fixture.Db, LocalLogging.Create());
            await templates.SeedDefaultsAsync(token);
            PromptTemplate template = (await fixture.Db.PromptTemplates.ReadByNameAsync(DutyCatalog.OperateTemplateName, token))!;
            template.Content = "Our own runbook.";
            await fixture.Db.PromptTemplates.UpdateAsync(template, token);
            await templates.SeedDefaultsAsync(token);
            AssertEqual("Our own runbook.", (await fixture.Db.PromptTemplates.ReadByNameAsync(DutyCatalog.OperateTemplateName, token))!.Content, "the edited template stays");

            await Seeds(fixture).SeedTenantAsync(EmployeeFixture.TenantA, token);
            Employee made = (await OperatorsAsync(fixture)).Single();
            Employee vp = (await fixture.Db.Employees.ReadAsync(made.ParentEmployeeId!, token))!;
            AssertEqual("VP Engineering", vp.Name, "it reports to VP Engineering");
            AssertEqual("devops-engineer", made.Handle);

            EmployeeWriteResult edited = await fixture.Employees.UpdateAsync(fixture.AdminA, made.Id, new EmployeeUpdateRequest { Description = "Runs our cluster." });
            AssertEqual(EmployeeWriteStatusEnum.Ok, edited.Status, edited.Message);
            AssertEqual(0, await Seeds(fixture).SeedTenantAsync(EmployeeFixture.TenantA, token), "a start after an edit");
            AssertEqual("Runs our cluster.", (await OperatorsAsync(fixture)).Single().Description);

            EmployeeWriteResult refused = await fixture.Employees.RetireAsync(fixture.AdminA, made.Id);
            AssertEqual(EmployeeWriteStatusEnum.Invalid, refused.Status, "a built-in employee is not retired through the service");
            AssertTrue(await fixture.Db.Employees.RetireAsync((await fixture.Db.Employees.ReadAsync(made.Id, token))!, null, null), "a row that is retired anyway");
            AssertEqual(0, await Seeds(fixture).SeedTenantAsync(EmployeeFixture.TenantA, token), "a start after it was retired");
            Employee only = (await OperatorsAsync(fixture)).Single();
            AssertEqual(made.Id, only.Id);
            AssertEqual(EmployeeStatusEnum.Retired, only.Status, "it stays retired");

            await Seeds(fixture).SeedTenantAsync(EmployeeFixture.TenantB, token);
            Employee other = (await fixture.Db.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(EmployeeFixture.TenantB))).Single(e => e.Duties.Contains(DutyEnum.Operate));
            EmployeeWriteResult taken = await fixture.Employees.UpdateAsync(fixture.AdminB, other.Id, new EmployeeUpdateRequest { Duties = new List<DutyEnum> { DutyEnum.General } });
            AssertEqual(EmployeeWriteStatusEnum.Ok, taken.Status, taken.Message);
            AssertEqual(0, await Seeds(fixture).SeedTenantAsync(EmployeeFixture.TenantB, token), "a start after a person took its duty away");
        }

        private static async Task<List<Employee>> OperatorsAsync(EmployeeFixture fixture)
        {
            List<Employee> all = await fixture.Db.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(EmployeeFixture.TenantA));
            return all.Where(e => e.Duties.Contains(DutyEnum.Operate)).ToList();
        }

        private static EmployeeSeedService Seeds(EmployeeFixture fixture)
        {
            return new EmployeeSeedService(fixture.Db, fixture.Employees, LocalLogging.Create());
        }

        private static string ResultJson(IEnumerable<string> headings)
        {
            return "{\"status\":\"complete\",\"summary\":\"Pushed the images.\",\"sections\":["
                + String.Join(",", headings.Select(h => "{\"heading\":\"" + h + "\",\"body\":\"Pushed shop:v2.1.0 and read its digest back.\"}"))
                + "],\"evidence\":{\"checksRun\":[\"docker buildx imagetools inspect: ok\"],\"inspectedFiles\":[]}}";
        }

        private static ArmadaSettings Settings()
        {
            return new ArmadaSettings { DocksDirectory = TestTemp.NewDirectory("operate_docks"), ReposDirectory = TestTemp.NewDirectory("operate_repos"), LogDirectory = TestTemp.NewDirectory("operate_logs") };
        }

        private static MissionService Missions(DatabaseDriver db, ArmadaSettings settings)
        {
            LoggingModule logging = LocalLogging.Create();
            StubGitService git = new StubGitService();
            IDockService docks = new DockService(logging, db, settings, git);
            return new MissionService(logging, db, settings, docks, new CaptainService(logging, db, settings, git, docks), git: git);
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<DatabaseDriver, CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async token =>
            {
                using TestDatabase database = await TestDatabaseHelper.CreateDatabaseAsync();
                await body(database.Driver, token);
            }, tags: new List<string> { tag, TestTags.Database });
        }
    }
}
