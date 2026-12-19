namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Runtimes.Logins;
    using Armada.Server;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The runtime login composition (1.6.0 wave 2): the database-backed login resolver (tenant, runtime and host checks),
    /// the database-backed routing facts (status, running missions across every captain on a login, the login's
    /// MaxConcurrentMissions), the renewal recorder (login saved, login.changed raised, a notification after two
    /// failures in a row), the per-login admission hold (typed blocker LoginConcurrencyLimit), and the host channel that
    /// writes API keys on the login's host and removes a deleted login's scoped Keychain item. Never touches a real login
    /// or Keychain: directories are temporary and the Keychain is a fake.
    /// </summary>
    public sealed class RuntimeLoginWiringSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string _SuiteId = "Services.RuntimeLoginWiring";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptors.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("resolver_checks_tenant_runtime_and_host", "The database resolver returns a bound captain's login and refuses another tenant's, runtime's or host's login with RuntimeLoginUnavailable", TestTags.Negative, async token =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                DatabaseRuntimeLoginResolver resolver = new DatabaseRuntimeLoginResolver(db);
                RuntimeLogin claude = await db.RuntimeLogins.CreateAsync(Login("ten_wire_a", "personal@example.com", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                RuntimeLogin codex = await db.RuntimeLogins.CreateAsync(Login("ten_wire_a", "codex-a@example.com", AgentRuntimeEnum.Codex, null)).ConfigureAwait(false);
                RuntimeLogin foreign = await db.RuntimeLogins.CreateAsync(Login("ten_wire_b", "work@example.net", AgentRuntimeEnum.ClaudeCode, null)).ConfigureAwait(false);
                RuntimeLogin harbor = await db.RuntimeLogins.CreateAsync(Login("ten_wire_a", "foundation@example.org", AgentRuntimeEnum.ClaudeCode, "hbr_wire")).ConfigureAwait(false);

                AssertNull(await resolver.ResolveAsync(new Captain("unbound") { TenantId = "ten_wire_a" }, token).ConfigureAwait(false), "no login is the host default");
                RuntimeLogin? resolved = await resolver.ResolveAsync(new Captain("bound") { TenantId = "ten_wire_a", LoginId = claude.Id }, token).ConfigureAwait(false);
                AssertEqual(claude.Id, resolved?.Id, "a bound captain resolves its login");
                await AssertThrowsAsync<RuntimeLoginUnavailableException>(() => resolver.ResolveAsync(new Captain("runtime") { TenantId = "ten_wire_a", LoginId = codex.Id }, token), "another runtime's login").ConfigureAwait(false);
                await AssertThrowsAsync<RuntimeLoginUnavailableException>(() => resolver.ResolveAsync(new Captain("tenant") { TenantId = "ten_wire_a", LoginId = foreign.Id }, token), "another tenant's login").ConfigureAwait(false);
                await AssertThrowsAsync<RuntimeLoginUnavailableException>(() => resolver.ResolveAsync(new Captain("host") { TenantId = "ten_wire_a", LoginId = harbor.Id }, token), "a login on another host").ConfigureAwait(false);
                await AssertThrowsAsync<RuntimeLoginUnavailableException>(() => resolver.ResolveAsync(new Captain("gone") { TenantId = "ten_wire_a", LoginId = "rlg_missing" }, token), "a missing login").ConfigureAwait(false);
            }));

            cases.Add(Case("routing_facts_count_missions_across_captains", "Routing facts sum running missions over every captain on a login and report status, limit and mode", TestTags.Positive, async token =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLogin shared = Login(null, "personal@example.com", AgentRuntimeEnum.ClaudeCode, null);
                shared.MaxConcurrentMissions = 2;
                shared.Status = RuntimeLoginStatusEnum.SignedIn;
                shared = await db.RuntimeLogins.CreateAsync(shared).ConfigureAwait(false);
                RuntimeLogin signedOut = Login(null, "work@example.net", AgentRuntimeEnum.ClaudeCode, null);
                signedOut.Status = RuntimeLoginStatusEnum.SignedOut;
                signedOut = await db.RuntimeLogins.CreateAsync(signedOut).ConfigureAwait(false);
                RuntimeLogin apiKey = Login(null, "codex-b@example.com", AgentRuntimeEnum.Codex, null);
                apiKey.Mode = RuntimeLoginModeEnum.ApiKey;
                apiKey = await db.RuntimeLogins.CreateAsync(apiKey).ConfigureAwait(false);

                Captain first = await db.Captains.CreateAsync(new Captain("first", AgentRuntimeEnum.ClaudeCode) { TenantId = null, LoginId = shared.Id, MaxConcurrency = 2 }).ConfigureAwait(false);
                Captain second = await db.Captains.CreateAsync(new Captain("second", AgentRuntimeEnum.ClaudeCode) { TenantId = null, LoginId = shared.Id, MaxConcurrency = 2 }).ConfigureAwait(false);
                Mission one = await db.Missions.CreateAsync(new Mission("one") { TenantId = null }).ConfigureAwait(false);
                Mission two = await db.Missions.CreateAsync(new Mission("two") { TenantId = null }).ConfigureAwait(false);
                AssertTrue(await db.Captains.TryClaimAsync(first.Id, one.Id, null, token).ConfigureAwait(false), "first claims one");
                AssertTrue(await db.Captains.TryClaimAsync(second.Id, two.Id, null, token).ConfigureAwait(false), "second claims two");

                DatabaseRuntimeLoginRoutingFacts reader = new DatabaseRuntimeLoginRoutingFacts(db);
                Dictionary<string, RuntimeLoginRoutingFact> facts = await reader.ReadAsync(null, new List<string> { shared.Id, signedOut.Id, apiKey.Id, "rlg_missing" }, token).ConfigureAwait(false);
                AssertEqual(4, facts.Count, "every requested login has a fact");
                AssertEqual(2, facts[shared.Id].ActiveMissionCount, "missions counted across both captains");
                AssertEqual(2, facts[shared.Id].MaxConcurrentMissions);
                AssertEqual(UsageSelectionReasonCodes.LoginConcurrencyLimit, facts[shared.Id].BlockingReason(DateTime.UtcNow), "the shared login is full");
                AssertEqual(UsageSelectionReasonCodes.LoginSignedOut, facts[signedOut.Id].BlockingReason(DateTime.UtcNow), "a signed-out login blocks");
                AssertTrue(facts[apiKey.Id].IsApiKey, "API-key mode reported");
                AssertEqual(0L, facts[apiKey.Id].ApiKeyTokensInWindow ?? -1L, "no spend yet");
                AssertFalse(facts["rlg_missing"].Active, "a missing login is held, never run as the host default");
                Dictionary<string, RuntimeLoginRoutingFact> foreign = await reader.ReadAsync("ten_wire_other", new List<string> { shared.Id }, token).ConfigureAwait(false);
                AssertFalse(foreign[shared.Id].Active, "another tenant cannot read the login");
            }));

            cases.Add(Case("api_key_spend_window_follows_setting", "UsageSelection.ApiKeyWindowHours (default 5, clamped 1..168) sets the window an API-key login's token spend is counted over, read live on each call", TestTags.Positive, async token =>
            {
                UsageSelectionSettings defaults = new UsageSelectionSettings();
                AssertEqual(5, defaults.ApiKeyWindowHours, "default five hours");
                defaults.ApiKeyWindowHours = 0;
                AssertEqual(1, defaults.ApiKeyWindowHours, "clamped up to 1");
                defaults.ApiKeyWindowHours = 1000;
                AssertEqual(168, defaults.ApiKeyWindowHours, "clamped down to 168");
                AssertEqual(168, defaults.Copy().ApiKeyWindowHours, "copied with the policy");
                UsageSelectionSettings patched = new Armada.Server.UsageSelectionPatch { ApiKeyWindowHours = 24 }.ApplyTo(new UsageSelectionSettings());
                AssertEqual(24, patched.ApiKeyWindowHours, "a settings patch sets it");
                AssertEqual(CaptainSelectionStrategyEnum.FirstAvailable, patched.Strategy, "and leaves the rest alone");

                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLogin apiKey = Login(null, "codex-a@example.com", AgentRuntimeEnum.Codex, null);
                apiKey.Mode = RuntimeLoginModeEnum.ApiKey;
                apiKey = await db.RuntimeLogins.CreateAsync(apiKey).ConfigureAwait(false);
                Captain captain = await db.Captains.CreateAsync(new Captain("spender", AgentRuntimeEnum.Codex) { TenantId = null, LoginId = apiKey.Id }).ConfigureAwait(false);
                DateTime now = DateTime.UtcNow;
                await db.TokenUsage.CreateAsync(Spend(captain.Id, 100, now.AddHours(-2)), token).ConfigureAwait(false);
                await db.TokenUsage.CreateAsync(Spend(captain.Id, 1000, now.AddHours(-20)), token).ConfigureAwait(false);

                int hours = 5;
                DatabaseRuntimeLoginRoutingFacts reader = new DatabaseRuntimeLoginRoutingFacts(db) { ApiKeyWindowHoursSource = () => hours };
                Dictionary<string, RuntimeLoginRoutingFact> five = await reader.ReadAsync(null, new List<string> { apiKey.Id }, token).ConfigureAwait(false);
                AssertEqual(100L, five[apiKey.Id].ApiKeyTokensInWindow ?? -1L, "five hours counts only the recent spend");
                hours = 24;
                Dictionary<string, RuntimeLoginRoutingFact> day = await reader.ReadAsync(null, new List<string> { apiKey.Id }, token).ConfigureAwait(false);
                AssertEqual(1100L, day[apiKey.Id].ApiKeyTokensInWindow ?? -1L, "a changed setting applies to the next read");
            }));

            cases.Add(Case("admission_holds_full_login", "A mission whose only captains share a login at MaxConcurrentMissions waits with the typed blocker LoginConcurrencyLimit; raising the limit admits it", TestTags.Positive, async token =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                MissionService missions = BuildMissions(db);
                missions.RuntimeLoginRoutingFacts = new DatabaseRuntimeLoginRoutingFacts(db);
                Vessel vessel = await AddVesselAsync(db).ConfigureAwait(false);
                RuntimeLogin login = Login(null, "personal@example.com", AgentRuntimeEnum.ClaudeCode, null);
                login.MaxConcurrentMissions = 1;
                login.Status = RuntimeLoginStatusEnum.SignedIn;
                login = await db.RuntimeLogins.CreateAsync(login).ConfigureAwait(false);
                Captain busy = await db.Captains.CreateAsync(new Captain("busy", AgentRuntimeEnum.ClaudeCode) { LoginId = login.Id, MaxConcurrency = 2 }).ConfigureAwait(false);
                await db.Captains.CreateAsync(new Captain("idle", AgentRuntimeEnum.ClaudeCode) { LoginId = login.Id, MaxConcurrency = 1 }).ConfigureAwait(false);
                Vessel elsewhere = await AddVesselAsync(db).ConfigureAwait(false);
                Mission running = await db.Missions.CreateAsync(new Mission("running") { VesselId = elsewhere.Id }).ConfigureAwait(false);
                AssertTrue(await db.Captains.TryClaimAsync(busy.Id, running.Id, null, token).ConfigureAwait(false), "the login's one slot is taken");
                running.CaptainId = busy.Id;
                running.Status = MissionStatusEnum.InProgress;
                await db.Missions.UpdateAsync(running).ConfigureAwait(false);

                Mission waiting = await db.Missions.CreateAsync(new Mission("waiting") { VesselId = vessel.Id }).ConfigureAwait(false);
                MissionAssignmentBlocker? blocker = await missions.GetAssignmentBlockerAsync(waiting, token).ConfigureAwait(false);
                AssertNotNull(blocker, "the mission is waiting");
                AssertEqual(MissionAssignmentBlockerReasonEnum.LoginConcurrencyLimit, blocker!.Reason, blocker.Summary);
                AssertEqual(MissionWaitGateEnum.CaptainSlot, MissionWaitGates.FromBlocker(blocker.Reason), "a capacity hold");
                AssertTrue(blocker.Advice.Any(a => a.TargetId == login.Id && a.Setting == "MaxConcurrentMissions" && a.SuggestedValue == 2), "advice names the login's limit");

                login.MaxConcurrentMissions = 2;
                await db.RuntimeLogins.UpdateAsync(login).ConfigureAwait(false);
                MissionAssignmentBlocker? after = await missions.GetAssignmentBlockerAsync(waiting, token).ConfigureAwait(false);
                AssertTrue(after == null || after.Reason != MissionAssignmentBlockerReasonEnum.LoginConcurrencyLimit, "a free login slot lifts the hold (" + after?.Reason + ")");
            }));

            cases.Add(Case("claim_transaction_rechecks_login_limit", "The final claim transaction re-checks MaxConcurrentMissions across the login's captains: a second claim on a full login is refused even when its captain has room, and of two concurrent claims for the last slot exactly one wins", TestTags.Positive, async token =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                Vessel vessel = await AddVesselAsync(db).ConfigureAwait(false);
                RuntimeLogin login = Login(null, "work@example.net", AgentRuntimeEnum.ClaudeCode, null);
                login.MaxConcurrentMissions = 1;
                login = await db.RuntimeLogins.CreateAsync(login).ConfigureAwait(false);
                Captain first = await db.Captains.CreateAsync(new Captain("claim-first", AgentRuntimeEnum.ClaudeCode) { LoginId = login.Id, MaxConcurrency = 2 }).ConfigureAwait(false);
                Captain second = await db.Captains.CreateAsync(new Captain("claim-second", AgentRuntimeEnum.ClaudeCode) { LoginId = login.Id, MaxConcurrency = 1 }).ConfigureAwait(false);
                List<Mission> missions = new List<Mission>();
                for (int index = 0; index < 4; index++) missions.Add(await db.Missions.CreateAsync(new Mission("claim-" + index) { VesselId = vessel.Id }).ConfigureAwait(false));

                AssertTrue(await db.Captains.TryClaimAsync(first.Id, missions[0].Id, null, token).ConfigureAwait(false), "the login's one slot is taken");
                AssertFalse(await db.Captains.TryClaimAsync(second.Id, missions[1].Id, null, token).ConfigureAwait(false), "an idle captain on the full login is refused in the claim transaction");
                AssertFalse(await db.Captains.TryClaimAsync(first.Id, missions[1].Id, null, token).ConfigureAwait(false), "captain room does not override the login limit");
                AssertEqual(MissionStatusEnum.Pending, (await db.Missions.ReadAsync(missions[1].Id, token).ConfigureAwait(false))!.Status, "a refused claim leaves the mission Pending");
                AssertEqual(0, (await db.Captains.ReadAsync(second.Id, token).ConfigureAwait(false))!.ActiveMissionCount, "a refused claim takes no slot");

                AssertTrue(await db.Captains.TryReleaseFromMissionAsync(first.Id, missions[0].Id, token).ConfigureAwait(false), "the running mission finishes");
                Task<bool> one = db.Captains.TryClaimAsync(first.Id, missions[1].Id, null, token);
                Task<bool> two = db.Captains.TryClaimAsync(second.Id, missions[2].Id, null, token);
                bool[] results = await Task.WhenAll(one, two).ConfigureAwait(false);
                AssertEqual(1, results.Count(r => r), "two concurrent claims for the last slot: exactly one wins");
                int running = (await db.Captains.EnumerateByLoginAsync(null, login.Id, token).ConfigureAwait(false)).Sum(c => c.ActiveMissionCount);
                AssertEqual(1, running, "the login never runs more than MaxConcurrentMissions");

                login.MaxConcurrentMissions = null;
                await db.RuntimeLogins.UpdateAsync(login).ConfigureAwait(false);
                Captain idle = results[0] ? second : first;
                Mission next = results[0] ? missions[2] : missions[1];
                AssertTrue(await db.Captains.TryClaimAsync(idle.Id, next.Id, null, token).ConfigureAwait(false), "a login without a cap does not limit claims");
            }));

            cases.Add(Case("refused_claim_holds_with_login_blocker", "When admission passed on stale counts and the claim transaction finds the login full, the mission waits with the typed blocker LoginConcurrencyLimit, not a lost claim", TestTags.Positive, async token =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                // No routing facts: admission does not see the login's limit, exactly like a dispatch that read the
                // counts before a concurrent claim committed. Only the claim transaction knows.
                MissionService missions = BuildMissions(db);
                Vessel vessel = await AddVesselAsync(db).ConfigureAwait(false);
                RuntimeLogin login = Login(null, "personal@example.com", AgentRuntimeEnum.ClaudeCode, null);
                login.MaxConcurrentMissions = 1;
                login.Status = RuntimeLoginStatusEnum.SignedIn;
                login = await db.RuntimeLogins.CreateAsync(login).ConfigureAwait(false);
                Captain busy = await db.Captains.CreateAsync(new Captain("stale-busy", AgentRuntimeEnum.ClaudeCode) { LoginId = login.Id, MaxConcurrency = 1 }).ConfigureAwait(false);
                await db.Captains.CreateAsync(new Captain("stale-idle", AgentRuntimeEnum.ClaudeCode) { LoginId = login.Id, MaxConcurrency = 1 }).ConfigureAwait(false);
                Vessel elsewhere = await AddVesselAsync(db).ConfigureAwait(false);
                Mission running = await db.Missions.CreateAsync(new Mission("stale-running") { VesselId = elsewhere.Id }).ConfigureAwait(false);
                AssertTrue(await db.Captains.TryClaimAsync(busy.Id, running.Id, null, token).ConfigureAwait(false), "the login's one slot is taken");

                Mission waiting = await db.Missions.CreateAsync(new Mission("stale-waiting") { VesselId = vessel.Id }).ConfigureAwait(false);
                waiting = (await db.Missions.ReadAsync(waiting.Id, token).ConfigureAwait(false))!;
                AssertFalse(await missions.TryAssignAsync(waiting, vessel, token).ConfigureAwait(false), "the claim is refused");
                AssertEqual(MissionStatusEnum.Pending, (await db.Missions.ReadAsync(waiting.Id, token).ConfigureAwait(false))!.Status, "the mission stays Pending");
                MissionAdmissionResult? recorded = missions.GetAdmissionResult(waiting.Id);
                AssertNotNull(recorded, "the refusal is recorded");
                AssertEqual(MissionAssignmentBlockerReasonEnum.LoginConcurrencyLimit, recorded!.Blocker.Reason, recorded.Blocker.Summary);
                AssertTrue(recorded.Blocker.BlockingMissionIds.Contains(running.Id), "the hold names the mission holding the login's slot");
                AssertTrue(recorded.Blocker.Advice.Any(a => a.TargetId == login.Id && a.Setting == "MaxConcurrentMissions"), "advice names the login's limit");
            }));

            cases.Add(Case("admission_holds_login_on_old_harbor", "A captain bound to a login on a connected Harbor without the runtime-logins capability is held with HarborLacksRuntimeLogins and the advice to update the Harbor; a capable or disconnected Harbor lifts that hold", TestTags.Positive, async token =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                MissionService missions = BuildMissions(db);
                bool? support = false;
                missions.RuntimeLoginRoutingFacts = new DatabaseRuntimeLoginRoutingFacts(db) { HarborSupportsRuntimeLogins = harborId => harborId == "hbr_old" ? support : null };
                Vessel vessel = await AddVesselAsync(db).ConfigureAwait(false);
                RuntimeLogin login = Login(null, "personal@example.com", AgentRuntimeEnum.ClaudeCode, "hbr_old");
                login.Status = RuntimeLoginStatusEnum.SignedIn;
                login = await db.RuntimeLogins.CreateAsync(login).ConfigureAwait(false);
                await db.Captains.CreateAsync(new Captain("old-harbor", AgentRuntimeEnum.ClaudeCode) { LoginId = login.Id, UsageCaptureHarborId = "hbr_old", MaxConcurrency = 1 }).ConfigureAwait(false);

                Mission waiting = await db.Missions.CreateAsync(new Mission("waiting") { VesselId = vessel.Id }).ConfigureAwait(false);
                MissionAssignmentBlocker? blocker = await missions.GetAssignmentBlockerAsync(waiting, token).ConfigureAwait(false);
                AssertNotNull(blocker, "the mission is held");
                AssertEqual(MissionAssignmentBlockerReasonEnum.HarborLacksRuntimeLogins, blocker!.Reason, blocker.Summary);
                AssertEqual(UsageSelectionReasonCodes.HarborLacksRuntimeLogins, blocker.SelectionReasonCode);
                AssertTrue(blocker.Summary.Contains("Update the Harbor", StringComparison.Ordinal), blocker.Summary);
                AssertTrue(blocker.Advice.Any(a => a.TargetType == "harbor" && a.TargetId == "hbr_old" && a.Text.StartsWith("Update the Harbor", StringComparison.Ordinal)), "advice names the Harbor to update");

                support = true;
                MissionAssignmentBlocker? capable = await missions.GetAssignmentBlockerAsync(waiting, token).ConfigureAwait(false);
                AssertTrue(capable == null || capable.Reason != MissionAssignmentBlockerReasonEnum.HarborLacksRuntimeLogins, "an updated Harbor lifts the hold (" + capable?.Reason + ")");
                support = null;
                MissionAssignmentBlocker? disconnected = await missions.GetAssignmentBlockerAsync(waiting, token).ConfigureAwait(false);
                AssertTrue(disconnected == null || disconnected.Reason != MissionAssignmentBlockerReasonEnum.HarborLacksRuntimeLogins, "a disconnected Harbor is not judged by its capabilities (" + disconnected?.Reason + ")");

                login.Mode = RuntimeLoginModeEnum.HostDefault;
                login.ConfigDirectory = null;
                await db.RuntimeLogins.UpdateAsync(login).ConfigureAwait(false);
                support = false;
                Dictionary<string, RuntimeLoginRoutingFact> facts = await new DatabaseRuntimeLoginRoutingFacts(db) { HarborSupportsRuntimeLogins = harborId => false }.ReadAsync(null, new List<string> { login.Id }, token).ConfigureAwait(false);
                AssertFalse(facts[login.Id].HarborLacksRuntimeLogins, "a host default login runs on an older Harbor as in 1.5.0");
            }));

            cases.Add(Case("old_harbor_hold_ignores_captains_a_strict_target_excludes", "A mission pinned to one captain is not held for an older Harbor that only another captain's login lives on (ML-13.4 split-mode run)", TestTags.Negative, async token =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                MissionService missions = BuildMissions(db);
                missions.RuntimeLoginRoutingFacts = new DatabaseRuntimeLoginRoutingFacts(db) { HarborSupportsRuntimeLogins = harborId => harborId == "hbr_old" ? false : null };
                Vessel vessel = await AddVesselAsync(db).ConfigureAwait(false);
                RuntimeLogin login = Login(null, "other@example.com", AgentRuntimeEnum.ClaudeCode, "hbr_old");
                login.Status = RuntimeLoginStatusEnum.SignedIn;
                login = await db.RuntimeLogins.CreateAsync(login).ConfigureAwait(false);
                await db.Captains.CreateAsync(new Captain("old-harbor", AgentRuntimeEnum.ClaudeCode) { LoginId = login.Id, UsageCaptureHarborId = "hbr_old", MaxConcurrency = 1 }).ConfigureAwait(false);
                Captain pinned = await db.Captains.CreateAsync(new Captain("pinned", AgentRuntimeEnum.ClaudeCode)
                {
                    MaxConcurrency = 1,
                    State = CaptainStateEnum.Quarantined,
                    QuarantineUntilUtc = DateTime.UtcNow.AddHours(1),
                    QuarantineReason = "test quarantine"
                }).ConfigureAwait(false);

                Mission strict = await db.Missions.CreateAsync(new Mission("pinned mission")
                {
                    VesselId = vessel.Id,
                    RequestedCaptainId = pinned.Id,
                    CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Captain, CaptainId = pinned.Id, Strict = true }
                }).ConfigureAwait(false);
                MissionAssignmentBlocker? blocker = await missions.GetAssignmentBlockerAsync(strict, token).ConfigureAwait(false);
                AssertNotNull(blocker, "the pinned mission is held");
                AssertTrue(blocker!.Reason != MissionAssignmentBlockerReasonEnum.HarborLacksRuntimeLogins,
                    "updating a Harbor the pinned captain does not run on would not start the mission: " + blocker.Reason + ": " + blocker.Summary);
                AssertFalse(blocker.Summary.Contains("hbr_old", StringComparison.Ordinal), "the hold does not name the other captain's Harbor: " + blocker.Summary);

                Mission open = await db.Missions.CreateAsync(new Mission("open mission") { VesselId = vessel.Id }).ConfigureAwait(false);
                MissionAssignmentBlocker? openBlocker = await missions.GetAssignmentBlockerAsync(open, token).ConfigureAwait(false);
                AssertEqual(MissionAssignmentBlockerReasonEnum.HarborLacksRuntimeLogins, openBlocker!.Reason, "an unpinned mission still waits for the Harbor update: " + openBlocker.Summary);
            }));

            cases.Add(Case("drained_login_holds_admission_until_reactivated", "An inactive (drained) login holds new missions with LoginInactive naming the missions still running; reactivating it lifts the hold", TestTags.Positive, async token =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                MissionService missions = BuildMissions(db);
                missions.RuntimeLoginRoutingFacts = new DatabaseRuntimeLoginRoutingFacts(db);
                Vessel vessel = await AddVesselAsync(db).ConfigureAwait(false);
                RuntimeLogin login = Login(null, "work@example.net", AgentRuntimeEnum.ClaudeCode, null);
                login.Status = RuntimeLoginStatusEnum.SignedIn;
                login = await db.RuntimeLogins.CreateAsync(login).ConfigureAwait(false);
                Captain busy = await db.Captains.CreateAsync(new Captain("busy", AgentRuntimeEnum.ClaudeCode) { LoginId = login.Id, MaxConcurrency = 2 }).ConfigureAwait(false);
                Vessel elsewhere = await AddVesselAsync(db).ConfigureAwait(false);
                Mission running = await db.Missions.CreateAsync(new Mission("running") { VesselId = elsewhere.Id }).ConfigureAwait(false);
                AssertTrue(await db.Captains.TryClaimAsync(busy.Id, running.Id, null, token).ConfigureAwait(false), "a mission runs on the login");
                running.CaptainId = busy.Id;
                running.Status = MissionStatusEnum.InProgress;
                await db.Missions.UpdateAsync(running).ConfigureAwait(false);

                RuntimeLoginService service = new RuntimeLoginService(db, RuntimeLoginTestKit.QuietLogging());
                RuntimeLoginAccessService access = new RuntimeLoginAccessService(db, service, new ArmadaSettings());
                AuthContext admin = AuthContext.Authenticated(null!, "usr_admin", true, true, "Test");
                RuntimeLoginDrainResult drained = await access.DrainAsync(admin, login.Id, token).ConfigureAwait(false);
                AssertFalse(drained.Active, "drain deactivates");
                AssertTrue(drained.Changed, "this call drained it");
                AssertFalse(drained.Idle, "a mission still runs");
                AssertEqual(1, drained.RunningMissionCount);
                AssertTrue(drained.RunningMissionIds.Contains(running.Id), "the running mission is listed");
                AssertEqual(UsageSelectionReasonCodes.LoginInactive, drained.HoldReasonCode);

                Mission waiting = await db.Missions.CreateAsync(new Mission("waiting") { VesselId = vessel.Id }).ConfigureAwait(false);
                MissionAssignmentBlocker? blocker = await missions.GetAssignmentBlockerAsync(waiting, token).ConfigureAwait(false);
                AssertNotNull(blocker, "the mission is held");
                AssertEqual(MissionAssignmentBlockerReasonEnum.LoginInactive, blocker!.Reason, blocker.Summary);
                AssertTrue(blocker.BlockingMissionIds.Contains(running.Id), "the hold names the mission still running on the login");
                AssertTrue(blocker.Advice.Any(a => a.TargetId == login.Id && a.Setting == "Active"), "advice says to reactivate the login");

                AssertTrue(await db.Captains.TryReleaseFromMissionAsync(busy.Id, running.Id, token).ConfigureAwait(false), "the running mission finishes");
                RuntimeLoginDrainResult again = await access.DrainAsync(admin, login.Id, token).ConfigureAwait(false);
                AssertFalse(again.Changed, "draining an inactive login only reports");
                AssertTrue(again.Idle, "idle once nothing runs");
                AssertEqual(0, again.RunningMissionCount);
                MissionAssignmentBlocker? stillHeld = await missions.GetAssignmentBlockerAsync(waiting, token).ConfigureAwait(false);
                AssertEqual(MissionAssignmentBlockerReasonEnum.LoginInactive, stillHeld?.Reason, "an idle drained login still takes no new work");

                login = (await db.RuntimeLogins.ReadAsync(login.Id, token).ConfigureAwait(false))!;
                login.Active = true;
                await db.RuntimeLogins.UpdateAsync(login).ConfigureAwait(false);
                MissionAssignmentBlocker? after = await missions.GetAssignmentBlockerAsync(waiting, token).ConfigureAwait(false);
                AssertTrue(after == null || after.Reason != MissionAssignmentBlockerReasonEnum.LoginInactive, "reactivating lifts the hold (" + after?.Reason + ")");
            }));

            cases.Add(Case("usage_summary_reads_windows_band_and_freshness", "The compact login usage summary takes the newest snapshot's five-hour and weekly windows, the remaining percent's band and its freshness", TestTags.Positive, token =>
            {
                RuntimeLoginUsageSummaryBuilder builder = new RuntimeLoginUsageSummaryBuilder { ComfortableHeadroomPercent = 30 };
                RuntimeLoginUsageSummary empty = builder.Build(new List<UsageSnapshotView>());
                AssertEqual(UsageSelectionBandEnum.Unknown, empty.Band, "nothing captured");
                AssertTrue(empty.Stale, "no observation is stale");

                DateTime now = DateTime.UtcNow;
                DateTime fiveReset = now.AddHours(2);
                DateTime weekReset = now.AddDays(3);
                UsageSnapshotView older = new UsageSnapshotView { Status = UsageSnapshotStatusEnum.Ok, CapturedUtc = now.AddHours(-3), ObservedUtc = now.AddHours(-3),
                    Windows = new List<UsageWindow> { new UsageWindow { Name = "five_hour", UsedPercent = 5 } } };
                UsageSnapshotView newest = new UsageSnapshotView { Status = UsageSnapshotStatusEnum.Ok, CapturedUtc = now, ObservedUtc = now, Stale = false,
                    Windows = new List<UsageWindow>
                    {
                        new UsageWindow { Name = "five_hour", UsedPercent = 40, ResetsUtc = fiveReset },
                        new UsageWindow { Name = "seven_day", UsedPercent = 75, ResetsUtc = weekReset },
                        new UsageWindow { Name = "seven_day_opus", Model = "opus", UsedPercent = 99 }
                    } };
                RuntimeLoginUsageSummary summary = builder.Build(new List<UsageSnapshotView> { older, newest });
                AssertEqual(2, summary.SnapshotCount);
                AssertEqual(40.0, summary.FiveHourUsedPercent ?? -1, "newest five-hour window");
                AssertEqual(fiveReset, summary.FiveHourResetsUtc, "five-hour reset");
                AssertEqual(75.0, summary.WeeklyUsedPercent ?? -1, "weekly, ignoring the per-model window");
                AssertEqual(weekReset, summary.WeeklyResetsUtc, "weekly reset");
                AssertEqual(25.0, summary.RemainingPercent ?? -1, "remaining from the tighter window");
                AssertEqual(UsageSelectionBandEnum.Constrained, summary.Band, "below the comfortable headroom");
                AssertFalse(summary.Stale, "fresh");

                UsageSnapshotView codex = new UsageSnapshotView { Status = UsageSnapshotStatusEnum.Ok, CapturedUtc = now, ObservedUtc = now,
                    Windows = new List<UsageWindow> { new UsageWindow { Name = "primary", WindowMinutes = 300, UsedPercent = 10 }, new UsageWindow { Name = "secondary", WindowMinutes = 10080, UsedPercent = 20 } } };
                AssertEqual(UsageSelectionBandEnum.Comfortable, builder.Build(new List<UsageSnapshotView> { codex }).Band, "Codex windows by name and length");
                codex.Windows = new List<UsageWindow> { new UsageWindow { Name = "codex:primary", WindowMinutes = 10080, UsedPercent = 60 } };
                summary = builder.Build(new List<UsageSnapshotView> { codex });
                AssertTrue(summary.FiveHourUsedPercent == null && summary.WeeklyUsedPercent == 60, "a plan with only a weekly limit has no five-hour reading");
                UsageSnapshotView spent = new UsageSnapshotView { Status = UsageSnapshotStatusEnum.Ok, CapturedUtc = now, ObservedUtc = now,
                    Windows = new List<UsageWindow> { new UsageWindow { Name = "five_hour", UsedPercent = 100 } } };
                AssertEqual(UsageSelectionBandEnum.Blocked, builder.Build(new List<UsageSnapshotView> { spent }).Band, "nothing left");
                return Task.CompletedTask;
            }));

            cases.Add(Case("renewal_recorder_notifies_after_two_failures", "Renewal reports are saved on the login, raise login.changed, and notify once after two failures in a row", TestTags.Positive, async token =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLoginService service = new RuntimeLoginService(db, RuntimeLoginTestKit.QuietLogging());
                List<RuntimeLoginChange> changes = new List<RuntimeLoginChange>();
                List<ArmadaEvent> notices = new List<ArmadaEvent>();
                service.OnLoginChanged = change => { lock (changes) changes.Add(change); return Task.CompletedTask; };
                service.OnRenewalFailing = evt => { lock (notices) notices.Add(evt); };
                RuntimeLogin login = Login("ten_wire_r", "personal@example.com", AgentRuntimeEnum.ClaudeCode, null);
                login.Status = RuntimeLoginStatusEnum.SignedIn;
                login = await db.RuntimeLogins.CreateAsync(login).ConfigureAwait(false);
                RuntimeLoginRenewalRecorder recorder = new RuntimeLoginRenewalRecorder(service);
                DateTime at = DateTime.UtcNow;

                await recorder.RecordRenewalAsync("ten_wire_r", login.Id, RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.NotNeeded, at, null), token).ConfigureAwait(false);
                AssertEqual(0, changes.Count, "nothing attempted changes nothing");

                await recorder.RecordRenewalAsync("ten_wire_r", login.Id, RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.Failed, at, null), token).ConfigureAwait(false);
                RuntimeLogin? once = await db.RuntimeLogins.ReadAsync(login.Id).ConfigureAwait(false);
                AssertEqual(1, once!.RenewalFailureStreak, "first failure stored");
                AssertEqual(RuntimeLoginRenewalOutcomeEnum.Failed, once.LastRenewalOutcome);
                AssertEqual(0, notices.Count, "no notification after one failure");

                await recorder.RecordRenewalAsync("ten_wire_r", login.Id, RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.Failed, at.AddMinutes(15), null), token).ConfigureAwait(false);
                AssertEqual(2, (await db.RuntimeLogins.ReadAsync(login.Id).ConfigureAwait(false))!.RenewalFailureStreak, "second failure stored");
                AssertEqual(1, notices.Count, "one notification after two failures in a row");
                AssertEqual(RuntimeLoginService.RenewalFailingEventType, notices[0].EventType);
                AssertEqual(login.Id, notices[0].EntityId);

                await recorder.RecordRenewalAsync("ten_wire_r", login.Id, RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.Failed, at.AddMinutes(30), null), token).ConfigureAwait(false);
                AssertEqual(1, notices.Count, "no repeat while the streak continues");
                await recorder.RecordRenewalAsync("ten_wire_r", login.Id, RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.Renewed, at.AddMinutes(45), at.AddHours(8)), token).ConfigureAwait(false);
                RuntimeLogin? renewed = await db.RuntimeLogins.ReadAsync(login.Id).ConfigureAwait(false);
                AssertEqual(0, renewed!.RenewalFailureStreak, "a renewal resets the streak");
                AssertNotNull(renewed.LastRenewedUtc, "renewal time stored");
                AssertTrue(changes.Count >= 4 && changes.All(c => c.LoginId == login.Id), "login.changed raised for each recorded report");
            }));

            cases.Add(Case("host_channel_writes_local_key_and_removes_scoped_item", "API keys of Admiral-host logins are written locally; a Harbor login needs its Harbor; deleting a Claude login removes only its scoped Keychain item", TestTags.Positive, async token =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-wire-channel");
                try
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    DatabaseDriver db = testDb.Driver;
                    LoggingModule logging = RuntimeLoginTestKit.QuietLogging();
                    HarborConnectionManager harbors = new HarborConnectionManager(new HarborService(db, logging), logging, null);
                    FakeClaudeKeychain keychain = new FakeClaudeKeychain();
                    RuntimeLoginHostChannel channel = new RuntimeLoginHostChannel(harbors, logging, new RuntimeLoginHostCleanup(new ClaudeKeychainBridge(keychain)));
                    RuntimeLoginService service = new RuntimeLoginService(db, logging) { ApiKeyWriter = channel.WriteApiKeyAsync, HostCredentialRemover = channel.RemoveHostCredentialsAsync };

                    string keyDirectory = Path.Combine(root, "codex-key");
                    Directory.CreateDirectory(keyDirectory);
                    RuntimeLogin keyed = Login("ten_wire_c", "codex-a@example.com", AgentRuntimeEnum.Codex, null);
                    keyed.Mode = RuntimeLoginModeEnum.ApiKey;
                    keyed.ConfigDirectory = keyDirectory;
                    keyed.ApiKeyInput = "sk-wire-test-7788";
                    RuntimeLogin created = await service.CreateAsync(keyed, token).ConfigureAwait(false);
                    AssertTrue(created.HasApiKey, "the key was accepted");
                    AssertEqual("7788", created.ApiKeyPreview);
                    AssertEqual("sk-wire-test-7788", File.ReadAllText(RuntimeLoginHost.Planner.ApiKeyFilePath(keyDirectory)).Trim(), "the key is in the login directory on this host");

                    Harbor harbor = await db.Harbors.CreateAsync(new Harbor { TenantId = "ten_wire_c", Name = "Laptop" }).ConfigureAwait(false);
                    RuntimeLogin remote = Login("ten_wire_c", "codex-b@example.com", AgentRuntimeEnum.Codex, harbor.Id);
                    remote.Mode = RuntimeLoginModeEnum.ApiKey;
                    remote.ConfigDirectory = TestLoginPaths.For("codex-b");
                    remote.ApiKeyInput = "sk-wire-remote-1122";
                    await AssertThrowsAsync<InvalidOperationException>(() => service.CreateAsync(remote, token), "an offline Harbor cannot take the key").ConfigureAwait(false);

                    string claudeDirectory = Path.Combine(root, "claude");
                    Directory.CreateDirectory(claudeDirectory);
                    RuntimeLogin claude = Login("ten_wire_c", "personal@example.com", AgentRuntimeEnum.ClaudeCode, null);
                    claude.ConfigDirectory = claudeDirectory;
                    claude = await service.CreateAsync(claude, token).ConfigureAwait(false);
                    string scoped = ClaudeCredentialStore.ServiceName(RuntimeLoginDirectory.Resolve(claudeDirectory)!);
                    keychain.Items[scoped] = "{}";
                    keychain.Items[ClaudeCredentialStore.DefaultServiceName] = "{}";
                    await service.DeleteAsync("ten_wire_c", claude.Id, null, token).ConfigureAwait(false);
                    AssertFalse(keychain.Items.ContainsKey(scoped), "the scoped item is removed");
                    AssertTrue(keychain.Items.ContainsKey(ClaudeCredentialStore.DefaultServiceName), "the default login is untouched");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
            }));

            cases.Add(Case("launch_record_names_login_account_and_version", "ML-2.8: a bound launch's captain.launched payload names the login, its account per IdentityDisplay and the harness version; an unbound launch has none", TestTags.Positive, token =>
            {
                AssertEqual("personal@example.com", RuntimeLoginIdentity.Display(" personal@example.com ", RuntimeLoginIdentityDisplayEnum.Full));
                AssertEqual("p***@example.com", RuntimeLoginIdentity.Display("personal@example.com", RuntimeLoginIdentityDisplayEnum.Masked));
                AssertNull(RuntimeLoginIdentity.Display(null, RuntimeLoginIdentityDisplayEnum.Masked), "no email, nothing shown");

                Armada.Runtimes.ClaudeCodeRuntime runtime = new Armada.Runtimes.ClaudeCodeRuntime(RuntimeLoginTestKit.QuietLogging());
                AssertNull(AgentLifecycleHandler.BuildLaunchPayload(null, runtime, RuntimeLoginIdentityDisplayEnum.Full), "a host default launch carries no login payload");
                RuntimeLogin login = new RuntimeLogin { Name = "work", Runtime = AgentRuntimeEnum.ClaudeCode, AccountEmail = "work@example.net", HarborId = "hbr_launch", ConfigDirectory = TestLoginPaths.For("launch-record-dir") };
                CaptainLaunchedPayload? payload = AgentLifecycleHandler.BuildLaunchPayload(login, runtime, RuntimeLoginIdentityDisplayEnum.Masked);
                AssertEqual(login.Id, payload?.LoginId);
                AssertEqual("w***@example.net", payload!.AccountEmail, "masked per IdentityDisplay");
                AssertEqual("hbr_launch", payload.HarborId);
                AssertNull(payload.HarnessVersion, "no version read for a Claude launch");
                string json = System.Text.Json.JsonSerializer.Serialize(payload);
                AssertFalse(json.Contains("launch-record-dir", StringComparison.Ordinal), "the payload never carries the directory");
                return Task.CompletedTask;
            }));

            return new TestSuiteDescriptor(suiteId: _SuiteId, displayName: "Runtime Login Wiring", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TokenUsageRecord Spend(string captainId, long tokens, DateTime when)
        {
            return new TokenUsageRecord
            {
                CaptainId = captainId, Runtime = "Codex", Provider = "openai", HostId = "host_wire", AccountKey = "account_wire",
                MembershipId = "membership_wire", Source = "mission", SourceId = "msn_wire_" + Guid.NewGuid().ToString("N"),
                InputTokens = tokens, TotalTokens = tokens, CreatedUtc = when
            };
        }

        private static RuntimeLogin Login(string? tenantId, string name, AgentRuntimeEnum runtime, string? harborId)
        {
            return new RuntimeLogin { TenantId = tenantId, Name = name, Runtime = runtime, HarborId = harborId, Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = TestLoginPaths.For(Guid.NewGuid().ToString("N")) };
        }

        private static MissionService BuildMissions(DatabaseDriver db)
        {
            LoggingModule logging = RuntimeLoginTestKit.QuietLogging();
            ArmadaSettings settings = new ArmadaSettings();
            settings.DocksDirectory = Path.Combine(Path.GetTempPath(), "armada_wire_docks_" + Guid.NewGuid().ToString("N"));
            settings.ReposDirectory = Path.Combine(Path.GetTempPath(), "armada_wire_repos_" + Guid.NewGuid().ToString("N"));
            DirCreatingGitService git = new DirCreatingGitService();
            IDockService docks = new DockService(logging, db, settings, git);
            CaptainService captains = new CaptainService(logging, db, settings, git, docks);
            return new MissionService(logging, db, settings, docks, captains, git: git);
        }

        private static async Task<Vessel> AddVesselAsync(DatabaseDriver db)
        {
            Vessel vessel = new Vessel("wire-vessel-" + Guid.NewGuid().ToString("N").Substring(0, 8), "https://github.com/test/repo.git");
            vessel.LocalPath = Path.Combine(Path.GetTempPath(), "armada_wire_bare_" + Guid.NewGuid().ToString("N"));
            vessel.WorkingDirectory = Path.Combine(Path.GetTempPath(), "armada_wire_work_" + Guid.NewGuid().ToString("N"));
            vessel.DefaultBranch = "main";
            return await db.Vessels.CreateAsync(vessel).ConfigureAwait(false);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(suiteId: _SuiteId, caseId: caseId, displayName: displayName, executeAsync: body, tags: new List<string> { tag });
        }

        #endregion
    }
}
