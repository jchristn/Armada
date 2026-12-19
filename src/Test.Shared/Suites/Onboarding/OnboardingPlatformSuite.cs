namespace Test.Shared.Suites.Onboarding
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Threading.Tasks;
    using Armada.Onboarding;
    using Armada.Onboarding.Database;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.GitHub;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Services;
    using Armada.Onboarding.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Platform pieces: Harbor downloads from a recorded GitHub release, settings and environment overrides, staff
    /// accounts and codes, job leases and the shared encryption key.
    /// </summary>
    public sealed class OnboardingPlatformSuite : IArmadaTestSuite
    {
        private const string _Suite = "Onboarding.Platform";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>Descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(OnboardingCases.Plain(_Suite, "plan_limits_round_trip", "A plan keeps its standing order, wake, trigger and tool server limits, and hands them to the Admiral (AG-5.27)", TestTags.Positive, async () =>
            {
                await using OnboardingTestHarness h = await OnboardingTestHarness.CreateAsync().ConfigureAwait(false);
                Plan plan = new Plan { Name = "Limits", DisplayName = "Limits", Entitlements = new PlanEntitlements { MaxStandingOrders = 5, MaxWakesPerDay = 200, MaxTriggers = 7, MaxToolServers = 3 } };
                await h.Database.Plans.UpsertAsync(plan).ConfigureAwait(false);
                plan.Entitlements.MaxTriggers = 8;
                await h.Database.Plans.UpsertAsync(plan).ConfigureAwait(false);
                Armada.Onboarding.Admiral.TenantEntitlements sent = PlanService.ToEntitlements((await h.Database.Plans.ReadAsync("Limits").ConfigureAwait(false))!, "ten_1");
                AssertEqual(5, sent.MaxStandingOrders);
                AssertEqual(200, sent.MaxWakesPerDay);
                AssertEqual(8, sent.MaxTriggers);
                AssertEqual(3, sent.MaxToolServers);
            }));

            cases.Add(OnboardingCases.Plain(_Suite, "harbor_assets_map_from_the_recorded_release", "Harbor assets map from the recorded GitHub release per the contract table", TestTags.Positive, () =>
            {
                GitHubRelease release = System.Text.Json.JsonSerializer.Deserialize<GitHubRelease>(File.ReadAllText(FixturePath()))!;
                HarborDownloads downloads = HarborDownloadService.Map(release, "https://github.com/jchristn/Armada/releases", DateTime.UtcNow);
                AssertEqual("2.0.0", downloads.Version, "version");
                AssertEqual("https://github.com/jchristn/Armada/releases/tag/v2.0.0", downloads.ReleaseUrl, "release page");
                AssertEqual(8, downloads.Assets.Count, "eight Harbor installers");
                Expect(downloads, "macOS", "arm64", "dmg", "armada-harbor-2.0.0-osx-arm64.dmg");
                Expect(downloads, "macOS", "x64", "dmg", "armada-harbor-2.0.0-osx-x64.dmg");
                Expect(downloads, "Windows", "x64", "installer", "armada-harbor-2.0.0-win-x64.exe");
                Expect(downloads, "Windows", "arm64", "installer", "armada-harbor-2.0.0-win-arm64.exe");
                Expect(downloads, "Linux", "x64", "deb", "armada-harbor_2.0.0_amd64.deb");
                Expect(downloads, "Linux", "arm64", "deb", "armada-harbor_2.0.0_arm64.deb");
                Expect(downloads, "Linux", "x64", "rpm", "armada-harbor-2.0.0-1.x86_64.rpm");
                Expect(downloads, "Linux", "arm64", "rpm", "armada-harbor-2.0.0-1.aarch64.rpm");
                AssertEqual("https://github.com/jchristn/Armada/releases/download/v2.0.0/SHA256SUMS", downloads.ChecksumsUrl, "checksums");
                AssertFalse(downloads.Assets.Any(a => a.Name.EndsWith(".sig", StringComparison.Ordinal) || a.Name.Contains("vscode", StringComparison.Ordinal)), "other assets left out");
                return Task.CompletedTask;
            }));

            cases.Add(OnboardingCases.Plain(_Suite, "harbor_downloads_cache_and_fall_back", "Harbor downloads are cached and fall back to the releases page when GitHub fails", TestTags.Reliability, async () =>
            {
                StubHttpHandler github = new StubHttpHandler().Json("GET", "/repos/jchristn/Armada/releases/latest", File.ReadAllText(FixturePath()));
                SettableTimeProvider time = new SettableTimeProvider();
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                using (HarborDownloadService service = new HarborDownloadService(new OnboardingSettings(), time, logging, github))
                {
                    AssertEqual(8, (await service.GetAsync().ConfigureAwait(false)).Assets.Count, "first read");
                    await service.GetAsync().ConfigureAwait(false);
                    AssertEqual(1, github.RequestsFor("GET", "/repos/jchristn/Armada/releases/latest").Count, "cached");
                    time.Advance(TimeSpan.FromMinutes(11));
                    await service.GetAsync().ConfigureAwait(false);
                    AssertEqual(2, github.RequestsFor("GET", "/repos/jchristn/Armada/releases/latest").Count, "refreshed after 10 minutes");
                }

                StubHttpHandler down = new StubHttpHandler().Json("GET", "/repos/jchristn/Armada/releases/latest", "{\"message\":\"rate limited\"}", HttpStatusCode.Forbidden);
                using (HarborDownloadService service = new HarborDownloadService(new OnboardingSettings(), time, logging, down))
                {
                    HarborDownloads fallback = await service.GetAsync().ConfigureAwait(false);
                    AssertEqual(0, fallback.Assets.Count, "no assets");
                    AssertEqual("https://github.com/jchristn/Armada/releases", fallback.ReleaseUrl, "fallback link");
                }
            }));

            cases.Add(OnboardingCases.Plain(_Suite, "environment_overrides_every_production_setting", "Environment variables override the file for every production setting", TestTags.Positive, () =>
            {
                Dictionary<string, string> env = new Dictionary<string, string>
                {
                    { "ARMADA_ONBOARDING_ADMIRAL_URL", "http://armada-server:7890" },
                    { "ARMADA_ONBOARDING_ADMIRAL_TOKEN", "sysadmin-secret" },
                    { "ARMADA_ONBOARDING_ADMIRAL_PUBLIC_URL", "https://admiral.example.com" },
                    { "ARMADA_ONBOARDING_DB_TYPE", "Postgresql" },
                    { "ARMADA_ONBOARDING_DB_CONNECTION", "Host=db;Username=u;Password=p;Database=onboarding" },
                    { "ARMADA_ONBOARDING_PUBLIC_URL", "https://portal.example.com" },
                    { "ARMADA_ONBOARDING_SMTP_HOST", "smtp.example.com" },
                    { "ARMADA_ONBOARDING_SMTP_PORT", "2525" },
                    { "ARMADA_ONBOARDING_SMTP_PASSWORD", "smtp-secret" },
                    { "ARMADA_ONBOARDING_PAYMENT_SECRET_KEY", "sk_test_x" },
                    { "ARMADA_ONBOARDING_SIGNUP_MODE", "Open" },
                    { "ARMADA_ONBOARDING_PAID_PLANS", "[{\"Name\":\"Team\",\"MonthlyPriceCents\":1500,\"ProviderPriceId\":\"price_team\",\"Entitlements\":{\"MaxUsers\":10}}]" },
                    { "ARMADA_ONBOARDING_DELETION_GRACE_DAYS", "30" },
                    { "ARMADA_ONBOARDING_RUN_JOBS", "false" },
                    { "ARMADA_ONBOARDING_PORT", "8895" }
                };
                OnboardingSettings settings = new OnboardingSettings();
                OnboardingSettingsLoader.ApplyEnvironment(settings, name => env.TryGetValue(name, out string? value) ? value : null);
                AssertEqual("http://armada-server:7890", settings.DefaultAdmiral.BaseUrl, "Admiral URL");
                AssertEqual("sysadmin-secret", settings.DefaultAdmiral.SysadminToken, "token");
                AssertEqual("https://admiral.example.com", settings.DefaultAdmiral.DisplayUrl, "public Admiral URL");
                AssertEqual(DatabaseTypeEnum.Postgresql, settings.Database.Type, "db type");
                AssertEqual(2525, settings.Email.SmtpPort, "smtp port");
                AssertTrue(settings.Payments.Enabled, "billing on");
                AssertEqual(SignupModeEnum.Open, settings.SignupMode, "mode");
                AssertEqual("Team", settings.Payments.PaidPlans.Single().Name, "paid plans from JSON");
                AssertEqual(30, settings.DeletionGraceDays, "grace");
                AssertFalse(settings.RunJobs, "jobs off");
                AssertEqual(8895, settings.Port, "port");
                AssertTrue(settings.IsHttps, "https");

                env["ARMADA_ONBOARDING_SMTP_PORT"] = "not-a-number";
                AssertThrows<InvalidDataException>(() => OnboardingSettingsLoader.ApplyEnvironment(new OnboardingSettings(), name => env.TryGetValue(name, out string? value) ? value : null), "bad number refused");
                return Task.CompletedTask;
            }));

            cases.Add(OnboardingCases.Plain(_Suite, "default_settings_file_has_no_secrets", "The first-run settings file holds no secrets even when the environment has them", TestTags.Positive, () =>
            {
                string directory = TestTemp.NewDirectory("onboarding-settings");
                string path = Path.Combine(directory, "onboarding.json");
                string? previous = Environment.GetEnvironmentVariable("ARMADA_ONBOARDING_ADMIRAL_TOKEN");
                try
                {
                    Environment.SetEnvironmentVariable("ARMADA_ONBOARDING_ADMIRAL_TOKEN", "env-sysadmin-secret");
                    OnboardingSettings settings = OnboardingSettingsLoader.Load(path);
                    AssertEqual("env-sysadmin-secret", settings.DefaultAdmiral.SysadminToken, "env applied");
                    string written = File.ReadAllText(path);
                    AssertFalse(written.Contains("env-sysadmin-secret", StringComparison.Ordinal), "token not written");
                    AssertContains("\"Port\": 7895", written, "default port");
                    AssertContains("\"SignupMode\": \"CodeRequired\"", written, "default mode");
                    AssertContains(Path.Combine(directory, "onboarding.db"), settings.Database.ConnectionString, "SQLite file in the data directory");
                }
                finally
                {
                    Environment.SetEnvironmentVariable("ARMADA_ONBOARDING_ADMIRAL_TOKEN", previous);
                    TestTemp.TryDelete(directory);
                }

                return Task.CompletedTask;
            }));

            cases.Add(OnboardingCases.Case(_Suite, "job_leases_and_the_generated_key_are_shared_by_replicas", "Only one replica holds a job lease; the generated encryption key is shared", TestTags.Reliability, async h =>
            {
                DateTime now = h.Time.GetUtcNow().UtcDateTime;
                AssertTrue(await h.Database.JobLeases.TryAcquireAsync("purge", "replica-a", now, now.AddMinutes(3)).ConfigureAwait(false), "a takes the lease");
                AssertFalse(await h.Database.JobLeases.TryAcquireAsync("purge", "replica-b", now, now.AddMinutes(3)).ConfigureAwait(false), "b waits");
                AssertTrue(await h.Database.JobLeases.TryAcquireAsync("purge", "replica-a", now.AddMinutes(1), now.AddMinutes(4)).ConfigureAwait(false), "a renews");
                AssertTrue(await h.Database.JobLeases.TryAcquireAsync("purge", "replica-b", now.AddMinutes(5), now.AddMinutes(8)).ConfigureAwait(false), "b takes over after expiry");

                OnboardingDatabase second = new OnboardingDatabase(DatabaseTypeEnum.Sqlite, h.Settings.Database.ConnectionString);
                SecretProtector first = await SecretProtector.CreateAsync(null, h.Database, now).ConfigureAwait(false);
                SecretProtector other = await SecretProtector.CreateAsync(null, second, now).ConfigureAwait(false);
                string sealedText = first.Protect("pending-password")!;
                AssertEqual("pending-password", other.Unprotect(sealedText), "same key on both replicas");
                AssertNull(other.Unprotect("garbage"), "tampered text rejected");
            }));

            cases.Add(OnboardingCases.Case(_Suite, "staff_seed_codes_and_account_state_rules", "Staff are seeded once; codes are shown once; staff set only Active or Suspended", TestTags.Positive, async h =>
            {
                AssertFalse(await h.Services.Staff.SeedAsync("staff@x.test", "short").ConfigureAwait(false), "weak password refused");
                AssertTrue(await h.Services.Staff.SeedAsync("staff@x.test", "staff-password-123").ConfigureAwait(false), "seeded");
                AssertFalse(await h.Services.Staff.SeedAsync("second@x.test", "staff-password-456").ConfigureAwait(false), "only on an empty table");
                StaffUser again = (await h.Database.StaffUsers.ReadByEmailAsync("staff@x.test").ConfigureAwait(false))!;
                again.Id = "another";
                AssertFalse(await h.Database.StaffUsers.CreateIfAbsentAsync(again).ConfigureAwait(false), "a replica that starts at the same time adds no second one");
                StaffUser stored = (await h.Database.StaffUsers.ReadByEmailAsync("staff@x.test").ConfigureAwait(false))!;
                AssertStartsWith("pbkdf2$", stored.PasswordHash, "PBKDF2 hash");
                await OnboardingCases.ExpectStatusAsync(401, () => h.Services.SignIn.StaffLoginAsync(new StaffLoginRequest { Email = "staff@x.test", Password = "wrong-password" }, "10.0.0.1"), "wrong password").ConfigureAwait(false);
                await h.Services.SignIn.StaffLoginAsync(new StaffLoginRequest { Email = "staff@x.test", Password = "staff-password-123" }, "10.0.0.1").ConfigureAwait(false);

                SignupCodeCreated code = await h.Services.Codes.CreateAsync(new CodeCreateRequest { Label = "launch", MaxUses = null, ExpiresUtc = h.Time.GetUtcNow().UtcDateTime.AddDays(1) }, RequestActor.System).ConfigureAwait(false);
                AssertFalse(String.IsNullOrEmpty(code.Code), "shown once");
                SignupCode listed = (await h.Services.Codes.ListAsync().ConfigureAwait(false)).Single();
                AssertNull(listed.MaxUses, "unlimited");
                AssertFalse(OnboardingJson.Serialize(listed).Contains(code.Code, StringComparison.Ordinal), "never listed again");
                AssertEqual(SecretHasher.Sha256(TokenGenerator.NormalizeCode(code.Code)), listed.CodeHash, "only the hash is stored");
                h.Time.Advance(TimeSpan.FromDays(2));
                AssertFalse((await h.Services.Codes.CheckAsync(code.Code, null, "10.0.0.1").ConfigureAwait(false)).Valid, "expired");

                SessionIssue owner = await h.SignUpAsync("acct@x.test", "Acct Co").ConfigureAwait(false);
                await OnboardingCases.ExpectStatusAsync(400, () => h.Services.Staff.SetStateAsync(owner.Session.AccountId!, new AccountStateRequest { State = AccountStateEnum.PendingDeletion }, RequestActor.System), "PendingDeletion refused").ConfigureAwait(false);
                await h.Services.Staff.SetStateAsync(owner.Session.AccountId!, new AccountStateRequest { State = AccountStateEnum.Suspended, Reason = "Review" }, RequestActor.System).ConfigureAwait(false);
                AccountDetail detail = await h.Services.Staff.GetAccountAsync(owner.Session.AccountId!).ConfigureAwait(false);
                AssertEqual(AccountStateEnum.Suspended, detail.State, "suspended");
                AssertTrue(detail.AuditEntries.Any(a => a.Action == "staff.state"), "audited");
                await h.Services.Staff.SetStateAsync(owner.Session.AccountId!, new AccountStateRequest { State = AccountStateEnum.Active }, RequestActor.System).ConfigureAwait(false);
                detail = await h.Services.Staff.GetAccountAsync(owner.Session.AccountId!).ConfigureAwait(false);
                AssertEqual(AccountStateEnum.Active, detail.State, "active again");
            }, configure: s => s.SignupMode = SignupModeEnum.Open));

            return new TestSuiteDescriptor(suiteId: _Suite, displayName: "Onboarding Platform", cases: cases);
        }

        private static string FixturePath()
        {
            return Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "src", "Test.Shared", "Suites", "Onboarding", "Fixtures", "github-release-latest.json");
        }

        private static void Expect(HarborDownloads downloads, string os, string arch, string kind, string name)
        {
            HarborAsset? asset = downloads.Assets.FirstOrDefault(a => a.Name == name);
            AssertNotNull(asset, name);
            AssertEqual(os, asset.Os, name + " os");
            AssertEqual(arch, asset.Arch, name + " arch");
            AssertEqual(kind, asset.Kind, name + " kind");
            AssertStartsWith("https://github.com/jchristn/Armada/releases/download/v2.0.0/", asset.Url, name + " url");
            AssertTrue(asset.SizeBytes > 0, name + " size");
        }
    }
}
