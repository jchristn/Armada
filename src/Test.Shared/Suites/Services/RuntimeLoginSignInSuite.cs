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
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Runtimes.Logins;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Sign-in guidance (ML-3.5, ML-3.9, ML-3.13, UX2-T20): the managed directory assigned under the host's data directory
    /// and never created by showing commands (the command creates it owner-only when it runs), commands per shell and host OS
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
                Armada.Client.Models.I18nCatalog catalog = Armada.Client.ArmadaJson.Deserialize<Armada.Client.Models.I18nCatalog>(File.ReadAllText(Path.Combine(root, "src", "Armada.Core", "Resources", "i18n", "armada.json")))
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

            cases.Add(Case("managed_directory_and_variables", "Sign-in assigns <ManagedRoot>/<id> without creating it and sets the planner's variables for each harness", TestTags.Positive, async ct =>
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
                AssertFalse(reply.CreatedDirectory, "showing sign-in commands creates nothing");
                AssertFalse(Directory.Exists(expected), "the directory is created when the sign-in runs");
                AssertEqual(RuntimeLoginSignInBuilder.ShellsFor(RuntimeLoginPlatforms.CurrentPlatform())[0], reply.Commands[0].Shell, "preferred shell first");
                AssertContains(CreateStep(reply.Commands[0].Shell), reply.Commands[0].Command, "the command creates the missing directory first");
                AssertContains("CLAUDE_CONFIG_DIR", reply.Commands[0].Command);
                AssertContains("CLAUDE_SECURESTORAGE_CONFIG_DIR", reply.Commands[0].Command);
                AssertContains("--email", reply.Commands[0].Command);

                HarborRuntimeLoginSignInResult again = (HarborRuntimeLoginSignInResult)await kit.Operations.HandleAsync(new HarborRuntimeLoginSignInRequest
                {
                    RequestId = "req-s2", LoginId = "rlg_signin1", Runtime = AgentRuntimeEnum.ClaudeCode, Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = expected
                }, ct).ConfigureAwait(false);
                AssertFalse(again.CreatedDirectory, "an existing directory is kept");
                AssertFalse(Directory.Exists(expected), "asking again still creates nothing");
                kit.Platform.CreatePrivateDirectory(expected);
                HarborRuntimeLoginSignInResult existing = (HarborRuntimeLoginSignInResult)await kit.Operations.HandleAsync(new HarborRuntimeLoginSignInRequest
                {
                    RequestId = "req-s3", LoginId = "rlg_signin1", Runtime = AgentRuntimeEnum.ClaudeCode, Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = expected
                }, ct).ConfigureAwait(false);
                AssertFalse(existing.Commands[0].Command.Contains(CreateStep(existing.Commands[0].Shell), StringComparison.Ordinal), "an existing directory needs no create step");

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

            cases.Add(Case("showing_sign_in_commands_creates_no_directory", "UX2-T20: showing a login's sign-in commands writes nothing on the host, neither the login directory nor the managed root", TestTags.Positive, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-signin-nowrite");
                string managedRoot = Path.Combine(kit.Root, "data", "logins");
                List<string> before = Directory.GetFileSystemEntries(kit.Root, "*", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal).ToList();
                foreach (AgentRuntimeEnum runtime in new[] { AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex, AgentRuntimeEnum.Gemini, AgentRuntimeEnum.OpenCode, AgentRuntimeEnum.Pi, AgentRuntimeEnum.Antigravity })
                {
                    HarborRuntimeLoginSignInResult reply = (HarborRuntimeLoginSignInResult)await kit.Operations.HandleAsync(new HarborRuntimeLoginSignInRequest
                    {
                        RequestId = "req-nowrite-" + runtime, LoginId = "rlg_nowrite_" + runtime.ToString().ToLowerInvariant(), Runtime = runtime, Name = "work@example.net",
                        Mode = RuntimeLoginModeEnum.ConfigDirectory, ManagedRoot = managedRoot
                    }, ct).ConfigureAwait(false);
                    AssertTrue(reply.Success, runtime + ": " + reply.Error);
                    AssertFalse(reply.CreatedDirectory, runtime + " reports nothing created");
                    AssertTrue(reply.Commands.Count > 0, runtime + " has commands");
                    foreach (RuntimeLoginShellCommand command in reply.Commands)
                        AssertContains(CreateStep(command.Shell), command.Command, runtime + " " + command.Shell + " creates the directory when it runs");
                }

                List<string> after = Directory.GetFileSystemEntries(kit.Root, "*", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal).ToList();
                AssertEqual(String.Join("\n", before), String.Join("\n", after), "nothing was written under the host");
                AssertFalse(Directory.Exists(managedRoot), "the managed root is not created");
            }));

            cases.Add(Case("posix_command_creates_missing_directory_owner_only", "The POSIX command for a missing directory creates it 0700 and then runs the CLI with the directory", TestTags.Process, async ct =>
            {
                if (OperatingSystem.IsWindows() || !File.Exists("/bin/sh")) return;
                string root = RuntimeLoginTestKit.NewRoot("armada-signin-mkdir");
                FakeLoginCli fake = FakeLoginCli.Create("claude", "", "", 0);
                try
                {
                    string directory = Path.Combine(root, "data " + _TrickyName, "logins", "rlg_new");
                    RuntimeLoginSignInCommand command = new RuntimeLoginSignInCommand { Executable = fake.Path, CreateDirectory = directory };
                    command.Variables.Add(new KeyValuePair<string, string>("CLAUDE_CONFIG_DIR", directory));
                    command.Arguments.Add("auth");
                    command.Arguments.Add("login");
                    string text = RuntimeLoginSignInBuilder.RenderFor(command, HostShellEnum.Posix)!;
                    ProcessStartInfo start = new ProcessStartInfo("/bin/sh") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                    start.ArgumentList.Add("-c");
                    start.ArgumentList.Add(text);
                    using (Process process = Process.Start(start)!)
                    {
                        Task<string> stderr = process.StandardError.ReadToEndAsync(ct);
                        await process.StandardOutput.ReadToEndAsync(ct).ConfigureAwait(false);
                        await process.WaitForExitAsync(ct).ConfigureAwait(false);
                        AssertEqual(0, process.ExitCode, "exit: " + await stderr.ConfigureAwait(false));
                    }

                    AssertTrue(Directory.Exists(directory), "the command created the directory");
                    AssertEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(directory), "0700");
                    AssertEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(Path.GetDirectoryName(directory)!), "missing parents are 0700 too");
                    AssertEqual(directory, fake.LastEnvironment("CLAUDE_CONFIG_DIR"), "the CLI got the directory");
                }
                finally
                {
                    fake.Dispose();
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
            }));

            cases.Add(Case("cmd_metacharacters_after_embedded_quote_are_escaped", "ML-13.7: a cmd argument with a double quote cannot end the command; &, |, <, >, ^ and parentheses that cmd would read as unquoted are caret-escaped", TestTags.Negative, ct =>
            {
                string quoted = RuntimeLoginShellQuoting.Cmd("a\"&calc&\"b@example.com");
                AssertEqual("\"a\\\"^&calc^&\\\"b@example.com\"", quoted);
                AssertNoUnquotedCmdMeta(quoted);
                foreach (string value in new[] { "x\" | more", "x\" > out.txt", "x\" < in.txt", "x\" ^& y", "(x\") & (y" })
                    AssertNoUnquotedCmdMeta(RuntimeLoginShellQuoting.Cmd(value));

                RuntimeLoginSignInCommand command = new RuntimeLoginSignInCommand { Executable = "claude", CreateDirectory = "C:\\Users\\a b & c (d)\\rlg_x" };
                command.Variables.Add(new KeyValuePair<string, string>("CLAUDE_CONFIG_DIR", "C:\\Users\\a b & c (d)\\rlg_x"));
                command.Arguments.Add("auth");
                command.Arguments.Add("x\" & del /q * & \"y");
                string text = RuntimeLoginSignInBuilder.RenderFor(command, HostShellEnum.Cmd)!;
                AssertNotNull(text);
                AssertNoUnquotedCmdMeta(text.Substring(text.IndexOf("claude", StringComparison.Ordinal)));
                AssertContains("(if not exist \"C:\\Users\\a b & c (d)\\rlg_x\" mkdir \"C:\\Users\\a b & c (d)\\rlg_x\") && ", text, "the create step keeps the path inside quotes");
                return Task.CompletedTask;
            }));

            cases.Add(Case("email_hint_only_for_plain_addresses", "ML-13.7: a login name that is email-shaped but carries quotes, spaces or shell characters is not passed as --email", TestTags.Negative, ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-signin-emailhint");
                foreach (string name in new[] { "a\"b@example.com", "a`id`@example.com", "a$(id)@example.com", "a;b@example.com", "a&b@example.com", "a|b@example.com" })
                {
                    RuntimeLoginSignInCommand? command = kit.Operations.SignIn.Describe(AgentRuntimeEnum.ClaudeCode, name, RuntimeLoginModeEnum.HostDefault, null);
                    AssertEqual("auth login", String.Join(" ", command!.Arguments), name + " is not an argument");
                    AssertFalse(RuntimeLoginSignInBuilder.NotesFor(AgentRuntimeEnum.ClaudeCode, name, RuntimeLoginModeEnum.HostDefault, HostPlatformEnum.MacOs).Any(n => n.Contains("--email", StringComparison.Ordinal)), name + " gets no hint note");
                }

                RuntimeLoginSignInCommand? plain = kit.Operations.SignIn.Describe(AgentRuntimeEnum.ClaudeCode, "o'brien+work@example.org", RuntimeLoginModeEnum.HostDefault, null);
                AssertEqual("auth login --email o'brien+work@example.org", String.Join(" ", plain!.Arguments));
                return Task.CompletedTask;
            }));

            cases.Add(Case("posix_and_powershell_keep_shell_metacharacters_literal", "ML-13.7: a login directory with quotes, $, backticks, ; and & is created and passed unchanged by sh and pwsh, and nothing in it runs", TestTags.Process, async ct =>
            {
                if (OperatingSystem.IsWindows()) return;
                string? pwsh = CliExecutableResolver.Default.Find("pwsh");
                List<HostShellEnum> shells = new List<HostShellEnum>();
                if (File.Exists("/bin/sh")) shells.Add(HostShellEnum.Posix);
                if (pwsh != null) shells.Add(HostShellEnum.PowerShell);
                foreach (HostShellEnum shell in shells)
                {
                    string root = RuntimeLoginTestKit.NewRoot("armada-signin-meta");
                    FakeLoginCli fake = FakeLoginCli.Create("claude", "", "", 0);
                    try
                    {
                        string hostile = "a b 'q' \"d\" $HOME ${HOME} `touch PWNED1` $(touch PWNED2); touch PWNED3 & touch PWNED4 | x";
                        string directory = Path.Combine(root, hostile, "rlg_x");
                        RuntimeLoginSignInCommand command = new RuntimeLoginSignInCommand { Executable = fake.Path, CreateDirectory = directory };
                        command.Variables.Add(new KeyValuePair<string, string>("CLAUDE_CONFIG_DIR", directory));
                        command.Arguments.Add("auth");
                        command.Arguments.Add("login");
                        string text = RuntimeLoginSignInBuilder.RenderFor(command, shell)!;
                        ProcessStartInfo start = shell == HostShellEnum.Posix
                            ? new ProcessStartInfo("/bin/sh")
                            : new ProcessStartInfo(pwsh!);
                        start.UseShellExecute = false;
                        start.CreateNoWindow = true;
                        start.RedirectStandardOutput = true;
                        start.RedirectStandardError = true;
                        start.WorkingDirectory = root;
                        if (shell == HostShellEnum.PowerShell)
                        {
                            start.ArgumentList.Add("-NoProfile");
                            start.ArgumentList.Add("-NonInteractive");
                            start.ArgumentList.Add("-Command");
                        }
                        else
                        {
                            start.ArgumentList.Add("-c");
                        }

                        start.ArgumentList.Add(text);
                        using (Process process = Process.Start(start)!)
                        {
                            Task<string> stderr = process.StandardError.ReadToEndAsync(ct);
                            await process.StandardOutput.ReadToEndAsync(ct).ConfigureAwait(false);
                            await process.WaitForExitAsync(ct).ConfigureAwait(false);
                            AssertEqual(0, process.ExitCode, shell + " exit: " + await stderr.ConfigureAwait(false));
                        }

                        AssertTrue(Directory.Exists(directory), shell + " created the directory with its exact name");
                        AssertEqual(directory, fake.LastEnvironment("CLAUDE_CONFIG_DIR"), shell + " carried the directory unchanged");
                        for (int i = 1; i <= 4; i++)
                            AssertFalse(File.Exists(Path.Combine(root, "PWNED" + i)), shell + " ran nothing from the path (PWNED" + i + ")");
                    }
                    finally
                    {
                        fake.Dispose();
                        RuntimeLoginTestKit.DeleteRoot(root);
                    }
                }
            }));

            cases.Add(Case("default_managed_root_follows_the_data_directory", "UX2-T20: the default managed root resolves under the host's data directory; an explicit root is used as written", TestTags.Positive, ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-signin-root");
                string dataDirectory = Path.Combine(kit.Root, "armada-data");
                string underData = Path.Combine(Path.GetFullPath(dataDirectory), "logins");
                AssertEqual(underData, RuntimeLoginHost.ManagedRootFor(kit.Platform, RuntimeLoginSettings.DefaultManagedRoot, dataDirectory), "the default goes under the data directory");
                AssertEqual(underData, RuntimeLoginHost.ManagedRootFor(kit.Platform, null, dataDirectory), "a blank root is the default");
                string explicitRoot = Path.Combine(kit.Root, "elsewhere");
                AssertEqual(explicitRoot, RuntimeLoginHost.ManagedRootFor(kit.Platform, explicitRoot, dataDirectory), "an explicit root wins over the data directory");
                AssertEqual(explicitRoot, RuntimeLoginHost.ManagedRootFor(kit.Platform, kit.Root + "/./elsewhere", dataDirectory), "a root is written the way the host writes paths");
                AssertEqual(Path.Combine(kit.Root, ".armada", "logins"), RuntimeLoginHost.ManagedRootFor(kit.Platform, RuntimeLoginSettings.DefaultManagedRoot, null), "with no data directory the default expands from the home directory");
                AssertTrue(RuntimeLoginSettings.IsDefaultManagedRoot(RuntimeLoginSettings.DefaultManagedRoot));
                AssertTrue(RuntimeLoginSettings.IsDefaultManagedRoot(" "));
                AssertTrue(RuntimeLoginSettings.IsDefaultManagedRoot(new RuntimeLoginSettings().ManagedRoot), "the setting's default is the default text");
                AssertFalse(RuntimeLoginSettings.IsDefaultManagedRoot(explicitRoot));
                AssertFalse(Directory.Exists(underData), "resolving creates nothing");
                return Task.CompletedTask;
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
                WindowsCommandPrompt.SetArguments(start, new List<string>(shellArguments) { text! });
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

        private static void AssertNoUnquotedCmdMeta(string text)
        {
            bool inQuotes = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                    continue;
                }

                if (inQuotes) continue;
                if (c == '^')
                {
                    i++;
                    continue;
                }

                if ("&|<>()".IndexOf(c) >= 0) throw new AssertionException("cmd would read '" + c + "' at " + i + " as a metacharacter: " + text);
            }
        }

        private static string CreateStep(HostShellEnum shell)
        {
            if (shell == HostShellEnum.PowerShell) return "New-Item -ItemType Directory -Force -Path ";
            if (shell == HostShellEnum.Cmd) return "(if not exist \"";
            return "(umask 077 && mkdir -p ";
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
