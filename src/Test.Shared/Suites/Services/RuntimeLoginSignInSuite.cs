namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes;
    using Armada.Runtimes.Logins;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Sign-in guidance (ML-3.5, ML-3.9, ML-3.13): the managed directory created owner-only, commands per shell and host OS
    /// with the preferred shell first, quoting of paths with spaces, quotes and non-ASCII characters (checked by running the
    /// command in a real shell against a fake CLI where the shell exists), the Claude email hint, and the notes for Codex,
    /// Antigravity and the browser account. No real CLI runs.
    /// </summary>
    public sealed class RuntimeLoginSignInSuite : IArmadaTestSuite
    {
        #region Private-Members

        private static readonly string _TrickyName = "Jos\u00e9 O'Brien logins \u65e5\u672c";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("shell_order_per_os", "Windows offers PowerShell then cmd; macOS and Linux offer POSIX sh then PowerShell", TestTags.Positive, ct =>
            {
                AssertEqual(HostShellEnum.PowerShell, RuntimeLoginSignInBuilder.ShellsFor(HostPlatformEnum.Windows)[0]);
                AssertEqual(HostShellEnum.Cmd, RuntimeLoginSignInBuilder.ShellsFor(HostPlatformEnum.Windows)[1]);
                AssertEqual(HostShellEnum.Posix, RuntimeLoginSignInBuilder.ShellsFor(HostPlatformEnum.MacOs)[0]);
                AssertEqual(HostShellEnum.Posix, RuntimeLoginSignInBuilder.ShellsFor(HostPlatformEnum.Linux)[0]);
                AssertEqual(HostShellEnum.PowerShell, RuntimeLoginSignInBuilder.ShellsFor(HostPlatformEnum.Linux)[1]);
                return Task.CompletedTask;
            }));

            cases.Add(Case("quoting_text", "Values with spaces, single quotes and non-ASCII characters are quoted for each shell; cmd is omitted for a percent sign", TestTags.Positive, ct =>
            {
                RuntimeLoginSignInCommand command = new RuntimeLoginSignInCommand { Executable = "claude" };
                command.Variables.Add(new KeyValuePair<string, string>("CLAUDE_CONFIG_DIR", "/home/a/" + _TrickyName + "/rlg_x"));
                command.Arguments.Add("auth");
                command.Arguments.Add("login");

                string posix = RuntimeLoginSignInBuilder.RenderFor(command, HostShellEnum.Posix)!;
                AssertEqual("CLAUDE_CONFIG_DIR='/home/a/Jos\u00e9 O'\\''Brien logins \u65e5\u672c/rlg_x' claude auth login", posix);
                string powershell = RuntimeLoginSignInBuilder.RenderFor(command, HostShellEnum.PowerShell)!;
                AssertEqual("$env:CLAUDE_CONFIG_DIR = '/home/a/Jos\u00e9 O''Brien logins \u65e5\u672c/rlg_x'; claude auth login", powershell);

                RuntimeLoginSignInCommand windows = new RuntimeLoginSignInCommand { Executable = "codex" };
                windows.Variables.Add(new KeyValuePair<string, string>("CODEX_HOME", "C:\\Users\\a b\\.armada\\logins\\rlg_x"));
                windows.Arguments.Add("-c");
                windows.Arguments.Add("cli_auth_credentials_store=\"file\"");
                windows.Arguments.Add("login");
                AssertEqual("set \"CODEX_HOME=C:\\Users\\a b\\.armada\\logins\\rlg_x\" && codex -c \"cli_auth_credentials_store=\\\"file\\\"\" login", RuntimeLoginSignInBuilder.RenderFor(windows, HostShellEnum.Cmd));
                AssertEqual("$env:CODEX_HOME = 'C:\\Users\\a b\\.armada\\logins\\rlg_x'; codex -c 'cli_auth_credentials_store=\"file\"' login", RuntimeLoginSignInBuilder.RenderFor(windows, HostShellEnum.PowerShell));

                RuntimeLoginSignInCommand percent = new RuntimeLoginSignInCommand { Executable = "claude" };
                percent.Variables.Add(new KeyValuePair<string, string>("CLAUDE_CONFIG_DIR", "C:\\100%\\rlg_x"));
                AssertNull(RuntimeLoginSignInBuilder.RenderFor(percent, HostShellEnum.Cmd), "cmd cannot carry %");
                List<string> notes = new List<string>();
                List<RuntimeLoginShellCommand> rendered = RuntimeLoginSignInBuilder.Render(percent, HostPlatformEnum.Windows, notes);
                AssertEqual(1, rendered.Count, "only PowerShell");
                AssertEqual(HostShellEnum.PowerShell, rendered[0].Shell);
                AssertTrue(notes.Any(n => n.Contains("Use PowerShell", StringComparison.Ordinal)), "the omission is explained");

                RuntimeLoginSignInCommand quotedExe = new RuntimeLoginSignInCommand { Executable = "/opt/my tools/claude" };
                AssertEqual("& '/opt/my tools/claude'", RuntimeLoginSignInBuilder.RenderFor(quotedExe, HostShellEnum.PowerShell));
                return Task.CompletedTask;
            }));

            cases.Add(Case("posix_round_trip", "The POSIX command run by /bin/sh hands the fake CLI the exact directory and email", TestTags.Process, async ct =>
            {
                if (OperatingSystem.IsWindows() || !File.Exists("/bin/sh")) return;
                await RoundTripAsync(HostShellEnum.Posix, "/bin/sh", new List<string> { "-c" }, _TrickyName, ct).ConfigureAwait(false);
            }));

            cases.Add(Case("powershell_round_trip", "The PowerShell command run by pwsh hands the fake CLI the exact directory and email (skipped without pwsh)", TestTags.Process, async ct =>
            {
                string? pwsh = CliExecutableResolver.Default.Find("pwsh");
                if (pwsh == null) return;
                await RoundTripAsync(HostShellEnum.PowerShell, pwsh, new List<string> { "-NoProfile", "-NonInteractive", "-Command" }, OperatingSystem.IsWindows() ? "a b (x) & y" : _TrickyName, ct).ConfigureAwait(false);
            }));

            cases.Add(Case("cmd_round_trip", "The cmd command run by cmd.exe hands the fake CLI the exact directory (Windows only)", TestTags.Process, async ct =>
            {
                if (!OperatingSystem.IsWindows()) return;
                string cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");
                await RoundTripAsync(HostShellEnum.Cmd, cmd, new List<string> { "/d", "/c" }, "a b (x) & y", ct).ConfigureAwait(false);
            }));

            cases.Add(Case("claude_email_hint_and_notes", "Claude adds --email for an email-shaped name only; notes say Armada never runs it and to confirm the account in the browser", TestTags.Positive, ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-signin-claude");
                RuntimeLoginSignInCommand? email = kit.Operations.SignIn.Describe(AgentRuntimeEnum.ClaudeCode, "personal@example.com", RuntimeLoginModeEnum.HostDefault, null);
                AssertNotNull(email);
                AssertEqual("auth login --email personal@example.com", String.Join(" ", email!.Arguments));
                RuntimeLoginSignInCommand? plain = kit.Operations.SignIn.Describe(AgentRuntimeEnum.ClaudeCode, "Work account", RuntimeLoginModeEnum.HostDefault, null);
                AssertEqual("auth login", String.Join(" ", plain!.Arguments));
                AssertEqual(0, plain.Variables.Count, "a host default login sets no variables");

                List<string> notes = RuntimeLoginSignInBuilder.NotesFor(AgentRuntimeEnum.ClaudeCode, "personal@example.com", RuntimeLoginModeEnum.ConfigDirectory, HostPlatformEnum.MacOs);
                AssertTrue(notes.Any(n => n.Contains("does not run this command", StringComparison.Ordinal)));
                AssertTrue(notes.Any(n => n.Contains("Confirm the account in the browser", StringComparison.Ordinal)));
                AssertTrue(notes.Any(n => n.Contains("--email only fills in personal@example.com", StringComparison.Ordinal)));
                AssertTrue(RuntimeLoginSignInBuilder.NotesFor(AgentRuntimeEnum.Codex, "codex-a@example.com", RuntimeLoginModeEnum.ConfigDirectory, HostPlatformEnum.Linux).Any(n => n.Contains("--device-auth", StringComparison.Ordinal)));
                AssertTrue(RuntimeLoginSignInBuilder.NotesFor(AgentRuntimeEnum.Antigravity, "a", RuntimeLoginModeEnum.ConfigDirectory, HostPlatformEnum.Linux).Any(n => n.Contains("paste that code into the terminal", StringComparison.Ordinal)));
                return Task.CompletedTask;
            }));

            cases.Add(Case("notes_carry_keys_and_catalog_templates", "Every sign-in note has a stable key and an English template that the shared i18n catalog translates in every locale; Notes and NoteDetails agree, and an old host's English text is recognized (UX1-27)", TestTags.Positive, ct =>
            {
                string root = ApiSurfaceFiles.FindRepositoryRoot();
                Armada.Client.Models.I18nCatalog catalog = Armada.Client.ArmadaJson.Deserialize<Armada.Client.Models.I18nCatalog>(File.ReadAllText(Path.Combine(root, "src", "Armada.Server", "wwwroot", "i18n", "armada.json")))
                    ?? throw new AssertionException("catalog");
                AssertTrue(catalog.Locales.Count >= 8, "every maintained locale is present");
                List<string> missing = new List<string>();
                foreach (KeyValuePair<string, string> template in RuntimeLoginSignInNotes.Templates)
                {
                    AssertStartsWith("runtimeLogins.signIn.", template.Key, "key namespace");
                    AssertFalse(template.Value.Contains('\u2014'), template.Key + " has no em-dash");
                    foreach (KeyValuePair<string, Armada.Client.Models.I18nLocalePack> locale in catalog.Locales)
                    {
                        if (locale.Value.Phrases == null || !locale.Value.Phrases.TryGetValue(template.Value, out string? translated) || String.IsNullOrWhiteSpace(translated))
                            missing.Add(locale.Key + ": " + template.Key);
                        else
                            foreach (string placeholder in new[] { "{{runtime}}", "{{platform}}", "{{email}}" })
                                if (template.Value.Contains(placeholder, StringComparison.Ordinal) != translated.Contains(placeholder, StringComparison.Ordinal))
                                    missing.Add(locale.Key + ": " + template.Key + " placeholder " + placeholder);
                    }
                }
                AssertTrue(missing.Count == 0, "untranslated sign-in notes:\n" + String.Join("\n", missing));

                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-signin-keys");
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (AgentRuntimeEnum runtime in Enum.GetValues<AgentRuntimeEnum>())
                {
                    foreach (RuntimeLoginModeEnum mode in new[] { RuntimeLoginModeEnum.HostDefault, RuntimeLoginModeEnum.ApiKey })
                    {
                        RuntimeLoginSignIn signIn = kit.Operations.SignIn.Build("rlg_keys", runtime, "personal@example.com", mode, null);
                        AssertEqual(signIn.Notes.Count, signIn.NoteDetails.Count, runtime + " " + mode + ": one detail per note");
                        for (int i = 0; i < signIn.Notes.Count; i++)
                        {
                            RuntimeLoginSignInNote note = signIn.NoteDetails[i];
                            AssertNotNull(note.Key, runtime + " note " + i + " has a key");
                            AssertEqual(RuntimeLoginSignInNotes.Templates[note.Key!], note.Template, "template matches the key");
                            AssertEqual(signIn.Notes[i], note.Text, "the English text is the same as Notes");
                            AssertEqual(note.Text, RuntimeLoginSignInNotes.Fill(note.Template!, note.Parameters), "parameters fill the template");
                            seen.Add(note.Key!);
                        }
                    }
                }
                AssertTrue(seen.Contains(RuntimeLoginSignInNotes.ClaudeEmailHint), "Claude email hint keyed");
                AssertTrue(seen.Contains(RuntimeLoginSignInNotes.ApiKeyNoSignIn), "API key note keyed");
                RuntimeLoginSignInNote email = RuntimeLoginSignInBuilder.NoteDetailsFor(AgentRuntimeEnum.ClaudeCode, "personal@example.com", RuntimeLoginModeEnum.ConfigDirectory, HostPlatformEnum.MacOs)
                    .Single(n => n.Key == RuntimeLoginSignInNotes.ClaudeEmailHint);
                AssertEqual("personal@example.com", email.Parameters["email"], "the email is a parameter, not translated text");

                RuntimeLoginSignInNote recognized = RuntimeLoginSignInNotes.FromText(RuntimeLoginSignInNotes.Templates[RuntimeLoginSignInNotes.ConfirmAccount]);
                AssertEqual(RuntimeLoginSignInNotes.ConfirmAccount, recognized.Key, "an old Harbor's fixed English note is keyed");
                RuntimeLoginSignInNote unknown = RuntimeLoginSignInNotes.FromText("Something a newer host says.");
                AssertNull(unknown.Key, "unknown text keeps no key");
                AssertEqual("Something a newer host says.", unknown.Text, "and keeps its text");
                return Task.CompletedTask;
            }));

            cases.Add(Case("managed_directory_and_variables", "Sign-in creates <ManagedRoot>/<id> owner-only and sets the planner's variables for each harness", TestTags.Positive, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-signin-dir");
                string managedRoot = Path.Combine(kit.Root, "managed " + _TrickyName);
                HarborRuntimeLoginSignInRequest request = new HarborRuntimeLoginSignInRequest
                {
                    RequestId = "req-s1",
                    LoginId = "rlg_signin1",
                    Runtime = AgentRuntimeEnum.ClaudeCode,
                    Name = "personal@example.com",
                    Mode = RuntimeLoginModeEnum.ConfigDirectory,
                    ManagedRoot = managedRoot
                };
                HarborRuntimeLoginSignInResult reply = (HarborRuntimeLoginSignInResult)await kit.Operations.HandleAsync(request, ct).ConfigureAwait(false);
                AssertTrue(reply.Success, reply.Error);
                string expected = Path.Combine(kit.Platform.ResolveDirectory(managedRoot), "rlg_signin1");
                AssertEqual(expected, reply.ConfigDirectory);
                AssertTrue(reply.CreatedDirectory);
                AssertTrue(Directory.Exists(expected));
                if (!OperatingSystem.IsWindows())
                    AssertEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(expected), "0700");
                AssertEqual(RuntimeLoginSignInBuilder.ShellsFor(RuntimeLoginPlatforms.CurrentPlatform())[0], reply.Commands[0].Shell, "preferred shell first");
                AssertContains("CLAUDE_CONFIG_DIR", reply.Commands[0].Command);
                AssertContains("CLAUDE_SECURESTORAGE_CONFIG_DIR", reply.Commands[0].Command);
                AssertContains("--email", reply.Commands[0].Command);

                HarborRuntimeLoginSignInResult again = (HarborRuntimeLoginSignInResult)await kit.Operations.HandleAsync(new HarborRuntimeLoginSignInRequest
                {
                    RequestId = "req-s2", LoginId = "rlg_signin1", Runtime = AgentRuntimeEnum.ClaudeCode, Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = expected
                }, ct).ConfigureAwait(false);
                AssertFalse(again.CreatedDirectory, "an existing directory is kept");

                Dictionary<AgentRuntimeEnum, string> variables = new Dictionary<AgentRuntimeEnum, string>
                {
                    [AgentRuntimeEnum.Codex] = "CODEX_HOME",
                    [AgentRuntimeEnum.Gemini] = "GEMINI_CLI_HOME",
                    [AgentRuntimeEnum.Antigravity] = AntigravityLoginEnvironment.ForceFileTokenStorageVariable,
                    [AgentRuntimeEnum.Pi] = "PI_CODING_AGENT_DIR",
                    [AgentRuntimeEnum.OpenCode] = "XDG_DATA_HOME"
                };
                foreach (KeyValuePair<AgentRuntimeEnum, string> entry in variables)
                {
                    HarborRuntimeLoginSignInResult harness = (HarborRuntimeLoginSignInResult)await kit.Operations.HandleAsync(new HarborRuntimeLoginSignInRequest
                    {
                        RequestId = "req-" + entry.Key, LoginId = "rlg_" + entry.Key.ToString().ToLowerInvariant(), Runtime = entry.Key, Mode = RuntimeLoginModeEnum.ConfigDirectory
                    }, ct).ConfigureAwait(false);
                    AssertTrue(harness.Success, entry.Key + ": " + harness.Error);
                    AssertContains(entry.Value, harness.Commands[0].Command, entry.Key.ToString());
                    AssertTrue(harness.ConfigDirectory!.StartsWith(kit.Platform.ManagedRoot, StringComparison.Ordinal), "under the default managed root");
                }

                HarborRuntimeLoginSignInResult mux = (HarborRuntimeLoginSignInResult)await kit.Operations.HandleAsync(new HarborRuntimeLoginSignInRequest
                {
                    RequestId = "req-mux", LoginId = "rlg_mux", Runtime = AgentRuntimeEnum.Mux, Mode = RuntimeLoginModeEnum.ConfigDirectory
                }, ct).ConfigureAwait(false);
                AssertEqual(0, mux.Commands.Count, "Mux has no sign-in");
                AssertTrue(mux.Notes.Any(n => n.Contains("endpoints.json", StringComparison.Ordinal)));

                HarborRuntimeLoginSignInResult bad = (HarborRuntimeLoginSignInResult)await kit.Operations.HandleAsync(new HarborRuntimeLoginSignInRequest
                {
                    RequestId = "req-bad", LoginId = "../escape", Runtime = AgentRuntimeEnum.ClaudeCode, Mode = RuntimeLoginModeEnum.ConfigDirectory
                }, ct).ConfigureAwait(false);
                AssertFalse(bad.Success);
                AssertEqual(RuntimeLoginHostErrorEnum.InvalidRequest, bad.ErrorKind);
            }));

            cases.Add(Case("identity_rules", "Email-shaped names, mismatch warnings and duplicate warnings", TestTags.Positive, ct =>
            {
                AssertTrue(RuntimeLoginIdentity.IsEmailShaped("personal@example.com"));
                AssertFalse(RuntimeLoginIdentity.IsEmailShaped("Work account"));
                AssertNull(RuntimeLoginIdentity.MismatchWarning("personal@example.com", "PERSONAL@example.com"), "case does not matter");
                AssertContains("Signed in as work@example.net", RuntimeLoginIdentity.MismatchWarning("personal@example.com", "work@example.net") ?? "");
                AssertNull(RuntimeLoginIdentity.MismatchWarning("Work account", "work@example.net"), "a plain name is not compared");
                AssertContains("quotas are shared", RuntimeLoginIdentity.DuplicateWarning(new List<string> { "a" }));
                return Task.CompletedTask;
            }));

            return new TestSuiteDescriptor(
                suiteId: "Services.RuntimeLoginSignIn",
                displayName: "Runtime Login Sign-In",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task RoundTripAsync(HostShellEnum shell, string shellPath, List<string> shellArguments, string folderName, CancellationToken token)
        {
            string root = RuntimeLoginTestKit.NewRoot("armada-signin-shell");
            FakeLoginCli fake = FakeLoginCli.Create("claude", "", "", 0);
            try
            {
                string directory = Path.Combine(root, folderName, "rlg_x");
                RuntimeLoginSignInCommand command = new RuntimeLoginSignInCommand { Executable = fake.Path };
                command.Variables.Add(new KeyValuePair<string, string>("CLAUDE_CONFIG_DIR", directory));
                command.Arguments.Add("auth");
                command.Arguments.Add("login");
                command.Arguments.Add("--email");
                command.Arguments.Add("personal@example.com");
                string? text = RuntimeLoginSignInBuilder.RenderFor(command, shell);
                AssertNotNull(text, shell + " command");

                ProcessStartInfo start = new ProcessStartInfo(shellPath) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                foreach (string argument in shellArguments) start.ArgumentList.Add(argument);
                if (shell == HostShellEnum.Cmd) start.Arguments = String.Join(" ", shellArguments) + " \"" + text + "\"";
                else start.ArgumentList.Add(text!);
                using (Process process = Process.Start(start)!)
                {
                    Task<string> stderr = process.StandardError.ReadToEndAsync(token);
                    await process.StandardOutput.ReadToEndAsync(token).ConfigureAwait(false);
                    await process.WaitForExitAsync(token).ConfigureAwait(false);
                    AssertEqual(0, process.ExitCode, shell + " exit: " + await stderr.ConfigureAwait(false));
                }

                AssertEqual(directory, fake.LastEnvironment("CLAUDE_CONFIG_DIR"), shell + " carried the directory unchanged");
                AssertContains("personal@example.com", fake.LastArguments(), shell + " carried the email");
            }
            finally
            {
                fake.Dispose();
                RuntimeLoginTestKit.DeleteRoot(root);
            }
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: "Services.RuntimeLoginSignIn",
                caseId: caseId,
                displayName: displayName,
                executeAsync: body,
                tags: new List<string> { tag });
        }

        #endregion
    }
}
