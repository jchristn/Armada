namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Services;
    using Armada.Runtimes;
    using Armada.Runtimes.Logins;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Credential import (ML-3.11): every source for every importable harness, the original left untouched, only the
    /// authentication artifact copied owner-only, minimum shape checks that never echo the input, links refused, the
    /// exclusive lease, "sign in instead" for sign-ins kept only in an OS store, and the Claude Code Keychain paths through a
    /// fake Keychain. Every path is under a scratch home.
    /// </summary>
    public sealed class RuntimeLoginImportSuite : IArmadaTestSuite
    {
        #region Private-Members

        private static readonly Dictionary<AgentRuntimeEnum, string> _Documents = new Dictionary<AgentRuntimeEnum, string>
        {
            [AgentRuntimeEnum.ClaudeCode] = "{\"claudeAiOauth\":{\"accessToken\":\"synthetic-access\",\"refreshToken\":\"synthetic-refresh\",\"expiresAt\":1900000000000}}",
            [AgentRuntimeEnum.Codex] = "{\"tokens\":{\"access_token\":\"synthetic-access\",\"refresh_token\":\"synthetic-refresh\",\"id_token\":\"synthetic-id\"}}",
            [AgentRuntimeEnum.Gemini] = "{\"access_token\":\"synthetic-access\",\"refresh_token\":\"synthetic-refresh\",\"expiry_date\":1900000000000}",
            [AgentRuntimeEnum.Antigravity] = "{\"auth_method\":\"consumer\",\"token\":{\"refresh_token\":\"synthetic-refresh\",\"access_token\":\"synthetic-access\",\"expiry\":\"2030-01-01T00:00:00Z\"}}",
            [AgentRuntimeEnum.Mux] = "{\"endpoints\":[{\"name\":\"test\",\"adapterType\":\"openai\",\"model\":\"test-model\",\"apiKey\":\"synthetic-key\"}]}"
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            foreach (KeyValuePair<AgentRuntimeEnum, string> entry in _Documents)
            {
                AgentRuntimeEnum runtime = entry.Key;
                string document = entry.Value;

                cases.Add(Case("credential_file_" + runtime.ToString().ToLowerInvariant(), "Importing a " + runtime + " credential file copies only its artifact, owner-only, and leaves the source untouched", TestTags.Positive, async ct =>
                {
                    using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-import-file-" + runtime);
                    string source = RuntimeLoginHostTestKit.WriteFile(Path.Combine(kit.Root, "exported", "credential.json"), document);
                    DateTime written = File.GetLastWriteTimeUtc(source);
                    string directory = kit.LoginDirectory("login-" + runtime);
                    RuntimeLoginImportOutcome outcome = await kit.Operations.Importer.ImportAsync(runtime, "rlg_i_" + runtime, RuntimeLoginModeEnum.ConfigDirectory, directory, RuntimeLoginImportSourceEnum.CredentialFile, source, ct).ConfigureAwait(false);

                    string target = Path.Combine(directory, RuntimeLoginCredentialValidator.ArtifactPath(runtime)!);
                    AssertEqual(document, File.ReadAllText(target), "copied unchanged");
                    AssertEqual(document, File.ReadAllText(source), "source untouched");
                    AssertEqual(written, File.GetLastWriteTimeUtc(source), "source not rewritten");
                    AssertEqual(1, outcome.ImportedFiles.Count);
                    if (!OperatingSystem.IsWindows())
                        AssertEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(target), "0600");
                }));

                cases.Add(Case("invalid_keeps_previous_" + runtime.ToString().ToLowerInvariant(), "A malformed " + runtime + " credential is refused without echoing it and the previous import stays", TestTags.Negative, async ct =>
                {
                    using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-import-bad-" + runtime);
                    string directory = kit.LoginDirectory("login-" + runtime);
                    string good = RuntimeLoginHostTestKit.WriteFile(Path.Combine(kit.Root, "good.json"), document);
                    await kit.Operations.Importer.ImportAsync(runtime, "rlg_b", RuntimeLoginModeEnum.ConfigDirectory, directory, RuntimeLoginImportSourceEnum.CredentialFile, good, ct).ConfigureAwait(false);

                    string bad = RuntimeLoginHostTestKit.WriteFile(Path.Combine(kit.Root, "bad.json"), "{\"super-secret-value\":");
                    InvalidDataException? error = null;
                    try { await kit.Operations.Importer.ImportAsync(runtime, "rlg_b", RuntimeLoginModeEnum.ConfigDirectory, directory, RuntimeLoginImportSourceEnum.CredentialFile, bad, ct).ConfigureAwait(false); }
                    catch (InvalidDataException ex) { error = ex; }
                    AssertNotNull(error, "malformed JSON refused");
                    AssertFalse(error!.ToString().Contains("super-secret", StringComparison.Ordinal), "the input is never echoed");

                    string empty = RuntimeLoginHostTestKit.WriteFile(Path.Combine(kit.Root, "empty.json"), "{}");
                    await AssertThrowsAsync<InvalidDataException>(() => kit.Operations.Importer.ImportAsync(runtime, "rlg_b", RuntimeLoginModeEnum.ConfigDirectory, directory, RuntimeLoginImportSourceEnum.CredentialFile, empty, ct), "wrong shape").ConfigureAwait(false);
                    AssertEqual(document, File.ReadAllText(Path.Combine(directory, RuntimeLoginCredentialValidator.ArtifactPath(runtime)!)), "the previous credential stays");
                }));
            }

            cases.Add(Case("current_login_each_harness", "Import current login copies each harness's default artifact (Gemini also its account list) and leaves the original untouched", TestTags.Positive, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-import-current");
                Dictionary<AgentRuntimeEnum, string> sources = new Dictionary<AgentRuntimeEnum, string>
                {
                    [AgentRuntimeEnum.ClaudeCode] = Path.Combine(kit.Root, ".claude", ".credentials.json"),
                    [AgentRuntimeEnum.Codex] = Path.Combine(kit.Root, ".codex", "auth.json"),
                    [AgentRuntimeEnum.Gemini] = Path.Combine(kit.Root, ".gemini", "oauth_creds.json"),
                    [AgentRuntimeEnum.Antigravity] = Path.Combine(kit.Root, ".gemini", "antigravity-cli", "antigravity-oauth-token"),
                    [AgentRuntimeEnum.Mux] = Path.Combine(kit.Root, ".mux", "endpoints.json")
                };
                RuntimeLoginHostTestKit.WriteFile(Path.Combine(kit.Root, ".claude", "settings.json"), "{\"hooks\":{}}");
                RuntimeLoginHostTestKit.WriteFile(Path.Combine(kit.Root, ".gemini", "google_accounts.json"), "{\"active\":\"foundation@example.org\"}");
                foreach (KeyValuePair<AgentRuntimeEnum, string> source in sources)
                {
                    AssertEqual(source.Value, kit.Operations.Importer.CurrentLoginPath(source.Key), source.Key + " default location");
                    RuntimeLoginHostTestKit.WriteFile(source.Value, _Documents[source.Key]);
                }

                foreach (KeyValuePair<AgentRuntimeEnum, string> source in sources)
                {
                    string directory = kit.LoginDirectory("current-" + source.Key);
                    await kit.Operations.Importer.ImportAsync(source.Key, "rlg_cur_" + source.Key, RuntimeLoginModeEnum.ConfigDirectory, directory, RuntimeLoginImportSourceEnum.CurrentLogin, null, ct).ConfigureAwait(false);
                    AssertEqual(_Documents[source.Key], File.ReadAllText(Path.Combine(directory, RuntimeLoginCredentialValidator.ArtifactPath(source.Key)!)), source.Key.ToString());
                    AssertEqual(_Documents[source.Key], File.ReadAllText(source.Value), source.Key + " original untouched");
                }

                string claude = kit.LoginDirectory("current-" + AgentRuntimeEnum.ClaudeCode);
                AssertFalse(File.Exists(Path.Combine(claude, "settings.json")), "settings and hooks are never copied");
                string gemini = kit.LoginDirectory("current-" + AgentRuntimeEnum.Gemini);
                AssertTrue(File.Exists(Path.Combine(gemini, ".gemini", "google_accounts.json")), "the Gemini account list comes along");

                kit.Environment["CODEX_HOME"] = Path.Combine(kit.Root, "elsewhere codex");
                AssertEqual(Path.Combine(kit.Root, "elsewhere codex", "auth.json"), kit.Operations.Importer.CurrentLoginPath(AgentRuntimeEnum.Codex), "CODEX_HOME is honored");
            }));

            cases.Add(Case("keyring_only_says_sign_in", "A current login kept only in an OS store is refused with 'sign in instead'; Cursor, OpenCode and Pi cannot be imported", TestTags.Negative, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-import-keyring");
                foreach (AgentRuntimeEnum runtime in new[] { AgentRuntimeEnum.Codex, AgentRuntimeEnum.Antigravity })
                {
                    string directory = kit.LoginDirectory("keyring-" + runtime);
                    NotSupportedException? error = null;
                    try { await kit.Operations.Importer.ImportAsync(runtime, "rlg_k_" + runtime, RuntimeLoginModeEnum.ConfigDirectory, directory, RuntimeLoginImportSourceEnum.CurrentLogin, null, ct).ConfigureAwait(false); }
                    catch (NotSupportedException ex) { error = ex; }
                    AssertNotNull(error, runtime.ToString());
                    AssertContains("Sign in instead", error!.Message);
                }

                foreach (AgentRuntimeEnum runtime in new[] { AgentRuntimeEnum.Cursor, AgentRuntimeEnum.OpenCode, AgentRuntimeEnum.Pi })
                {
                    string directory = kit.LoginDirectory("none-" + runtime);
                    await AssertThrowsAsync<NotSupportedException>(() => kit.Operations.Importer.ImportAsync(runtime, "rlg_n", RuntimeLoginModeEnum.ConfigDirectory, directory, RuntimeLoginImportSourceEnum.CurrentLogin, null, ct), runtime.ToString()).ConfigureAwait(false);
                }

                HarborRuntimeLoginImportResult reply = (HarborRuntimeLoginImportResult)await kit.Operations.HandleAsync(new HarborRuntimeLoginImportRequest
                {
                    RequestId = "req-k", LoginId = "rlg_k", Runtime = AgentRuntimeEnum.Codex, Mode = RuntimeLoginModeEnum.ConfigDirectory,
                    ConfigDirectory = kit.LoginDirectory("keyring-reply"), Source = RuntimeLoginImportSourceEnum.CurrentLogin
                }, ct).ConfigureAwait(false);
                AssertFalse(reply.Success);
                AssertEqual(RuntimeLoginHostErrorEnum.Unsupported, reply.ErrorKind);
            }));

            cases.Add(Case("claude_keychain_paths", "On a Keychain host the freshest default item is imported into the file and the login's scoped item", TestTags.Positive, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-import-keychain", useKeychain: true);
                string older = "{\"claudeAiOauth\":{\"accessToken\":\"old-access\",\"refreshToken\":\"old-refresh\",\"expiresAt\":1800000000000}}";
                RuntimeLoginHostTestKit.WriteFile(Path.Combine(kit.Root, ".claude", ".credentials.json"), older);
                kit.Keychain.Items[ClaudeCredentialStore.DefaultServiceName] = _Documents[AgentRuntimeEnum.ClaudeCode];

                string directory = kit.LoginDirectory("claude-keychain");
                RuntimeLoginImportOutcome outcome = await kit.Operations.Importer.ImportAsync(AgentRuntimeEnum.ClaudeCode, "rlg_kc", RuntimeLoginModeEnum.ConfigDirectory, directory, RuntimeLoginImportSourceEnum.CurrentLogin, null, ct).ConfigureAwait(false);
                AssertTrue(outcome.WroteKeychainItem);
                AssertEqual(_Documents[AgentRuntimeEnum.ClaudeCode], File.ReadAllText(Path.Combine(directory, ".credentials.json")), "the fresher Keychain copy wins");
                AssertEqual(_Documents[AgentRuntimeEnum.ClaudeCode], kit.Keychain.Items[ClaudeCredentialStore.ServiceName(directory)], "scoped item written");
                AssertEqual(_Documents[AgentRuntimeEnum.ClaudeCode], kit.Keychain.Items[ClaudeCredentialStore.DefaultServiceName], "the default item is untouched");
                AssertEqual(older, File.ReadAllText(Path.Combine(kit.Root, ".claude", ".credentials.json")), "the default file is untouched");

                kit.Keychain.RejectWrites = true;
                string second = kit.LoginDirectory("claude-keychain-2");
                RuntimeLoginImportOutcome rejected = await kit.Operations.Importer.ImportAsync(AgentRuntimeEnum.ClaudeCode, "rlg_kc2", RuntimeLoginModeEnum.ConfigDirectory, second, RuntimeLoginImportSourceEnum.CurrentLogin, null, ct).ConfigureAwait(false);
                AssertFalse(rejected.WroteKeychainItem);
                AssertContains("restores it from the imported file", rejected.Warning ?? "");
                AssertTrue(File.Exists(Path.Combine(second, ".credentials.json")), "the file is still imported");
            }));

            cases.Add(Case("links_rejected", "A source file or login directory that passes through a symbolic link is refused and the link target is untouched", TestTags.Negative, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-import-links");
                string real = RuntimeLoginHostTestKit.WriteFile(Path.Combine(kit.Root, "real", "credential.json"), _Documents[AgentRuntimeEnum.Codex]);
                string linkFile = Path.Combine(kit.Root, "link.json");
                bool fileLink;
                try { File.CreateSymbolicLink(linkFile, real); fileLink = true; }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { fileLink = false; }
                string directory = kit.LoginDirectory("codex-links");
                if (fileLink)
                    await AssertThrowsAsync<IOException>(() => kit.Operations.Importer.ImportAsync(AgentRuntimeEnum.Codex, "rlg_l", RuntimeLoginModeEnum.ConfigDirectory, directory, RuntimeLoginImportSourceEnum.CredentialFile, linkFile, ct), "source link").ConfigureAwait(false);

                string targetReal = kit.LoginDirectory("target-real");
                string targetLink = Path.Combine(kit.Platform.ManagedRoot, "target-link");
                if (RuntimeLoginProbeSuite.TryCreateDirectoryLink(targetLink, targetReal))
                {
                    await AssertThrowsAsync<IOException>(() => kit.Operations.Importer.ImportAsync(AgentRuntimeEnum.Codex, "rlg_l2", RuntimeLoginModeEnum.ConfigDirectory, targetLink, RuntimeLoginImportSourceEnum.CredentialFile, real, ct), "target link").ConfigureAwait(false);
                    AssertFalse(File.Exists(Path.Combine(targetReal, "auth.json")), "nothing written through the link");
                }

                AssertEqual(_Documents[AgentRuntimeEnum.Codex], File.ReadAllText(real), "link target untouched");
            }));

            cases.Add(Case("lease_and_modes", "Import is refused while the login is in use, for host default and API-key logins, without a directory, and for a relative path", TestTags.Negative, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-import-lease");
                string source = RuntimeLoginHostTestKit.WriteFile(Path.Combine(kit.Root, "c.json"), _Documents[AgentRuntimeEnum.Codex]);
                string directory = kit.LoginDirectory("codex-lease");
                using (await kit.Leases.AcquireSharedAsync("rlg_busy", ct).ConfigureAwait(false))
                {
                    await AssertThrowsAsync<RuntimeLoginBusyException>(() => kit.Operations.Importer.ImportAsync(AgentRuntimeEnum.Codex, "rlg_busy", RuntimeLoginModeEnum.ConfigDirectory, directory, RuntimeLoginImportSourceEnum.CredentialFile, source, ct), "busy").ConfigureAwait(false);
                    HarborRuntimeLoginImportResult reply = (HarborRuntimeLoginImportResult)await kit.Operations.HandleAsync(new HarborRuntimeLoginImportRequest
                    {
                        RequestId = "req-busy", LoginId = "rlg_busy", Runtime = AgentRuntimeEnum.Codex, ConfigDirectory = directory, Source = RuntimeLoginImportSourceEnum.CredentialFile, Path = source
                    }, ct).ConfigureAwait(false);
                    AssertEqual(RuntimeLoginHostErrorEnum.Busy, reply.ErrorKind);
                }

                AssertFalse(File.Exists(Path.Combine(directory, "auth.json")), "nothing imported while busy");
                await AssertThrowsAsync<ArgumentException>(() => kit.Operations.Importer.ImportAsync(AgentRuntimeEnum.Codex, "rlg_m", RuntimeLoginModeEnum.HostDefault, null, RuntimeLoginImportSourceEnum.CredentialFile, source, ct), "host default").ConfigureAwait(false);
                await AssertThrowsAsync<ArgumentException>(() => kit.Operations.Importer.ImportAsync(AgentRuntimeEnum.Codex, "rlg_m", RuntimeLoginModeEnum.ApiKey, directory, RuntimeLoginImportSourceEnum.CredentialFile, source, ct), "api key").ConfigureAwait(false);
                await AssertThrowsAsync<ArgumentException>(() => kit.Operations.Importer.ImportAsync(AgentRuntimeEnum.Codex, "rlg_m", RuntimeLoginModeEnum.ConfigDirectory, null, RuntimeLoginImportSourceEnum.CredentialFile, source, ct), "no directory").ConfigureAwait(false);
                await AssertThrowsAsync<ArgumentException>(() => kit.Operations.Importer.ImportAsync(AgentRuntimeEnum.Codex, "rlg_m", RuntimeLoginModeEnum.ConfigDirectory, directory, RuntimeLoginImportSourceEnum.CredentialFile, "relative/c.json", ct), "relative path").ConfigureAwait(false);
                await AssertThrowsAsync<FileNotFoundException>(() => kit.Operations.Importer.ImportAsync(AgentRuntimeEnum.Codex, "rlg_m", RuntimeLoginModeEnum.ConfigDirectory, directory, RuntimeLoginImportSourceEnum.CredentialFile, Path.Combine(kit.Root, "missing.json"), ct), "missing file").ConfigureAwait(false);

                await kit.Operations.Importer.ImportAsync(AgentRuntimeEnum.Codex, "rlg_busy", RuntimeLoginModeEnum.ConfigDirectory, directory, RuntimeLoginImportSourceEnum.CredentialFile, source, ct).ConfigureAwait(false);
                AssertTrue(kit.Leases.TryAcquireExclusive("rlg_busy", out IDisposable? after), "the exclusive lease is released");
                after!.Dispose();
            }));

            cases.Add(Case("shape_rules", "Minimum shapes: Codex API key accepted, a missing refresh token or a wrong token type refused, empty Mux endpoints refused, oversize refused", TestTags.Negative, ct =>
            {
                RuntimeLoginCredentialValidator.Validate(AgentRuntimeEnum.Codex, "{\"OPENAI_API_KEY\":\"synthetic\"}");
                AssertThrows<InvalidDataException>(() => RuntimeLoginCredentialValidator.Validate(AgentRuntimeEnum.ClaudeCode, "{\"claudeAiOauth\":{\"accessToken\":\"t\"}}"), "no refresh");
                AssertThrows<InvalidDataException>(() => RuntimeLoginCredentialValidator.Validate(AgentRuntimeEnum.Codex, "{\"tokens\":{\"access_token\":123,\"refresh_token\":123}}"), "wrong type");
                AssertThrows<InvalidDataException>(() => RuntimeLoginCredentialValidator.Validate(AgentRuntimeEnum.Mux, "{\"endpoints\":[]}"), "empty endpoints");
                AssertThrows<InvalidDataException>(() => RuntimeLoginCredentialValidator.Validate(AgentRuntimeEnum.Antigravity, "{\"auth_method\":\"other\",\"token\":{\"access_token\":\"a\",\"refresh_token\":\"r\"}}"), "unknown auth method");
                AssertThrows<InvalidDataException>(() => RuntimeLoginCredentialValidator.Validate(AgentRuntimeEnum.Codex, new string('x', RuntimeLoginCredentialValidator.MaxCredentialBytes + 1)), "oversize");
                AssertThrows<InvalidDataException>(() => RuntimeLoginCredentialValidator.Validate(AgentRuntimeEnum.Codex, "[1,2]"), "array");
                return Task.CompletedTask;
            }));

            return new TestSuiteDescriptor(
                suiteId: "Services.RuntimeLoginImport",
                displayName: "Runtime Login Import",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: "Services.RuntimeLoginImport",
                caseId: caseId,
                displayName: displayName,
                executeAsync: body,
                tags: new List<string> { tag });
        }

        #endregion
    }
}
