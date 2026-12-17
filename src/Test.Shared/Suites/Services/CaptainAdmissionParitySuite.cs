namespace Test.Shared.Suites.Services
{
    using System.Text.Json;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>One selection decision drives dispatch, diagnostics and non-persisting preflight.</summary>
    public sealed class CaptainAdmissionParitySuite : IArmadaTestSuite
    {
        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            const string suite = "Services.CaptainAdmissionParity";
            List<TestCaseDescriptor> cases = new();
            void Add(string id, Func<Task> test) => cases.Add(new TestCaseDescriptor(suite, id, id, _ => test()));
            Add("enforced_preferred_fallback_requires_permission_and_preserves_strict_assignment", async () =>
            {
                using Harness h = await Harness.CreateAsync();
                TenantMetadata tenant = await h.Db.Tenants.CreateAsync(new TenantMetadata("recovery-routing"));
                UserMaster owner = await h.Db.Users.CreateAsync(new UserMaster(tenant.Id, "recovery-routing@example.invalid", "fixture-password"));
                Captain preferred = await h.Db.Captains.CreateAsync(new Captain("preferred") { TenantId = tenant.Id, UserId = owner.Id });
                Captain alternative = await h.Db.Captains.CreateAsync(new Captain("alternative") { TenantId = tenant.Id, UserId = owner.Id });
                Mission occupied = await h.Db.Missions.CreateAsync(new Mission("occupied") { TenantId = tenant.Id, UserId = owner.Id });
                AssertTrue(await h.Db.Captains.TryClaimAsync(preferred.Id, occupied.Id, null));
                h.Mission.TenantId = tenant.Id; h.Mission.UserId = owner.Id; h.Mission.RequestedCaptainId = preferred.Id;
                await h.Db.Missions.UpdateAsync(h.Mission); h.Settings.UsageSelection.Mode = UsageSelectionModeEnum.Enforce;
                CaptainSelectionPreview waiting = await h.Service.PreviewCaptainSelectionAsync(h.Mission);
                AssertNull(waiting.ActualCaptainId);
                AssertEqual("FallbackPermissionRequired", waiting.Candidates.Objects.Single(c => c.CaptainId == alternative.Id).ReasonCode);
                AssertNotNull(await h.Db.CaptainSelections.TryAuthorizeRecoveryAsync(tenant.Id, h.Mission.Id, owner.Id,
                    new UsageSelectionRecoveryRequest { AllowFallback = true, Reason = "Allow a qualified alternative" }));
                CaptainSelectionPreview permitted = await h.Service.PreviewCaptainSelectionAsync((await h.Db.Missions.ReadAsync(h.Mission.Id))!);
                AssertEqual(alternative.Id, permitted.ActualCaptainId);
                preferred.Active = false; await h.Db.Captains.UpdateAsync(preferred, updateActive: true);
                AssertEqual(alternative.Id, (await h.Service.PreviewCaptainSelectionAsync((await h.Db.Missions.ReadAsync(h.Mission.Id))!)).ActualCaptainId);
                preferred.Active = true; await h.Db.Captains.UpdateAsync(preferred, updateActive: true);
                Voyage strict = await h.Db.Voyages.CreateAsync(new Voyage("strict recovery") { TenantId = tenant.Id, UserId = owner.Id,
                    CaptainAssignments = new List<CaptainAssignmentOverride> { new CaptainAssignmentOverride { EmployeeName = "*", CaptainId = preferred.Id, StrictCaptain = true } } });
                h.Mission.VoyageId = strict.Id; await h.Db.Missions.UpdateAsync(h.Mission);
                CaptainSelectionPreview pinned = await h.Service.PreviewCaptainSelectionAsync(h.Mission);
                AssertNull(pinned.ActualCaptainId);
                AssertEqual("StrictCaptainOverride", pinned.Candidates.Objects.Single(c => c.CaptainId == alternative.Id).ReasonCode);
                AssertEqual(0, h.Launches);
            });
            Add("usage_preview_mirrors_retry_backoff_and_untried_alternative", async () =>
            {
                using Harness h = await Harness.CreateAsync();
                TenantMetadata tenant = await h.Db.Tenants.CreateAsync(new TenantMetadata("preview-retry"));
                UserMaster owner = await h.Db.Users.CreateAsync(new UserMaster(tenant.Id, "retry@example.invalid", "fixture-password"));
                h.Mission.TenantId = tenant.Id; h.Mission.UserId = owner.Id; await h.Db.Missions.UpdateAsync(h.Mission);
                await h.Db.Captains.CreateAsync(new Captain("first") { TenantId = tenant.Id, UserId = owner.Id });
                int attempts = 0; h.Captains.OnLaunchAgent = (_, _, _) => { attempts++; throw new InvalidOperationException("fixture launch failure"); };
                AssertFalse(await h.Service.TryAssignAsync(h.Mission, h.Vessel));
                Mission current = (await h.Db.Missions.ReadAsync(h.Mission.Id))!;
                AssertEqual("LaunchRetryPending", (await h.Service.PreviewCaptainSelectionAsync(current)).ReasonCode);
                Captain fallback = await h.Db.Captains.CreateAsync(new Captain("untried alternative") { TenantId = tenant.Id, UserId = owner.Id });
                long history = (await h.Db.CaptainSelections.EnumerateHistoryAsync(tenant.Id, current.Id, null, new CaptainSelectionHistoryQuery())).TotalRecords;
                int docks = (await h.Db.Docks.EnumerateAsync()).Count;
                CaptainSelectionPreview preview = await h.Service.PreviewCaptainSelectionAsync(current);
                AssertEqual(fallback.Id, preview.ActualCaptainId); AssertEqual(1, attempts);
                AssertEqual(history, (await h.Db.CaptainSelections.EnumerateHistoryAsync(tenant.Id, current.Id, null, new CaptainSelectionHistoryQuery())).TotalRecords);
                AssertEqual(docks, (await h.Db.Docks.EnumerateAsync()).Count);
            });
            Add("enforced_wait_records_one_event_and_notification_per_material_state", async () =>
            {
                using Harness h = await Harness.CreateAsync();
                TenantMetadata tenant = await h.Db.Tenants.CreateAsync(new TenantMetadata("selection-wait-event"));
                UserMaster owner = await h.Db.Users.CreateAsync(new UserMaster(tenant.Id, "wait-event@example.invalid", "fixture-password"));
                h.Mission.TenantId = tenant.Id; h.Mission.UserId = owner.Id; await h.Db.Missions.UpdateAsync(h.Mission);
                await h.Db.Captains.CreateAsync(new Captain("no evidence") { TenantId = tenant.Id, UserId = owner.Id });
                h.Settings.UsageSelection.Mode = UsageSelectionModeEnum.Enforce;
                h.Settings.UsageSelection.UnknownUsageBehavior = UsageUnknownBehaviorEnum.Wait;
                List<CaptainSelectionChange> changes = new List<CaptainSelectionChange>();
                h.Service.OnCaptainSelectionChanged = changes.Add;
                AssertFalse(await h.Service.TryAssignAsync(h.Mission, h.Vessel), "unknown usage waits");
                AssertFalse(await h.Service.TryAssignAsync((await h.Db.Missions.ReadAsync(h.Mission.Id))!, h.Vessel), "still waiting");
                AssertEqual(0, h.Launches);
                List<ArmadaEvent> events = (await h.Db.Events.EnumerateAsync(new EnumerationQuery { MaxResults = 100 })).Objects
                    .Where(e => e.EventType == MissionService.SelectionWaitingEventType && e.MissionId == h.Mission.Id).ToList();
                AssertEqual(1, events.Count, "unchanged evidence records one event");
                CaptainSelectionWaitingEvent payload = JsonSerializer.Deserialize<CaptainSelectionWaitingEvent>(events[0].Payload!)!;
                AssertEqual(UsageSelectionModeEnum.Enforce, payload.Mode);
                AssertFalse(String.IsNullOrEmpty(payload.ReasonCode), "stable reason recorded");
                AssertFalse(events[0].Payload!.Contains("opaque", StringComparison.OrdinalIgnoreCase), "no account identity in the payload");
                AssertEqual(1, changes.Count(c => c.Outcome == CaptainSelectionOutcomes.Waiting), "one invalidation for one material state");
                AssertEqual(payload.DecisionId, changes.Single().DecisionId);
            });
            Add("usage_preview_honors_placement_without_writes", async () =>
            {
                using Harness h = await Harness.CreateAsync();
                TenantMetadata tenant = await h.Db.Tenants.CreateAsync(new TenantMetadata("preview-placement"));
                UserMaster owner = await h.Db.Users.CreateAsync(new UserMaster(tenant.Id, "preview@example.invalid", "fixture-password"));
                h.Mission.TenantId = tenant.Id; h.Mission.UserId = owner.Id;
                await h.Db.Missions.UpdateAsync(h.Mission);
                await h.Db.Captains.CreateAsync(new Captain("preview candidate") { TenantId = tenant.Id, UserId = owner.Id });
                h.Service.CanAssignMissionAsync = (_, _) => Task.FromResult(false);
                DateTime version = (await h.Db.Missions.ReadAsync(h.Mission.Id))!.LastUpdateUtc;
                CaptainSelectionPreview preview = await h.Service.PreviewCaptainSelectionAsync((await h.Db.Missions.ReadAsync(h.Mission.Id))!);
                AssertEqual("PlacementWaiting", preview.ReasonCode); AssertNull(preview.ActualCaptainId);
                AssertEqual(1L, preview.Candidates.TotalRecords);
                AssertEqual(version, (await h.Db.Missions.ReadAsync(h.Mission.Id))!.LastUpdateUtc);
                AssertEqual(0, h.Launches); AssertEqual(0, (await h.Db.Docks.EnumerateAsync()).Count);
                AssertEqual(0L, (await h.Db.CaptainSelections.EnumerateHistoryAsync(tenant.Id, h.Mission.Id, null, new CaptainSelectionHistoryQuery())).TotalRecords);
            });
            foreach (bool strict in new[] { true, false })
                Add("unresolved_override_busy_" + strict, async () =>
                {
                    using Harness h = await Harness.CreateAsync();
                    Captain pinned = await h.Captain("pinned"); Captain fallback = await h.Captain("fallback");
                    await h.Occupy(pinned); await h.Override(pinned, strict);
                    MissionAssignmentBlocker blocker = await h.ReadOnlyBlocker();
                    AssertEqual(strict ? MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit : MissionAssignmentBlockerReasonEnum.AwaitingDispatch, blocker.Reason);
                    AssertEqual(!strict, await h.Service.TryAssignAsync(h.Mission, h.Vessel));
                    if (strict) AssertEqual(blocker.Reason, h.Service.GetAdmissionResult(h.Mission.Id)!.Blocker.Reason, "dispatch records the reason the blocker shows");
                    if (!strict) AssertEqual(fallback.Id, (await h.Db.Missions.ReadAsync(h.Mission.Id))!.CaptainId);
                    else
                    {
                        AssertTrue(blocker.BlockingMissionIds.Count > 0);
                        foreach (string id in blocker.BlockingMissionIds)
                            AssertEqual(pinned.Id, (await h.Db.Missions.ReadAsync(id))!.CaptainId);
                    }
                });
            Add("strict_free_override_bypasses_ordinary_employee_and_tier", async () =>
            {
                using Harness h = await Harness.CreateAsync();
                Captain pinned = await h.Captain("operator choice", tier: CaptainTierEnum.Economy, allowed: "Judge");
                await h.Captain("premium alternative", tier: CaptainTierEnum.Premium);
                h.Mission.Tier = CaptainTierEnum.Premium; await h.Db.Missions.UpdateAsync(h.Mission); await h.Override(pinned, true);
                AssertEqual(MissionAssignmentBlockerReasonEnum.AwaitingDispatch, (await h.ReadOnlyBlocker()).Reason);
                AssertTrue(await h.Service.TryAssignAsync(h.Mission, h.Vessel));
                AssertNull(h.Service.GetAdmissionResult(h.Mission.Id), "an assigned mission has no admission result");
                AssertEqual(pinned.Id, (await h.Db.Missions.ReadAsync(h.Mission.Id))!.CaptainId);
            });
            Add("default_captain_uses_the_same_bypass_as_dispatch", async () =>
            {
                using Harness h = await Harness.CreateAsync();
                Captain preferred = await h.Captain("employee default", tier: CaptainTierEnum.Economy, allowed: "Judge");
                await h.Captain("premium alternative", tier: CaptainTierEnum.Premium);
                Employee employee = await h.Db.Employees.CreateAsync(new Employee("ParityRole", "employee.worker") { DefaultCaptainId = preferred.Id });
                h.Mission.EmployeeName = employee.Name; h.Mission.Tier = CaptainTierEnum.Premium; await h.Db.Missions.UpdateAsync(h.Mission);
                AssertEqual(MissionAssignmentBlockerReasonEnum.AwaitingDispatch, (await h.ReadOnlyBlocker()).Reason);
                AssertTrue(await h.Service.TryAssignAsync(h.Mission, h.Vessel)); AssertEqual(preferred.Id, (await h.Db.Missions.ReadAsync(h.Mission.Id))!.CaptainId);
            });
            Add("busy_default_falls_back_without_becoming_a_pin", async () =>
            {
                using Harness h = await Harness.CreateAsync(); Captain preferred = await h.Captain("default"); Captain fallback = await h.Captain("fallback");
                await h.Occupy(preferred);
                Employee employee = await h.Db.Employees.CreateAsync(new Employee("ParityRole", "employee.worker") { DefaultCaptainId = preferred.Id });
                h.Mission.EmployeeName = employee.Name; await h.Db.Missions.UpdateAsync(h.Mission);
                AssertEqual(MissionAssignmentBlockerReasonEnum.AwaitingDispatch, (await h.ReadOnlyBlocker()).Reason);
                AssertTrue(await h.Service.TryAssignAsync(h.Mission, h.Vessel)); AssertEqual(fallback.Id, (await h.Db.Missions.ReadAsync(h.Mission.Id))!.CaptainId);
                AssertNull((await h.Db.Missions.ReadAsync(h.Mission.Id))!.RequestedCaptainId);
            });
            foreach (bool wait in new[] { true, false })
                Add("priority_availability_" + wait, async () =>
                {
                    using Harness h = await Harness.CreateAsync();
                    Captain first = await h.Captain("first", runtime: AgentRuntimeEnum.Codex); Captain second = await h.Captain("second", runtime: AgentRuntimeEnum.ClaudeCode);
                    await h.Occupy(first);
                    Employee employee = await h.Db.Employees.CreateAsync(new Employee("ParityRole", "employee.worker")
                    {
                        PriorityAvailability = wait ? EmployeePriorityAvailabilityEnum.WaitForFirstPriority : EmployeePriorityAvailabilityEnum.FallThrough,
                        CaptainPriorities = new() { new EmployeeCaptainPriority { Runtime = first.Runtime }, new EmployeeCaptainPriority { Runtime = second.Runtime } }
                    });
                    h.Mission.EmployeeName = employee.Name; await h.Db.Missions.UpdateAsync(h.Mission);
                    AssertEqual(wait ? MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit : MissionAssignmentBlockerReasonEnum.AwaitingDispatch, (await h.ReadOnlyBlocker()).Reason);
                    AssertEqual(!wait, await h.Service.TryAssignAsync(h.Mission, h.Vessel));
                    if (!wait) AssertEqual(second.Id, (await h.Db.Missions.ReadAsync(h.Mission.Id))!.CaptainId);
                });
            Add("strict_runtime_gate_does_not_consider_unrelated_free_captains", async () =>
            {
                using Harness h = await Harness.CreateAsync();
                Captain pinned = await h.Captain("pinned runtime", runtime: AgentRuntimeEnum.Mux); Captain occupied = await h.Captain("busy runtime", runtime: AgentRuntimeEnum.Mux);
                await h.Occupy(occupied); await h.Captain("unrelated runtime"); await h.Override(pinned, true);
                h.Settings.Agents = new() { new AgentSettings { Runtime = AgentRuntimeEnum.Mux, MaxConcurrent = 1 } };
                AssertEqual(MissionAssignmentBlockerReasonEnum.RuntimeMissionLimit, (await h.ReadOnlyBlocker()).Reason);
                AssertFalse(await h.Service.TryAssignAsync(h.Mission, h.Vessel));
                AssertEqual(MissionAssignmentBlockerReasonEnum.RuntimeMissionLimit, h.Service.GetAdmissionResult(h.Mission.Id)!.Blocker.Reason, "dispatch records the same typed reason");
            });
            Add("full_eligible_captain_is_named_when_an_ineligible_one_is_free", async () =>
            {
                using Harness h = await Harness.CreateAsync(); Captain eligible = await h.Captain("worker", allowed: "Worker"); await h.Occupy(eligible);
                await h.Captain("judge only", allowed: "Judge");
                MissionAssignmentBlocker blocker = await h.ReadOnlyBlocker(); AssertEqual(MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit, blocker.Reason);
                AssertTrue(blocker.Advice.Any(a => a.Action == AssignmentBlockerActionEnum.AddCaptain)); AssertFalse(await h.Service.TryAssignAsync(h.Mission, h.Vessel));
                AssertEqual(blocker.Reason, h.Service.GetAdmissionResult(h.Mission.Id)!.Blocker.Reason, "dispatch records the reason the blocker shows");
            });
            Add("working_captain_with_free_but_ineligible_slots_has_an_explanation", async () =>
            {
                using Harness h = await Harness.CreateAsync(); Captain captain = await h.Captain("judge only", allowed: "Judge", max: 2); await h.Occupy(captain);
                MissionAssignmentBlocker blocker = await h.ReadOnlyBlocker(); AssertEqual(MissionAssignmentBlockerReasonEnum.NoEligibleCaptain, blocker.Reason);
                AssertEqual(false, blocker.Captains.Single().EligibleForMission); AssertContains("duty not allowed", blocker.Captains.Single().Detail);
                AssertFalse(await h.Service.TryAssignAsync(h.Mission, h.Vessel));
                AssertEqual(blocker.Reason, h.Service.GetAdmissionResult(h.Mission.Id)!.Blocker.Reason, "dispatch records the reason the blocker shows");
            });
            Add("effective_server_ceiling_is_not_a_configuration_write", async () =>
            {
                using Harness h = await Harness.CreateAsync(); Captain captain = await h.Captain("stored eight", max: 8); await h.Occupy(captain); await h.Occupy(captain);
                h.Settings.Concurrency.MaxCaptainConcurrency = 2; await h.Captain("judge", allowed: "Judge");
                MissionAssignmentBlocker blocker = await h.ReadOnlyBlocker(); AssertEqual(MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit, blocker.Reason);
                AssertContains("limit 2", blocker.Summary); AssertEqual(8, (await h.Db.Captains.ReadAsync(captain.Id))!.MaxConcurrency);
            });
            Add("inactive_requested_captain_does_not_fall_back", async () =>
            {
                using Harness h = await Harness.CreateAsync(); Captain disabled = await h.Captain("inactive"); disabled.Active = false; await h.Db.Captains.UpdateAsync(disabled, updateActive: true);
                await h.Captain("alternative"); h.Mission.RequestedCaptainId = disabled.Id; await h.Db.Missions.UpdateAsync(h.Mission);
                AssertEqual(MissionAssignmentBlockerReasonEnum.NoEligibleCaptain, (await h.ReadOnlyBlocker()).Reason); AssertFalse(await h.Service.TryAssignAsync(h.Mission, h.Vessel));
                AssertEqual(MissionAssignmentBlockerReasonEnum.NoEligibleCaptain, h.Service.GetAdmissionResult(h.Mission.Id)!.Blocker.Reason, "dispatch records the reason the blocker shows");
            });
            Add("launch_backoff_is_not_bypassed_by_an_untried_ineligible_captain", async () =>
            {
                using Harness h = await Harness.CreateAsync(); await h.Captain("worker", allowed: "Worker"); await h.Captain("untried judge", allowed: "Judge");
                int attempts = 0; h.Captains.OnLaunchAgent = (_, _, _) => { attempts++; throw new InvalidOperationException("temporary launch failure"); };
                AssertFalse(await h.Service.TryAssignAsync(h.Mission, h.Vessel)); AssertEqual(1, attempts);
                AssertFalse(await h.Service.TryAssignAsync(h.Mission, h.Vessel)); AssertEqual(1, attempts);
            });
            Add("untried_working_captain_with_a_free_slot_can_bypass_backoff", async () =>
            {
                using Harness h = await Harness.CreateAsync(); Captain failed = await h.Captain("first");
                int attempts = 0; h.Captains.OnLaunchAgent = (_, _, _) => { attempts++; throw new InvalidOperationException("temporary launch failure"); };
                AssertFalse(await h.Service.TryAssignAsync(h.Mission, h.Vessel));
                Captain fallback = await h.Captain("working alternative", max: 2); await h.Occupy(fallback);
                h.Captains.OnLaunchAgent = (_, _, _) => Task.FromResult(8001);
                AssertTrue(await h.Service.TryAssignAsync(h.Mission, h.Vessel)); AssertEqual(fallback.Id, (await h.Db.Missions.ReadAsync(h.Mission.Id))!.CaptainId);
            });
            Add("diagnostics_do_not_record_worker_envelope_decisions", async () =>
            {
                using Harness h = await Harness.CreateAsync(); await h.Captain("ready");
                h.Mission.WorkerEnvelope = new WorkerEnvelope { MinServedContextTokens = 32768 };
                await h.Db.Missions.UpdateAsync(h.Mission);
                await h.ReadOnlyBlocker();
                AssertEqual(0, (await h.Db.Events.EnumerateByMissionAsync(h.Mission.Id)).Count); AssertEqual(0, h.Launches);
                AssertFalse(await h.Service.TryAssignAsync(h.Mission, h.Vessel));
                AssertTrue((await h.Db.Events.EnumerateByMissionAsync(h.Mission.Id)).Any(e => e.EventType == WorkerEnvelopeRules.EventType));
            });
            Add("parent_blocked_mission_records_no_selection_decision", async () =>
            {
                using Harness h = await Harness.CreateAsync();
                TenantMetadata tenant = await h.Db.Tenants.CreateAsync(new TenantMetadata("parent-wait"));
                UserMaster owner = await h.Db.Users.CreateAsync(new UserMaster(tenant.Id, "parent@example.invalid", "fixture-password"));
                h.Settings.UsageSelection.Mode = UsageSelectionModeEnum.Observe;
                await h.Db.Captains.CreateAsync(new Captain("ready") { TenantId = tenant.Id, UserId = owner.Id, Model = "opus" });
                Mission parent = await h.Db.Missions.CreateAsync(new Mission("parent", "first") { TenantId = tenant.Id, UserId = owner.Id, VesselId = h.Vessel.Id, Status = MissionStatusEnum.InProgress });
                h.Mission.TenantId = tenant.Id; h.Mission.UserId = owner.Id; h.Mission.ParentMissionId = parent.Id;
                await h.Db.Missions.UpdateAsync(h.Mission);
                h.Captains.OnLaunchAgent = (_, _, _) => { h.Launches++; return Task.FromResult(8001); };

                AssertFalse(await h.Service.TryAssignAsync(h.Mission, h.Vessel), "a child waits for its parent");
                AssertEqual(MissionAssignmentBlockerReasonEnum.ParentNotFinished, (await h.ReadOnlyBlocker()).Reason);
                AssertEqual(0L, (await h.Db.CaptainSelections.EnumerateHistoryAsync(tenant.Id, h.Mission.Id, null, new CaptainSelectionHistoryQuery())).TotalRecords, "the parent gate runs before captain selection, so no decision is recorded");
                AssertEqual(0, h.Launches);

                parent.Status = MissionStatusEnum.Complete; await h.Db.Missions.UpdateAsync(parent);
                Mission child = (await h.Db.Missions.ReadAsync(h.Mission.Id))!;
                AssertTrue(await h.Service.TryAssignAsync(child, h.Vessel), "the child is admitted once its parent finished");
                EnumerationResult<CaptainSelectionDecision> history = await h.Db.CaptainSelections.EnumerateHistoryAsync(tenant.Id, h.Mission.Id, null, new CaptainSelectionHistoryQuery());
                AssertEqual(1L, history.TotalRecords, "one decision, for the admission itself");
                CaptainSelectionDecision decision = (await h.Db.CaptainSelections.ReadCurrentDecisionAsync(tenant.Id, h.Mission.Id, owner.Id))!;
                AssertEqual("Dispatch", decision.Trigger);
            });
            foreach (UsageSelectionModeEnum mode in new[] { UsageSelectionModeEnum.Observe, UsageSelectionModeEnum.Enforce })
            foreach (CaptainSelectionStrategyEnum strategy in Enum.GetValues<CaptainSelectionStrategyEnum>())
            Add("scoped_dispatch_" + mode + "_" + strategy, async () =>
            {
                using Harness h = await Harness.CreateAsync();
                TenantMetadata tenant = await h.Db.Tenants.CreateAsync(new TenantMetadata("observe-dispatch"));
                UserMaster owner = await h.Db.Users.CreateAsync(new UserMaster(tenant.Id, "observe@example.invalid", "fixture-password"));
                h.Mission.TenantId = tenant.Id; h.Mission.UserId = owner.Id;
                await h.Db.Missions.UpdateAsync(h.Mission);
                h.Settings.UsageSelection.Strategy = strategy;
                h.Settings.UsageSelection.Mode = mode;
                h.Settings.UsageCapture.Enabled = true;
                Captain first = await h.Db.Captains.CreateAsync(new Captain("legacy first") { TenantId = tenant.Id, UserId = owner.Id, Model = "opus", LastUpdateUtc = DateTime.UtcNow.AddMinutes(-10), UsageCaptureEnabled = true });
                Captain second = await h.Db.Captains.CreateAsync(new Captain("more headroom") { TenantId = tenant.Id, UserId = owner.Id, Model = "opus", LastUpdateUtc = DateTime.UtcNow.AddMinutes(-5), UsageCaptureEnabled = true });
                async Task Capture(Captain captain, double used)
                {
                    string host = "host-" + captain.Id;
                    string revision = UsageAccountResolver.ConfigurationRevision(host, captain.Runtime, null);
                    string context = UsageAccountResolver.CaptureContextKey(UsageAccountResolver.GroupKey(tenant.Id, host, captain.Runtime, null), revision);
                    await h.Db.UsageMemberships.CreateAsync(new UsageAccountMembership { TenantId = tenant.Id, CaptainId = captain.Id, HostId = host,
                        AccountKey = "opaque-account", Runtime = captain.Runtime, Provider = "anthropic", ConfigurationRevision = revision });
                    UsageSnapshot snapshot = new UsageSnapshot { TenantId = tenant.Id, HostId = host, AccountKey = "opaque-account", Runtime = captain.Runtime,
                        Source = UsageCaptureSourceEnum.OAuthEndpoint, Status = UsageSnapshotStatusEnum.Ok, Provider = "anthropic", ProbeStartedUtc = DateTime.UtcNow.AddSeconds(-1),
                        WindowsJson = UsageWindowsJson.Serialize(new List<UsageWindow> { new UsageWindow { Name = "five-hour", UsedPercent = used } }) };
                    await h.Db.UsageSnapshots.CreateAsync(snapshot, new List<string> { captain.Id });
                    await h.Db.UsageSnapshots.UpsertLatestStateAsync(new UsageLatestState { TenantId = tenant.Id, HostId = host, AccountKey = "opaque-account", Runtime = captain.Runtime,
                        Provider = "anthropic", LastGoodSnapshotId = snapshot.Id, LastGoodCapturedUtc = snapshot.CapturedUtc, LastGoodReceivedUtc = snapshot.ReceivedUtc,
                        LastGoodStatus = snapshot.Status, LastGoodWindowsJson = snapshot.WindowsJson, CaptureContextKey = context });
                }
                await Capture(first, 80); await Capture(second, 20);
                Captain actualCaptain = mode == UsageSelectionModeEnum.Enforce && strategy == CaptainSelectionStrategyEnum.MostRemainingAllowance ? second : first;
                h.Service.UsageSelectionLocalHostId = "host-" + actualCaptain.Id;
                Captain proposed = strategy == CaptainSelectionStrategyEnum.MostRemainingAllowance ? second : first;
                CaptainSelectionPreview preview = await h.Service.PreviewCaptainSelectionAsync(h.Mission);
                AssertEqual(actualCaptain.Id, preview.ActualCaptainId); AssertEqual(proposed.Id, preview.HypotheticalCaptainId);
                AssertEqual(0L, (await h.Db.CaptainSelections.EnumerateHistoryAsync(tenant.Id, h.Mission.Id, null, new CaptainSelectionHistoryQuery())).TotalRecords);
                h.Captains.OnLaunchAgent = async (captain, mission, dock) =>
                {
                    CaptainSelectionDecision committed = (await h.Db.CaptainSelections.ReadCurrentDecisionAsync(tenant.Id, mission.Id))!;
                    AssertEqual(actualCaptain.Id, committed.SelectedCaptainId, "history must exist before the process starts");
                    AssertEqual(mode == UsageSelectionModeEnum.Observe ? proposed.Id : null, committed.HypotheticalCaptainId);
                    h.Launches++; return 8001;
                };
                List<CaptainSelectionChange> changes = new List<CaptainSelectionChange>();
                h.Service.OnCaptainSelectionChanged = changes.Add;
                AssertTrue(await h.Service.TryAssignAsync(h.Mission, h.Vessel));
                AssertEqual(1, h.Launches);
                CaptainSelectionDecision decision = (await h.Db.CaptainSelections.ReadCurrentDecisionAsync(tenant.Id, h.Mission.Id))!;
                CaptainSelectionChange change = changes.Single();
                AssertEqual(h.Mission.Id, change.MissionId); AssertEqual(tenant.Id, change.TenantId);
                AssertEqual(decision.Id, change.DecisionId); AssertEqual(CaptainSelectionOutcomes.Admitted, change.Outcome);
                h.Service.ReconsiderCaptainSelection(h.Mission);
                AssertEqual(CaptainSelectionOutcomes.RecoveryAuthorized, changes.Last().Outcome, "recovery invalidates without a decision");
                AssertNull(changes.Last().DecisionId);
                AssertEqual(actualCaptain.Id, decision.SelectedCaptainId); AssertEqual(mode == UsageSelectionModeEnum.Observe ? proposed.Id : null, decision.HypotheticalCaptainId);
                AssertEqual(2, decision.CandidateCount);
                EnumerationResult<CaptainSelectionExecutionEvent> executionEvents = await h.Db.CaptainSelections.EnumerateExecutionEventsAsync(tenant.Id, decision.Id);
                AssertEqual(1, executionEvents.Objects.Count(e => e.EventKind == "LaunchAttempted"));
                AssertEqual(1, executionEvents.Objects.Count(e => e.EventKind == "ExecutionStarted"));
                UsageBudgetReservation reservation = (await h.Db.CaptainSelections.ReadReservationsAsync(tenant.Id, "host-" + actualCaptain.Id, actualCaptain.Runtime.ToString(), "opaque-account")).Single();
                AssertTrue(reservation.ExecutionStartedUtc.HasValue);
                AssertFalse(await h.Db.CaptainSelections.TryTransitionReservationAsync(tenant.Id, reservation.Id, reservation.Revision, UsageReservationStateEnum.Active,
                    UsageReservationStateEnum.Released, DateTime.UtcNow.AddSeconds(1), "NotStarted"), "a launched attempt cannot be released as unstarted");
                AssertEqual(0, (await h.Db.CaptainSelections.ReadReservationsAsync(tenant.Id, "host-" + (actualCaptain.Id == first.Id ? second.Id : first.Id), actualCaptain.Runtime.ToString(), "opaque-account")).Count);
            });
            // M7: requirements an Architect plan sets on a slice (here its Worker envelope) go through Enforce routing: the
            // captain with more headroom that does not meet them is filtered out before usage ranking.
            Add("enforce_honors_architect_slice_requirements", async () =>
            {
                using Harness h = await Harness.CreateAsync();
                TenantMetadata tenant = await h.Db.Tenants.CreateAsync(new TenantMetadata("architect-requirements"));
                UserMaster owner = await h.Db.Users.CreateAsync(new UserMaster(tenant.Id, "architect-req@example.invalid", "fixture-password"));
                h.Mission.TenantId = tenant.Id; h.Mission.UserId = owner.Id;
                h.Mission.WorkerEnvelope = new WorkerEnvelope { MinServedContextTokens = 32768 };
                await h.Db.Missions.UpdateAsync(h.Mission);
                h.Settings.UsageSelection.Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance;
                h.Settings.UsageSelection.Mode = UsageSelectionModeEnum.Enforce;
                h.Settings.UsageCapture.Enabled = true;
                ModelProfile wide = new ModelProfile
                {
                    TenantId = tenant.Id,
                    Identity = new ModelProfileIdentity { Runtime = "ClaudeCode", Model = "m", ServedContextTokens = 131072 },
                    Capabilities = new ModelProfileCapabilities { ToolsAvailable = true }
                };
                wide = await h.Db.ModelProfiles.CreateAsync(wide, "architect-req-" + Guid.NewGuid().ToString("N"));
                Captain eligible = await h.Db.Captains.CreateAsync(new Captain("meets the envelope") { TenantId = tenant.Id, UserId = owner.Id, Model = "opus", ModelProfileId = wide.Id, UsageCaptureEnabled = true });
                await h.Db.ModelProfiles.LinkCaptainAsync(eligible.Id, wide.Id);
                Captain roomier = await h.Db.Captains.CreateAsync(new Captain("more headroom, no profile") { TenantId = tenant.Id, UserId = owner.Id, Model = "opus", UsageCaptureEnabled = true });
                foreach (KeyValuePair<Captain, double> usage in new[] { new KeyValuePair<Captain, double>(eligible, 80), new KeyValuePair<Captain, double>(roomier, 10) })
                {
                    Captain captain = usage.Key;
                    string host = "host-" + captain.Id;
                    string revision = UsageAccountResolver.ConfigurationRevision(host, captain.Runtime, null);
                    string context = UsageAccountResolver.CaptureContextKey(UsageAccountResolver.GroupKey(tenant.Id, host, captain.Runtime, null), revision);
                    await h.Db.UsageMemberships.CreateAsync(new UsageAccountMembership { TenantId = tenant.Id, CaptainId = captain.Id, HostId = host,
                        AccountKey = "opaque-account", Runtime = captain.Runtime, Provider = "anthropic", ConfigurationRevision = revision });
                    UsageSnapshot snapshot = new UsageSnapshot { TenantId = tenant.Id, HostId = host, AccountKey = "opaque-account", Runtime = captain.Runtime,
                        Source = UsageCaptureSourceEnum.OAuthEndpoint, Status = UsageSnapshotStatusEnum.Ok, Provider = "anthropic", ProbeStartedUtc = DateTime.UtcNow.AddSeconds(-1),
                        WindowsJson = UsageWindowsJson.Serialize(new List<UsageWindow> { new UsageWindow { Name = "five-hour", UsedPercent = usage.Value } }) };
                    await h.Db.UsageSnapshots.CreateAsync(snapshot, new List<string> { captain.Id });
                    await h.Db.UsageSnapshots.UpsertLatestStateAsync(new UsageLatestState { TenantId = tenant.Id, HostId = host, AccountKey = "opaque-account", Runtime = captain.Runtime,
                        Provider = "anthropic", LastGoodSnapshotId = snapshot.Id, LastGoodCapturedUtc = snapshot.CapturedUtc, LastGoodReceivedUtc = snapshot.ReceivedUtc,
                        LastGoodStatus = snapshot.Status, LastGoodWindowsJson = snapshot.WindowsJson, CaptureContextKey = context });
                }
                h.Service.UsageSelectionLocalHostId = "host-" + eligible.Id;
                bool admitted = await h.Service.TryAssignAsync(h.Mission, h.Vessel);
                MissionAssignmentBlocker? why = admitted ? null : await h.Service.GetAssignmentBlockerAsync((await h.Db.Missions.ReadAsync(h.Mission.Id))!);
                AssertTrue(admitted, "the eligible captain is admitted: " + (why == null ? "" : why.Reason + " " + why.Summary + " " + why.SelectionReasonCode));
                AssertEqual(eligible.Id, (await h.Db.Missions.ReadAsync(h.Mission.Id))!.CaptainId, "headroom never overrides the slice's requirements");
                CaptainSelectionDecision decision = (await h.Db.CaptainSelections.ReadCurrentDecisionAsync(tenant.Id, h.Mission.Id))!;
                AssertEqual(eligible.Id, decision.SelectedCaptainId);
                // The envelope filters captains before usage ranking: the roomier captain is not even a usage candidate,
                // and the envelope decision records why it was excluded.
                List<CaptainSelectionCandidateRecord> candidates = (await h.Db.CaptainSelections.EnumerateCandidatesAsync(tenant.Id, decision.Id, page: new PagedQuery { MaxResults = 50 })).Objects;
                AssertEqual(eligible.Id, candidates.Single().CaptainId, "only the captain that meets the envelope is ranked by usage");
                AssertTrue(candidates.Single().Eligible);
                List<ArmadaEvent> events = await h.Db.Events.EnumerateByMissionAsync(h.Mission.Id);
                ArmadaEvent envelopeEvent = events.Single(e => e.EventType == WorkerEnvelopeRules.EventType);
                AssertContains(roomier.Id, envelopeEvent.Payload ?? "", "the envelope decision names the excluded captain");
                AssertContains("no model profile", envelopeEvent.Payload ?? "");
            });
            // R17-1.5: a full captain the mission would run on reports AtCapacity with its counts and expected free slot,
            // not "routing excludes this captain"; a captain routing really excludes still reports routing.
            Add("full_requested_captain_reports_at_capacity_not_routing", async () =>
            {
                using Harness h = await Harness.CreateAsync();
                TenantMetadata tenant = await h.Db.Tenants.CreateAsync(new TenantMetadata("at-capacity"));
                UserMaster owner = await h.Db.Users.CreateAsync(new UserMaster(tenant.Id, "at-capacity@example.invalid", "fixture-password"));
                Captain busy = await h.Db.Captains.CreateAsync(new Captain("busy") { TenantId = tenant.Id, UserId = owner.Id, MaxConcurrency = 4 });
                DateTime now = DateTime.UtcNow;
                for (int i = 0; i < 3; i++)
                {
                    DateTime started = now.AddHours(-3 + i);
                    await h.Db.Missions.CreateAsync(new Mission("earlier stage " + i) { TenantId = tenant.Id, UserId = owner.Id, CaptainId = busy.Id, EmployeeName = "Worker",
                        Status = MissionStatusEnum.Complete, StartedUtc = started, CompletedUtc = started.AddMinutes(10) });
                }
                for (int i = 0; i < 4; i++)
                {
                    Mission held = await h.Db.Missions.CreateAsync(new Mission("running " + i) { TenantId = tenant.Id, UserId = owner.Id, EmployeeName = "Worker", StartedUtc = now.AddMinutes(-2 - i) });
                    AssertTrue(await h.Db.Captains.TryClaimAsync(busy.Id, held.Id, null), "slot " + i + " claimed");
                }
                h.Mission.TenantId = tenant.Id; h.Mission.UserId = owner.Id; h.Mission.RequestedCaptainId = busy.Id;
                await h.Db.Missions.UpdateAsync(h.Mission);

                CaptainSelectionPreview preview = await h.Service.PreviewCaptainSelectionAsync((await h.Db.Missions.ReadAsync(h.Mission.Id))!);
                CaptainSelectionCandidateView row = preview.Candidates.Objects.Single(c => c.CaptainId == busy.Id);
                AssertEqual(UsageSelectionReasonCodes.AtCapacity, row.ReasonCode, "a full captain is waited on, not excluded");
                AssertEqual("usageSelection.reason.atCapacity", UsageSelectionText.ReasonKey(row.ReasonCode));
                AssertEqual(4, row.ActiveMissionCount); AssertEqual(4, row.MaxConcurrency);
                AssertNotNull(row.NextReconsiderUtc, "the expected free slot is estimated from the captain's recent stages");
                DateTime expected = now.AddMinutes(-5).AddMinutes(10);
                AssertTrue(Math.Abs((row.NextReconsiderUtc!.Value - expected).TotalSeconds) < 60, "earliest running stage plus the 10 minute median, got " + row.NextReconsiderUtc);
                AssertContains("4 of 4 mission slots in use", UsageSelectionText.CapacityDetail(row));
                AssertEqual(0, h.Launches);
            });
            Add("employee_priority_exclusion_still_reports_routing", async () =>
            {
                using Harness h = await Harness.CreateAsync();
                TenantMetadata tenant = await h.Db.Tenants.CreateAsync(new TenantMetadata("routing-exclusion"));
                UserMaster owner = await h.Db.Users.CreateAsync(new UserMaster(tenant.Id, "routing-exclusion@example.invalid", "fixture-password"));
                Captain codex = await h.Db.Captains.CreateAsync(new Captain("codex", AgentRuntimeEnum.Codex) { TenantId = tenant.Id, UserId = owner.Id, MaxConcurrency = 1 });
                Captain claude = await h.Db.Captains.CreateAsync(new Captain("claude", AgentRuntimeEnum.ClaudeCode) { TenantId = tenant.Id, UserId = owner.Id, MaxConcurrency = 1 });
                await h.Occupy(codex); await h.Occupy(claude);
                Employee employee = await h.Db.Employees.CreateAsync(new Employee("ParityRole", "employee.worker")
                {
                    TenantId = tenant.Id, PriorityExhaustion = EmployeePriorityExhaustionEnum.Wait,
                    CaptainPriorities = new() { new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Codex } }
                });
                h.Mission.TenantId = tenant.Id; h.Mission.UserId = owner.Id; h.Mission.EmployeeName = employee.Name;
                await h.Db.Missions.UpdateAsync(h.Mission);

                CaptainSelectionPreview preview = await h.Service.PreviewCaptainSelectionAsync((await h.Db.Missions.ReadAsync(h.Mission.Id))!);
                CaptainSelectionCandidateView priority = preview.Candidates.Objects.Single(c => c.CaptainId == codex.Id);
                CaptainSelectionCandidateView excluded = preview.Candidates.Objects.Single(c => c.CaptainId == claude.Id);
                AssertEqual(UsageSelectionReasonCodes.AtCapacity, priority.ReasonCode, "the full priority captain is waited on");
                AssertEqual(1, priority.ActiveMissionCount); AssertEqual(1, priority.MaxConcurrency);
                AssertNull(priority.NextReconsiderUtc, "no completed stages, so no estimate");
                AssertFalse(excluded.ReasonCode == UsageSelectionReasonCodes.AtCapacity, "a captain the priorities exclude is not 'at capacity' even when full");
                AssertEqual("usageSelection.reason.routing", UsageSelectionText.ReasonKey(excluded.ReasonCode), "its explanation is still routing, got " + excluded.ReasonCode);
                AssertEqual(String.Empty, UsageSelectionText.CapacityDetail(excluded));
            });
            Add("free_slot_estimate_uses_employee_median_when_known", () =>
            {
                DateTime start = new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc);
                List<MissionDurationSample> samples = new List<MissionDurationSample>();
                foreach (int minutes in new[] { 2, 4, 6 }) samples.Add(new MissionDurationSample { EmployeeName = "Judge", StartedUtc = start, CompletedUtc = start.AddMinutes(minutes) });
                foreach (int minutes in new[] { 30, 40 }) samples.Add(new MissionDurationSample { EmployeeName = "TestEngineer", StartedUtc = start, CompletedUtc = start.AddMinutes(minutes) });
                List<MissionSummary> running = new List<MissionSummary>
                {
                    new MissionSummary { EmployeeName = "Judge", StartedUtc = start },
                    new MissionSummary { EmployeeName = "TestEngineer", StartedUtc = start }
                };
                AssertEqual(start.AddMinutes(4), CaptainFreeSlotEstimator.Estimate(samples, running, 3), "the Judge median (3 samples) ends first");
                AssertEqual(start.AddMinutes(6), CaptainFreeSlotEstimator.Estimate(samples, running.Skip(1).ToList(), 3), "TestEngineer has 2 samples, so the overall median (6) is used");
                AssertNull(CaptainFreeSlotEstimator.Estimate(new List<MissionDurationSample>(), running, 3), "no samples, no estimate");
                AssertEqual(TimeSpan.FromMinutes(5), CaptainFreeSlotEstimator.Median(new[] { TimeSpan.FromMinutes(4), TimeSpan.FromMinutes(6) }));
                return Task.CompletedTask;
            });
            return new TestSuiteDescriptor(suite, "Captain admission parity", cases);
        }

        private sealed class Harness : IDisposable
        {
            private TestDatabase _Fixture = null!; internal DatabaseDriver Db => _Fixture.Driver;
            internal ArmadaSettings Settings = new(); internal CaptainService Captains = null!; internal MissionService Service = null!;
            internal Mission Mission = null!; internal Vessel Vessel = null!; internal int Launches;
            internal static async Task<Harness> CreateAsync()
            {
                Harness h = new(); h._Fixture = await TestDatabaseHelper.CreateDatabaseAsync();
                h.Settings.DocksDirectory = TestTemp.NewDirectory("parity_docks"); h.Settings.ReposDirectory = TestTemp.NewDirectory("parity_repos");
                LoggingModule log = new(); log.Settings.EnableConsole = false; DirCreatingGitService git = new(); DockService docks = new(log, h.Db, h.Settings, git);
                h.Captains = new(log, h.Db, h.Settings, git, docks); h.Captains.OnLaunchAgent = (_, _, _) => { h.Launches++; return Task.FromResult(8001); };
                h.Service = new(log, h.Db, h.Settings, docks, h.Captains, git: git);
                h.Vessel = await h.Db.Vessels.CreateAsync(new Vessel("parity", "https://example.invalid/repo") { MaxParallelVoyages = 0, MaxParallelMissionsPerVoyage = 0 });
                h.Mission = await h.Db.Missions.CreateAsync(new Mission("parity mission", "produce a report") { VesselId = h.Vessel.Id, EmployeeName = "Worker", Mode = MissionModeEnum.Research }); return h;
            }
            internal Task<Captain> Captain(string name, AgentRuntimeEnum runtime = AgentRuntimeEnum.ClaudeCode, CaptainTierEnum? tier = null, string? allowed = null, int max = 1)
                => Db.Captains.CreateAsync(new Captain(name, runtime) { Tier = tier, MaxConcurrency = max, AllowedDuties = allowed == null ? new List<DutyEnum>() : new List<DutyEnum> { DutyResolver.OfName(allowed) } });
            internal async Task Occupy(Captain captain)
            { Mission held = await Db.Missions.CreateAsync(new Mission("held")); AssertTrue(await Db.Captains.TryClaimAsync(captain.Id, held.Id, null)); }
            internal async Task Override(Captain captain, bool strict)
            {
                Voyage voyage = await Db.Voyages.CreateAsync(new Voyage("override") { CaptainAssignments = new List<CaptainAssignmentOverride> { new CaptainAssignmentOverride { EmployeeName = "*", CaptainId = captain.Id, StrictCaptain = strict } } });
                Mission.VoyageId = voyage.Id; await Db.Missions.UpdateAsync(Mission);
            }
            internal async Task<MissionAssignmentBlocker> ReadOnlyBlocker()
            {
                Mission current = (await Db.Missions.ReadAsync(Mission.Id))!; DateTime version = current.LastUpdateUtc;
                MissionAssignmentBlocker blocker = (await Service.GetAssignmentBlockerAsync(current))!;
                Mission after = (await Db.Missions.ReadAsync(current.Id))!;
                AssertEqual(version, after.LastUpdateUtc); AssertEqual(current.RequestedCaptainId, after.RequestedCaptainId);
                AssertEqual(current.Tier, after.Tier); AssertEqual(0, (await Db.Docks.EnumerateAsync()).Count); return blocker;
            }
            public void Dispose() { TestTemp.TryDelete(Settings.DocksDirectory); TestTemp.TryDelete(Settings.ReposDirectory); _Fixture.Dispose(); }
        }
    }
}
