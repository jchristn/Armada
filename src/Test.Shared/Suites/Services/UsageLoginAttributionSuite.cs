namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Runtimes.Usage;
    using Armada.Server;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// UX2-T19 Services.UsageLoginAttribution: a usage snapshot belongs to the runtime login it was captured under. The
    /// capture records the login on the snapshot; after a captain that ran on one login is bound to another, the new
    /// login shows unknown usage (not the old account's windows) and the old login keeps its own; and lowest-usage
    /// routing never ranks a rebound captain by a snapshot taken before the rebinding. Every capture runs through a
    /// scripted probe, so nothing contacts a provider or reads a real config directory.
    /// </summary>
    public sealed class UsageLoginAttributionSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.UsageLoginAttribution";
        private const string TenantId = "ten_usage_login_attribution";
        private const string HostId = "host-usage-login-attribution";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            Add(cases, "rebinding_does_not_move_usage_to_new_login", "A captain that ran on work@example.net and is bound to a new login leaves its 71% / 88% on work; the never-verified login shows unknown usage", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                await SeedTenantAsync(db).ConfigureAwait(false);
                FakeRuntimeLoginReader reader = new FakeRuntimeLoginReader();
                RuntimeLogin work = await CreateLoginAsync(db, reader, "work@example.net").ConfigureAwait(false);
                RuntimeLogin second = await CreateLoginAsync(db, reader, "second").ConfigureAwait(false);
                Captain captain = await db.Driver.Captains.CreateAsync(new Captain("rebound") { TenantId = TenantId, Runtime = AgentRuntimeEnum.ClaudeCode, LoginId = work.Id, UsageCaptureEnabled = true }, token).ConfigureAwait(false);

                await CaptureAsync(db, reader, work.Id, new List<string> { captain.Id }, 71, 88, token).ConfigureAwait(false);
                UsageSnapshot recorded = (await db.Driver.UsageSnapshots.EnumerateAsync(new UsageSnapshotQuery { TenantId = TenantId, MaxResults = 10 }, token).ConfigureAwait(false)).Objects.Single();
                AssertEqual(work.Id, recorded.LoginId, "the capture records the login it ran under");

                captain.LoginId = second.Id;
                await db.Driver.Captains.UpdateAsync(captain, token).ConfigureAwait(false);

                RuntimeLoginAccessService access = Access(db);
                AuthContext admin = AuthContext.Authenticated(null!, "usr_admin", true, true, "Test");
                RuntimeLoginUsage secondUsage = await access.UsageAsync(admin, second.Id, token).ConfigureAwait(false);
                AssertEqual(0, secondUsage.Snapshots.Count, "the new login has no snapshots of its own");
                AssertTrue(secondUsage.CaptainIds.Contains(captain.Id), "the rebound captain is listed on the new login");
                RuntimeLoginUsage workUsage = await access.UsageAsync(admin, work.Id, token).ConfigureAwait(false);
                AssertEqual(1, workUsage.Snapshots.Count, "the old login keeps the snapshot captured under it");
                AssertEqual(work.Id, workUsage.Snapshots[0].LoginId, "the view names the login it was captured under");

                List<RuntimeLogin> listed = new List<RuntimeLogin>
                {
                    (await db.Driver.RuntimeLogins.ReadAsync(work.Id, token).ConfigureAwait(false))!,
                    (await db.Driver.RuntimeLogins.ReadAsync(second.Id, token).ConfigureAwait(false))!
                };
                await access.AttachUsageAsync(admin, listed, token).ConfigureAwait(false);
                RuntimeLoginUsageSummary secondSummary = listed[1].Usage!;
                AssertEqual(0, secondSummary.SnapshotCount, "nothing was captured under the new login");
                AssertEqual(UsageSelectionBandEnum.Unknown, secondSummary.Band, "unknown usage for a never-verified login");
                AssertNull(secondSummary.FiveHourUsedPercent, "no five-hour percent borrowed from work");
                AssertNull(secondSummary.WeeklyUsedPercent, "no weekly percent borrowed from work");
                RuntimeLoginUsageSummary workSummary = listed[0].Usage!;
                AssertEqual((double?)71.0, workSummary.FiveHourUsedPercent, "work keeps its five-hour window");
                AssertEqual((double?)88.0, workSummary.WeeklyUsedPercent, "work keeps its weekly window");
            });

            Add(cases, "routing_by_lowest_usage_ignores_pre_binding_snapshots", "Lowest-usage routing never ranks a rebound captain by the snapshot its previous login captured", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                await SeedTenantAsync(db).ConfigureAwait(false);
                FakeRuntimeLoginReader reader = new FakeRuntimeLoginReader();
                RuntimeLogin roomy = await CreateLoginAsync(db, reader, "roomy@example.com").ConfigureAwait(false);
                RuntimeLogin fresh = await CreateLoginAsync(db, reader, "fresh@example.org").ConfigureAwait(false);
                RuntimeLogin busy = await CreateLoginAsync(db, reader, "busy@example.net").ConfigureAwait(false);
                Captain moved = await db.Driver.Captains.CreateAsync(new Captain("moved") { TenantId = TenantId, Runtime = AgentRuntimeEnum.ClaudeCode, Model = "opus", MaxConcurrency = 1, LoginId = roomy.Id, UsageCaptureEnabled = true }, token).ConfigureAwait(false);
                Captain steady = await db.Driver.Captains.CreateAsync(new Captain("steady") { TenantId = TenantId, Runtime = AgentRuntimeEnum.ClaudeCode, Model = "opus", MaxConcurrency = 1, LoginId = busy.Id, UsageCaptureEnabled = true }, token).ConfigureAwait(false);
                await CaptureAsync(db, reader, roomy.Id, new List<string> { moved.Id }, 5, 10, token).ConfigureAwait(false);
                await CaptureAsync(db, reader, busy.Id, new List<string> { steady.Id }, 40, 60, token).ConfigureAwait(false);

                UsageSelectionEvaluation before = await EvaluateAsync(db, new[] { moved, steady }, token).ConfigureAwait(false);
                AssertEqual(moved.Id, before.SelectedCaptainId, "before rebinding the roomy login wins");

                moved.LoginId = fresh.Id;
                await db.Driver.Captains.UpdateAsync(moved, token).ConfigureAwait(false);
                UsageSelectionEvaluation after = await EvaluateAsync(db, new[] { moved, steady }, token).ConfigureAwait(false);
                UsageSelectionCandidateResult movedResult = after.Candidates.Single(c => c.Candidate.CaptainId == moved.Id);
                AssertEqual(UsageSelectionBandEnum.Unknown, movedResult.Band, "the rebound captain's usage is unknown on its new login");
                AssertNull(movedResult.AvailablePercent, "no headroom is borrowed from the old login");
                AssertEqual(steady.Id, after.SelectedCaptainId, "the login with known headroom wins over the pre-binding snapshot");

                // Even evidence whose configuration matches the new login is refused when its snapshot was captured under another login.
                UsageSelectionAccountEvidence evidence = (await db.Driver.CaptainSelections.ReadAccountEvidenceAsync(TenantId, new[] { moved.Id }, token).ConfigureAwait(false)).Single();
                AssertEqual(roomy.Id, evidence.SnapshotLoginId, "the evidence names the login its snapshot was captured under");
                string fingerprint = UsageAccountResolver.CaptureFingerprint(moved)!;
                string revision = UsageAccountResolver.ConfigurationRevision(evidence.HostId, moved.Runtime, fingerprint);
                evidence.ConfigurationRevision = revision;
                evidence.CaptureContextKey = UsageAccountResolver.CaptureContextKey(UsageAccountResolver.GroupKey(TenantId, evidence.HostId, moved.Runtime, fingerprint), revision);
                UsageSelectionCandidate forged = new UsageSelectionCandidate { CaptainId = moved.Id };
                UsageSelectionEvidenceBuilder.Apply(forged, moved, evidence, new List<UsageSelectionBudgetTotals>(), TenantId, true);
                AssertFalse(forged.ConfigurationMatches, "a snapshot captured under another login never matches");
                evidence.SnapshotLoginId = fresh.Id;
                UsageSelectionCandidate control = new UsageSelectionCandidate { CaptainId = moved.Id };
                UsageSelectionEvidenceBuilder.Apply(control, moved, evidence, new List<UsageSelectionBudgetTotals>(), TenantId, true);
                AssertTrue(control.ConfigurationMatches, "the same evidence captured under the captain's login matches");
                AssertTrue(UsageSelectionEvidenceBuilder.SameLogin(null, " "), "the host default login matches only the host default");
                AssertFalse(UsageSelectionEvidenceBuilder.SameLogin(null, fresh.Id), "a host default snapshot never ranks a bound captain");
            });

            Add(cases, "capture_off_ranks_bound_logins_by_login_refresh", "With usage capture off, lowest usage still ranks bound captains by their login refresh readings and says why an unbound captain cannot be ranked (UT-04)", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                await SeedTenantAsync(db).ConfigureAwait(false);
                FakeRuntimeLoginReader reader = new FakeRuntimeLoginReader();
                RuntimeLogin personal = await CreateLoginAsync(db, reader, "personal@example.com").ConfigureAwait(false);
                RuntimeLogin foundation = await CreateLoginAsync(db, reader, "foundation@example.org").ConfigureAwait(false);
                Captain busy = await db.Driver.Captains.CreateAsync(new Captain("claude-personal") { TenantId = TenantId, Runtime = AgentRuntimeEnum.ClaudeCode, Model = "opus", MaxConcurrency = 1, LoginId = personal.Id }, token).ConfigureAwait(false);
                Captain roomy = await db.Driver.Captains.CreateAsync(new Captain("claude-foundation") { TenantId = TenantId, Runtime = AgentRuntimeEnum.ClaudeCode, Model = "opus", MaxConcurrency = 1, LoginId = foundation.Id }, token).ConfigureAwait(false);
                Captain hostDefault = await db.Driver.Captains.CreateAsync(new Captain("claude-host") { TenantId = TenantId, Runtime = AgentRuntimeEnum.ClaudeCode, Model = "opus", MaxConcurrency = 1 }, token).ConfigureAwait(false);
                await CaptureAsync(db, reader, personal.Id, new List<string> { busy.Id }, 80, 50, token).ConfigureAwait(false);
                await CaptureAsync(db, reader, foundation.Id, new List<string> { roomy.Id }, 38, 20, token).ConfigureAwait(false);

                UsageSelectionEvaluation off = await EvaluateAsync(db, new[] { busy, roomy, hostDefault }, token, false).ConfigureAwait(false);
                AssertEqual(roomy.Id, off.SelectedCaptainId, "the login with the most headroom wins although capture is off; login refresh readings count");
                UsageSelectionCandidateResult roomyResult = off.Candidates.Single(c => c.Candidate.CaptainId == roomy.Id);
                AssertTrue(roomyResult.Band != UsageSelectionBandEnum.Unknown, "a bound captain's band is known with capture off");
                AssertEqual(UsageSelectionReasonCodes.LessRemainingAllowance, off.Candidates.Single(c => c.Candidate.CaptainId == busy.Id).LossReasonCode, "the busier login loses on allowance, not a tie break");
                UsageSelectionCandidateResult hostResult = off.Candidates.Single(c => c.Candidate.CaptainId == hostDefault.Id);
                AssertEqual(UsageSelectionBandEnum.Unknown, hostResult.Band, "an unbound captain's usage is not read with capture off");
                AssertEqual(UsageSelectionReasonCodes.UsageCaptureDisabled, hostResult.ReasonCode, "the decision says capture is off instead of a generic unknown identity");
                AssertTrue(UsageSelectionReasonCodes.OperatorActionable.Contains(UsageSelectionReasonCodes.UsageCaptureDisabled), "turning capture on is an operator action");
                AssertFalse(UsageSelectionText.Get(UsageSelectionText.ReasonKey(UsageSelectionReasonCodes.UsageCaptureDisabled)).StartsWith("usageSelection.", StringComparison.Ordinal), "the reason has English text");

                UsageSelectionEvaluation on = await EvaluateAsync(db, new[] { busy, roomy, hostDefault }, token, true).ConfigureAwait(false);
                AssertEqual(roomy.Id, on.SelectedCaptainId, "capture on picks the same login");
                AssertEqual(UsageSelectionReasonCodes.UsageIdentityUnknown, on.Candidates.Single(c => c.Candidate.CaptainId == hostDefault.Id).ReasonCode, "with capture on an uncaptured host default captain keeps the generic reason");
            });

            Add(cases, "first_capture_after_an_interruption_counts", "The first capture after a captain's attribution was closed is current at once", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                await SeedTenantAsync(db).ConfigureAwait(false);
                FakeRuntimeLoginReader reader = new FakeRuntimeLoginReader();
                RuntimeLogin login = await CreateLoginAsync(db, reader, "again@example.com").ConfigureAwait(false);
                Captain captain = await db.Driver.Captains.CreateAsync(new Captain("claude-again") { TenantId = TenantId, Runtime = AgentRuntimeEnum.ClaudeCode, Model = "opus", MaxConcurrency = 1, LoginId = login.Id, UsageCaptureEnabled = true }, token).ConfigureAwait(false);
                await CaptureAsync(db, reader, login.Id, new List<string> { captain.Id }, 38, 20, token).ConfigureAwait(false);
                await db.Driver.UsageMemberships.CloseAsync(TenantId, captain.Id, DateTime.UtcNow, token).ConfigureAwait(false);
                await CaptureAsync(db, reader, login.Id, new List<string> { captain.Id }, 40, 21, token).ConfigureAwait(false);
                UsageSelectionEvaluation evaluation = await EvaluateAsync(db, new[] { captain }, token).ConfigureAwait(false);
                AssertTrue(evaluation.Candidates.Single().Band != UsageSelectionBandEnum.Unknown, "its usage is known: " + evaluation.ReasonCode);
            });

            Add(cases, "login_refresh_reads_for_a_custom_captain", "The refresh of a login counts for a captain on it whose own custom capture is off", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                await SeedTenantAsync(db).ConfigureAwait(false);
                FakeRuntimeLoginReader reader = new FakeRuntimeLoginReader();
                RuntimeLogin login = await CreateLoginAsync(db, reader, "custom@example.com").ConfigureAwait(false);
                Captain captain = await db.Driver.Captains.CreateAsync(new Captain("claude-custom") { TenantId = TenantId, Runtime = AgentRuntimeEnum.ClaudeCode, Model = "opus", MaxConcurrency = 1, LoginId = login.Id,
                    UsageCaptureEnabled = false, UsageCaptureMode = UsageCaptureModeEnum.Custom, UsageCaptureCommand = "{\"command\":\"usage\"}" }, token).ConfigureAwait(false);
                await CaptureAsync(db, reader, login.Id, new List<string> { captain.Id }, 38, 20, token).ConfigureAwait(false);

                UsageSelectionEvaluation evaluation = await EvaluateAsync(db, new[] { captain }, token).ConfigureAwait(false);
                AssertTrue(evaluation.Candidates.Single().Band != UsageSelectionBandEnum.Unknown, "its usage is known: " + evaluation.ReasonCode);
                UsageSelectionAccountEvidence account = (await db.Driver.CaptainSelections.ReadAccountEvidenceAsync(TenantId, new List<string> { captain.Id }, token).ConfigureAwait(false)).Single();
                AssertTrue(UsageAccountResolver.IsCapturedFor(TenantId, account, captain.UsageCaptureMode, captain.UsageCaptureCommand, captain.LoginId, out string? custom), "a reservation can be settled by it");
                AssertNull(custom, "and its windows are those of the login");
            });

            return new TestSuiteDescriptor(SuiteId, "Usage snapshots are attributed to the login they were captured under", cases);
        }

        private static async Task<UsageSelectionEvaluation> EvaluateAsync(TestDatabase db, Captain[] captains, CancellationToken token, bool captureEnabled = true)
        {
            List<UsageSelectionCandidate> inputs = new List<UsageSelectionCandidate>();
            List<string> ids = captains.Select(c => c.Id).ToList();
            List<UsageSelectionAccountEvidence> evidence = await db.Driver.CaptainSelections.ReadAccountEvidenceAsync(TenantId, ids, token).ConfigureAwait(false);
            List<UsageSelectionBudgetTotals> totals = await db.Driver.CaptainSelections.ReadBudgetTotalsAsync(TenantId, ids, token).ConfigureAwait(false);
            for (int index = 0; index < captains.Length; index++)
            {
                Captain captain = (await db.Driver.Captains.ReadAsync(captains[index].Id, token).ConfigureAwait(false))!;
                UsageSelectionCandidate candidate = new UsageSelectionCandidate { CaptainId = captain.Id, Model = captain.Model, Capacity = 1, OccupiedSlots = 0, RoutingBucket = 0, FirstAvailableRank = index, LoginId = captain.LoginId, LoginKey = captain.LoginId };
                UsageSelectionAccountEvidence? account = evidence.SingleOrDefault(e => e.CaptainId == captain.Id);
                UsageSelectionEvidenceBuilder.MarkCaptureOff(candidate, captain, captureEnabled);
                if (account != null) UsageSelectionEvidenceBuilder.Apply(candidate, captain, account, totals, TenantId, captureEnabled);
                inputs.Add(candidate);
            }

            UsageSelectionSettings settings = new UsageSelectionSettings { Mode = UsageSelectionModeEnum.Observe, Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance };
            return UsageSelectionPolicy.Evaluate(inputs, settings, DateTime.UtcNow, false, new UsageSelectionRankingOptions { ExplicitStrategy = true, GatesApply = false });
        }

        private static async Task CaptureAsync(TestDatabase db, FakeRuntimeLoginReader reader, string loginId, List<string> members, double fiveHour, double weekly, CancellationToken token)
        {
            LoggingModule logging = Logging();
            ArmadaSettings settings = new ArmadaSettings();
            settings.UsageCapture = new UsageCaptureSettings { Enabled = true, MinimumIntervalSeconds = 60 };
            UsageAccountResolver accounts = Accounts();
            accounts.RuntimeLogins = reader;
            ScriptedUsageProbe scripted = new ScriptedUsageProbe();
            LocalHostCommandExecutor executor = new LocalHostCommandExecutor { UsageProbe = new UsageProbeHostRunner(logging, accounts, runtime => scripted) };
            UsageCaptureService service = new UsageCaptureService(db.Driver, settings, accounts, executor, null, logging, null, () => 1.0);
            string fingerprint = UsageAccountResolver.CaptureFingerprint(UsageCaptureModeEnum.Auto, null, loginId)!;
            UsageCaptureGroup group = new UsageCaptureGroup
            {
                GroupKey = UsageAccountResolver.GroupKey(TenantId, HostId, AgentRuntimeEnum.ClaudeCode, fingerprint),
                ConfigurationRevision = UsageAccountResolver.ConfigurationRevision(HostId, AgentRuntimeEnum.ClaudeCode, fingerprint),
                TenantId = TenantId, HostId = HostId, Runtime = AgentRuntimeEnum.ClaudeCode, Mode = UsageCaptureModeEnum.Auto, EffectiveIntervalSeconds = 300,
                LoginId = loginId, LoginMode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = TestLoginPaths.HostForm(loginId),
                MemberCaptainIds = new List<string>(members)
            };
            scripted.Next = host => new UsageProbeResult
            {
                Status = UsageSnapshotStatusEnum.Ok, Source = UsageCaptureSourceEnum.OAuthEndpoint, Provider = "anthropic", CapturedUtc = DateTime.UtcNow,
                AccountKey = accounts.DeriveAccountKey(TenantId, AgentRuntimeEnum.ClaudeCode, "acct-" + host.LoginId, host.LoginId),
                Windows = new List<UsageWindow>
                {
                    new UsageWindow { Name = "five_hour", UsedPercent = fiveHour, Unit = "percent", WindowMinutes = 300, ResetsUtc = DateTime.UtcNow.AddHours(3) },
                    new UsageWindow { Name = "seven_day", UsedPercent = weekly, Unit = "percent", WindowMinutes = 10080, ResetsUtc = DateTime.UtcNow.AddDays(3) }
                }
            };
            UsageCaptureAttempt attempt = await service.TryStartAsync(group, null, token).ConfigureAwait(false);
            AssertTrue(attempt.Started, "the capture starts: " + attempt.SkippedReason);
            UsageCaptureAttemptResult outcome = await attempt.Completion!.WaitAsync(TimeSpan.FromSeconds(30), token).ConfigureAwait(false);
            AssertEqual(UsageSnapshotStatusEnum.Ok, outcome.Status, "the scripted capture succeeds");
            AssertEqual(loginId, scripted.Hosts.Single().LoginId, "the probe ran for the login");
            List<UsageAccountMembership> memberships = await db.Driver.UsageMemberships.ReadActiveAsync(TenantId, members[0], token).ConfigureAwait(false);
            AssertEqual(1, memberships.Count, "the member captain is attributed to the login's account");
        }

        private static async Task<RuntimeLogin> CreateLoginAsync(TestDatabase db, FakeRuntimeLoginReader reader, string name)
        {
            RuntimeLogin login = await db.Driver.RuntimeLogins.CreateAsync(new RuntimeLogin
            {
                TenantId = TenantId, Name = name, Runtime = AgentRuntimeEnum.ClaudeCode, Mode = RuntimeLoginModeEnum.ConfigDirectory,
                ConfigDirectory = TestLoginPaths.For(Guid.NewGuid().ToString("N"))
            }).ConfigureAwait(false);
            reader.Add(login);
            return login;
        }

        private static RuntimeLoginAccessService Access(TestDatabase db)
        {
            RuntimeLoginService logins = new RuntimeLoginService(db.Driver, RuntimeLoginTestKit.QuietLogging());
            UsageAccessService usage = new UsageAccessService(db.Driver, null!, null!);
            return new RuntimeLoginAccessService(db.Driver, logins, new ArmadaSettings(), null, usage);
        }

        private static UsageAccountResolver Accounts()
        {
            return new UsageAccountResolver(HostId, new string('5', 64));
        }

        private static async Task SeedTenantAsync(TestDatabase db)
        {
            try { await db.Driver.Tenants.CreateAsync(new TenantMetadata { Id = TenantId, Name = "Usage Login Attribution Tenant" }).ConfigureAwait(false); }
            catch (Exception) { }
        }

        private static LoggingModule Logging()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static void Add(List<TestCaseDescriptor> cases, string id, string name, Func<CancellationToken, Task> body)
        {
            cases.Add(new TestCaseDescriptor(suiteId: SuiteId, caseId: id, displayName: name, executeAsync: body, tags: new List<string> { TestTags.Positive }));
        }
    }
}
