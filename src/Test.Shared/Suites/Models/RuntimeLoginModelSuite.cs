namespace Test.Shared.Suites.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Descriptors for <see cref="RuntimeLogin"/> and its companions: defaults, setter validation and normalization, the
    /// write-only API key input (never serialized), the four-character preview, the captain's login id, and the filter
    /// and delete option normalization.
    /// </summary>
    public sealed class RuntimeLoginModelSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Models.RuntimeLogin";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the runtime login model suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("defaults", "A new login has an rlg_ id and 1.5.0-safe defaults", TestTags.Positive, () =>
            {
                RuntimeLogin login = new RuntimeLogin();
                AssertStartsWith(Constants.RuntimeLoginIdPrefix, login.Id);
                AssertEqual("Login", login.Name);
                AssertEqual(AgentRuntimeEnum.ClaudeCode, login.Runtime);
                AssertNull(login.HarborId, "Admiral host");
                AssertEqual(HostPlatformEnum.Unknown, login.HostPlatform);
                AssertEqual(RuntimeLoginModeEnum.ConfigDirectory, login.Mode);
                AssertEqual(RuntimeLoginStatusEnum.Unverified, login.Status);
                AssertFalse(login.HasApiKey, "no key");
                AssertNull(login.ApiKeyPreview, "no preview");
                AssertNull(login.MaxConcurrentMissions, "unlimited");
                AssertTrue(login.Active, "active");
                AssertNotEqual(new RuntimeLogin().Id, login.Id, "ids are unique");
            }));

            cases.Add(Case("name_is_trimmed_and_bounded", "Name trims, refuses empty, and allows at most 64 characters", TestTags.Negative, () =>
            {
                RuntimeLogin login = new RuntimeLogin();
                login.Name = "  personal@example.com  ";
                AssertEqual("personal@example.com", login.Name);
                login.Name = new string('a', RuntimeLogin.MaxNameLength);
                AssertEqual(64, login.Name.Length);
                AssertThrows<ArgumentNullException>(() => login.Name = "   ", "blank");
                AssertThrows<ArgumentNullException>(() => login.Name = null!, "null");
                AssertThrows<ArgumentOutOfRangeException>(() => login.Name = new string('a', 65), "65 characters");
            }));

            cases.Add(Case("id_cannot_be_empty", "Id refuses null and empty", TestTags.Negative, () =>
            {
                RuntimeLogin login = new RuntimeLogin();
                AssertThrows<ArgumentNullException>(() => login.Id = "", "empty");
                AssertThrows<ArgumentNullException>(() => login.Id = null!, "null");
            }));

            cases.Add(Case("max_concurrent_missions_range", "MaxConcurrentMissions takes null or 1 to 64", TestTags.Negative, () =>
            {
                RuntimeLogin login = new RuntimeLogin();
                login.MaxConcurrentMissions = 1;
                AssertEqual(1, login.MaxConcurrentMissions);
                login.MaxConcurrentMissions = 64;
                AssertEqual(64, login.MaxConcurrentMissions);
                login.MaxConcurrentMissions = null;
                AssertNull(login.MaxConcurrentMissions, "null is unlimited");
                AssertThrows<ArgumentOutOfRangeException>(() => login.MaxConcurrentMissions = 0, "zero");
                AssertThrows<ArgumentOutOfRangeException>(() => login.MaxConcurrentMissions = 65, "65");
            }));

            cases.Add(Case("blank_paths_and_hosts_read_as_null", "Blank HarborId and ConfigDirectory read as null and are trimmed otherwise", TestTags.Positive, () =>
            {
                RuntimeLogin login = new RuntimeLogin();
                login.HarborId = "   ";
                login.ConfigDirectory = "";
                AssertNull(login.HarborId, "harbor");
                AssertNull(login.ConfigDirectory, "config directory");
                login.HarborId = " hbr_one ";
                login.ConfigDirectory = " " + TestLoginPaths.HostForm("work") + " ";
                AssertEqual("hbr_one", login.HarborId);
                AssertEqual(TestLoginPaths.HostForm("work"), login.ConfigDirectory);
            }));

            cases.Add(Case("api_key_preview_keeps_last_four", "ApiKeyPreview keeps only the last four characters", TestTags.Positive, () =>
            {
                RuntimeLogin login = new RuntimeLogin();
                login.ApiKeyPreview = "sk-example-key-abcd";
                AssertEqual("abcd", login.ApiKeyPreview);
                login.ApiKeyPreview = "xy";
                AssertEqual("xy", login.ApiKeyPreview);
                login.ApiKeyPreview = "";
                AssertNull(login.ApiKeyPreview, "empty clears it");
            }));

            cases.Add(Case("api_key_input_is_write_only", "The apiKey input deserializes, never serializes, and is taken exactly once", TestTags.Positive, () =>
            {
                RuntimeLogin login = JsonSerializer.Deserialize<RuntimeLogin>("{\"Name\":\"work@example.net\",\"apiKey\":\"sk-example-secret-1234\"}")!;
                AssertNull(login.ApiKeyInput, "getter never returns the key");
                string json = JsonSerializer.Serialize(login);
                AssertFalse(json.Contains("sk-example-secret-1234", StringComparison.Ordinal), "the key is never serialized");
                AssertEqual("sk-example-secret-1234", login.TakeApiKeyInput());
                AssertNull(login.TakeApiKeyInput(), "taken once");
            }));

            cases.Add(Case("json_roundtrips_enums_as_strings", "Runtime, mode, status and host platform serialize as names", TestTags.Positive, () =>
            {
                RuntimeLogin login = new RuntimeLogin { Name = "codex-a@example.com", Runtime = AgentRuntimeEnum.Codex, Mode = RuntimeLoginModeEnum.ApiKey, Status = RuntimeLoginStatusEnum.SignedIn, HostPlatform = HostPlatformEnum.Linux };
                string json = JsonSerializer.Serialize(login);
                AssertContains("\"Codex\"", json);
                AssertContains("\"ApiKey\"", json);
                AssertContains("\"SignedIn\"", json);
                AssertContains("\"Linux\"", json);
                RuntimeLogin back = JsonSerializer.Deserialize<RuntimeLogin>(json)!;
                AssertEqual(login.Id, back.Id);
                AssertEqual(AgentRuntimeEnum.Codex, back.Runtime);
                AssertEqual(RuntimeLoginModeEnum.ApiKey, back.Mode);
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, back.Status);
                AssertEqual(HostPlatformEnum.Linux, back.HostPlatform);
            }));

            cases.Add(Case("captain_login_id_normalizes", "Captain.LoginId defaults to null, trims, and reads blank as null", TestTags.Positive, () =>
            {
                Captain captain = new Captain();
                AssertNull(captain.LoginId, "host default login");
                captain.LoginId = " rlg_abc ";
                AssertEqual("rlg_abc", captain.LoginId);
                captain.LoginId = "  ";
                AssertNull(captain.LoginId, "blank clears it");
            }));

            cases.Add(Case("filter_and_delete_options_normalize", "RuntimeLoginFilter and RuntimeLoginDeleteOptions read blank text as null", TestTags.Positive, () =>
            {
                RuntimeLoginFilter filter = new RuntimeLoginFilter { HarborId = " ", Name = " personal ", AccountEmail = "" };
                AssertNull(filter.HarborId, "harbor");
                AssertEqual("personal", filter.Name);
                AssertNull(filter.AccountEmail, "email");
                AssertEqual(RuntimeLoginSortEnum.CreatedUtc, filter.SortBy);
                RuntimeLoginDeleteOptions options = new RuntimeLoginDeleteOptions { ReplacementLoginId = "  " };
                AssertNull(options.ReplacementLoginId, "replacement");
                AssertFalse(options.Unbind, "unbind default");
            }));

            cases.Add(Case("change_carries_no_credentials", "RuntimeLoginChange copies identity and status, never the key", TestTags.Positive, () =>
            {
                RuntimeLogin login = JsonSerializer.Deserialize<RuntimeLogin>("{\"Name\":\"work@example.net\",\"apiKey\":\"sk-example-secret-5678\"}")!;
                login.TenantId = "ten_x";
                login.HarborId = "hbr_x";
                RuntimeLoginChange change = new RuntimeLoginChange(login, RuntimeLoginChangeKindEnum.CaptainBound, "cpt_x");
                AssertEqual(login.Id, change.LoginId);
                AssertEqual("ten_x", change.TenantId);
                AssertEqual("hbr_x", change.HarborId);
                AssertEqual("cpt_x", change.CaptainId);
                AssertEqual(RuntimeLoginChangeKindEnum.CaptainBound, change.Kind);
                AssertFalse(JsonSerializer.Serialize(change).Contains("sk-example-secret-5678", StringComparison.Ordinal), "no key in the payload");
                AssertThrows<ArgumentNullException>(() => new RuntimeLoginChange(null!, RuntimeLoginChangeKindEnum.Created), "null login");
            }));

            cases.Add(Case("settings_tree_validates", "RuntimeLogins is one settings tree: launch settings hang under it, Antigravity probe settings validate and clamp, and it round-trips through settings JSON", TestTags.Positive, () =>
            {
                RuntimeLoginSettings settings = new RuntimeLoginSettings();
                AssertNotNull(settings.Launch, "launch settings present");
                AssertEqual("1.5.7", settings.AntigravityMinimumVersion, "minimum default");
                AssertEqual("1.5.7|1.5.18", String.Join("|", settings.AntigravityKnownGoodVersions), "known-good default");
                AssertEqual(5, settings.AntigravityProbeTimeoutSeconds, "probe timeout default");
                settings.AntigravityProbeTimeoutSeconds = 0;
                AssertEqual(1, settings.AntigravityProbeTimeoutSeconds, "clamped low");
                settings.AntigravityProbeTimeoutSeconds = 999;
                AssertEqual(120, settings.AntigravityProbeTimeoutSeconds, "clamped high");
                AssertThrows<ArgumentException>(() => settings.AntigravityMinimumVersion = "latest", "a version must be numeric");
                settings.AntigravityMinimumVersion = " ";
                AssertEqual("1.5.7", settings.AntigravityMinimumVersion, "blank restores the default");
                settings.AntigravityKnownGoodVersions = new List<string> { " 1.6.0 ", "", "1.6.0" };
                AssertEqual("1.6.0", String.Join("|", settings.AntigravityKnownGoodVersions), "trimmed and deduplicated");
                settings.Launch = null!;
                AssertNotNull(settings.Launch, "null launch restores defaults");
                AssertEqual("GEMINI_API_KEY", settings.Launch.ApiKeyVariables[AgentRuntimeEnum.Antigravity], "Antigravity API key variable");

                ArmadaSettings armada = new ArmadaSettings();
                armada.RuntimeLogins.AntigravityMinimumVersion = "1.5.18";
                armada.RuntimeLogins.Launch.GeminiForceFileStorage = false;
                ArmadaSettings read = JsonSerializer.Deserialize<ArmadaSettings>(JsonSerializer.Serialize(armada))!;
                AssertEqual("1.5.18", read.RuntimeLogins.AntigravityMinimumVersion, "minimum persisted");
                AssertFalse(read.RuntimeLogins.Launch.GeminiForceFileStorage, "launch settings persisted under RuntimeLogins");

                Armada.Runtimes.Logins.RuntimeLoginHost.Configure(read.RuntimeLogins);
                try
                {
                    AssertEqual("1.5.18", Armada.Runtimes.Logins.RuntimeLoginHost.AntigravityProbe.MinimumVersion, "the host probe follows the settings");
                    AssertFalse(Armada.Runtimes.Logins.RuntimeLoginHost.Planner.Settings.GeminiForceFileStorage, "the host planner follows the settings");
                }
                finally
                {
                    Armada.Runtimes.Logins.RuntimeLoginHost.Configure(new RuntimeLoginSettings());
                }
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Runtime Login Model", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) =>
                {
                    body();
                    return Task.CompletedTask;
                },
                tags: new List<string> { tag });
        }

        #endregion
    }
}
