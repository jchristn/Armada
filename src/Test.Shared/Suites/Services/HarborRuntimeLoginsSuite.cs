namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes;
    using Armada.Runtimes.Logins;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Runtime logins in split mode (ML-2.7): the additive launch request fields, the <c>runtime-logins</c> capability,
    /// Harbor-side resolution in <see cref="LocalHarborJobRunner"/> against a fake harness, the typed error code for a
    /// login the Harbor cannot use, and the Admiral refusing to send a bound captain to a Harbor without the capability; and
    /// the Harbor app's Logins view (ML-10.2, ML-10.3): the sign-in terminal per OS (checked as data, never opened) and the
    /// join of this host's discovery with the Admiral's records.
    /// </summary>
    public sealed class HarborRuntimeLoginsSuite : IArmadaTestSuite
    {
        #region Public-Methods

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("launch_fields_additive", "Login fields round-trip, and a 1.5.0 launch without them reads as no login", TestTags.Positive, ct =>
            {
                HarborLaunchRequest request = new HarborLaunchRequest { JobId = "j1", Runtime = "Codex", LoginId = "rlg_a", LoginMode = "ConfigDirectory", LoginConfigDirectory = TestLoginPaths.HostForm("codex-a") };
                string json = JsonSerializer.Serialize<HarborMessage>(request);
                HarborLaunchRequest back = (HarborLaunchRequest)JsonSerializer.Deserialize<HarborMessage>(json)!;
                AssertEqual("rlg_a", back.LoginId);
                AssertEqual(RuntimeLoginModeEnum.ConfigDirectory, back.LoginModeType);
                AssertEqual(TestLoginPaths.HostForm("codex-a"), back.LoginConfigDirectory, "the path travels as the host wrote it");
                HarborLaunchRequest old = (HarborLaunchRequest)JsonSerializer.Deserialize<HarborMessage>("{\"type\":\"launch\",\"JobId\":\"j2\",\"Runtime\":\"Codex\"}")!;
                AssertNull(old.LoginId);
                AssertNull(old.LoginModeType);
                AssertNull(new HarborLaunchRequest { LoginMode = "Bogus" }.LoginModeType, "unknown mode reads as null");
                return Task.CompletedTask;
            }));

            cases.Add(Case("capability_advertised", "This build's Harbor advertises runtime-logins and an Admiral expects it", TestTags.Positive, ct =>
            {
                AssertEqual("runtime-logins", HarborCapabilityFlags.RuntimeLogins);
                AssertTrue(HarborCapabilityFlags.Advertised.Contains(HarborCapabilityFlags.RuntimeLogins));
                AssertTrue(HarborCapabilityFlags.All.Contains(HarborCapabilityFlags.RuntimeLogins));
                List<HarborCapability> advertised = new List<HarborCapability>();
                HarborCapabilityFlags.AddAdvertised(advertised);
                AssertTrue(HarborCapabilityFlags.Supports(advertised, HarborCapabilityFlags.RuntimeLogins));
                AssertTrue(HarborCapabilityFlags.Missing(new List<HarborCapability>()).Contains(HarborCapabilityFlags.RuntimeLogins), "a 1.5.0 Harbor lacks it");
                return Task.CompletedTask;
            }));

            cases.Add(Case("error_code_additive", "A Harbor error carries the runtime login code additively", TestTags.Positive, ct =>
            {
                HarborError error = new HarborError { JobId = "j1", Message = "no directory", Code = HarborError.RuntimeLoginUnavailableCode };
                HarborError back = (HarborError)JsonSerializer.Deserialize<HarborMessage>(JsonSerializer.Serialize<HarborMessage>(error))!;
                AssertEqual(HarborError.RuntimeLoginUnavailableCode, back.Code);
                HarborError old = (HarborError)JsonSerializer.Deserialize<HarborMessage>("{\"type\":\"error\",\"JobId\":\"j\",\"Message\":\"m\"}")!;
                AssertNull(old.Code);
                return Task.CompletedTask;
            }));

            cases.Add(Case("bind_harbor_request", "The Harbor binds the request's login to the runtime, clears it for a launch without one, and refuses an unknown mode", TestTags.Positive, ct =>
            {
                ClaudeCodeRuntime runtime = new ClaudeCodeRuntime(RuntimeLoginTestKit.QuietLogging());
                HarborLaunchRequest request = new HarborLaunchRequest { Runtime = "ClaudeCode", LoginId = "rlg_h", LoginMode = "ConfigDirectory", LoginConfigDirectory = TestLoginPaths.HostForm("c") };
                RuntimeLogin? login = RuntimeLoginBinding.BindHarborRequest(runtime, request, AgentRuntimeEnum.ClaudeCode);
                AssertEqual("rlg_h", runtime.Login?.Id);
                AssertEqual(TestLoginPaths.HostForm("c"), login?.ConfigDirectory);
                AssertNull(login?.HarborId, "on the Harbor the login is local");
                RuntimeLoginBinding.BindHarborRequest(runtime, new HarborLaunchRequest { Runtime = "ClaudeCode" }, AgentRuntimeEnum.ClaudeCode);
                AssertNull(runtime.Login, "cleared");
                AssertThrows<RuntimeLoginUnavailableException>(() => RuntimeLoginBinding.BindHarborRequest(runtime, new HarborLaunchRequest { LoginId = "rlg_h", LoginMode = "Nope" }, AgentRuntimeEnum.ClaudeCode));
                return Task.CompletedTask;
            }));

            cases.Add(Case("job_runner_applies_login", "LocalHarborJobRunner resolves the login directory on the Harbor host and launches the harness against it", TestTags.Process, async ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-harbor-login");
                try
                {
                    string record = Path.Combine(root, "record.txt");
                    string harness = EnvironmentEchoHarness.Write(Path.Combine(root, "bin"), "codex", record);
                    string loginDirectory = Path.Combine(root, "logins", "codex-a");
                    Directory.CreateDirectory(loginDirectory);
                    string work = Path.Combine(root, "work");
                    Directory.CreateDirectory(work);

                    AgentRuntimeFactory factory = new AgentRuntimeFactory(RuntimeLoginTestKit.QuietLogging());
                    factory.Override(AgentRuntimeEnum.Codex, () => new CodexRuntime(RuntimeLoginTestKit.QuietLogging()) { ExecutablePath = harness });
                    LocalHarborJobRunner runner = new LocalHarborJobRunner(RuntimeLoginTestKit.QuietLogging(), factory);
                    HarborLaunchRequest request = new HarborLaunchRequest
                    {
                        JobId = "job-" + Guid.NewGuid().ToString("N"),
                        Runtime = "Codex",
                        WorkingDirectory = work,
                        Prompt = "say hi",
                        LoginId = "rlg_harbor_codex",
                        LoginMode = "ConfigDirectory",
                        LoginConfigDirectory = loginDirectory + Path.DirectorySeparatorChar
                    };
                    TaskCompletionSource<int> exited = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
                    await runner.StartAsync(request, null, pid => { }, (stream, data) => { }, code => exited.TrySetResult(code), ct).ConfigureAwait(false);
                    AssertTrue(await Task.WhenAny(exited.Task, Task.Delay(30000, ct)).ConfigureAwait(false) == exited.Task, "the harness exited");
                    EnvironmentEchoRecord echo = await EnvironmentEchoHarness.ReadAsync(record, ct).ConfigureAwait(false);
                    AssertEqual(Path.GetFullPath(loginDirectory), echo.Get("CODEX_HOME"), "CODEX_HOME is the login directory resolved on the Harbor");

                    HarborLaunchRequest missing = new HarborLaunchRequest
                    {
                        JobId = "job-" + Guid.NewGuid().ToString("N"),
                        Runtime = "Codex",
                        WorkingDirectory = work,
                        Prompt = "say hi",
                        LoginId = "rlg_harbor_missing",
                        LoginMode = "ConfigDirectory",
                        LoginConfigDirectory = Path.Combine(root, "logins", "gone")
                    };
                    await AssertThrowsAsync<RuntimeLoginUnavailableException>(() => runner.StartAsync(missing, null, pid => { }, (stream, data) => { }, code => { }, ct), "a missing directory is a typed refusal on the Harbor").ConfigureAwait(false);
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
            }));

            cases.Add(Case("admiral_refuses_harbor_without_capability", "A bound captain is never sent to a Harbor that lacks runtime-logins; a host default login still is", TestTags.Negative, async ct =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborConnectionManager manager = new HarborConnectionManager(new HarborService(testDb.Driver, RuntimeLoginTestKit.QuietLogging()), RuntimeLoginTestKit.QuietLogging(), null);
                RemoteAgentRuntime runtime = new RemoteAgentRuntime(manager, "hbr_old", AgentRuntimeEnum.ClaudeCode);
                RuntimeLoginBinding.Bind(runtime, null, new RuntimeLogin { Runtime = AgentRuntimeEnum.ClaudeCode, HarborId = "hbr_old", ConfigDirectory = TestLoginPaths.HostForm("a") });
                RuntimeLoginUnavailableException? refused = null;
                try { await runtime.StartAsync("/work", "hi", token: ct).ConfigureAwait(false); }
                catch (RuntimeLoginUnavailableException ex) { refused = ex; }
                AssertNotNull(refused, "refused before anything is sent");
                AssertContains(HarborCapabilityFlags.RuntimeLogins, refused!.Message);
                AssertThrows<RuntimeLoginUnavailableException>(() => RuntimeLoginBinding.Bind(runtime, null, new RuntimeLogin { Runtime = AgentRuntimeEnum.ClaudeCode, HarborId = "hbr_new", ConfigDirectory = TestLoginPaths.HostForm("x") }), "a login on another Harbor");
                AssertThrows<RuntimeLoginUnavailableException>(() => RuntimeLoginBinding.Bind(runtime, null, new RuntimeLogin { Runtime = AgentRuntimeEnum.ClaudeCode, ConfigDirectory = TestLoginPaths.HostForm("x") }), "an Admiral-host login on a Harbor");
            }));

            cases.Add(Case("terminal_plan_per_os", "Sign in builds Terminal (macOS script), Windows Terminal then PowerShell, and the first Linux terminal, quoting every value", TestTags.Positive, ct =>
            {
                string macDirectory = "/Users/a b/.armada/logins/it's $(touch pwned)";
                RuntimeLoginTerminalPlan mac = RuntimeLoginTerminalBuilder.Build(HostPlatformEnum.MacOs, macDirectory, SignInCommand(macDirectory), "/Users/a b/.armada-harbor/launchers/", "sign-in-claudecode-abc");
                AssertEqual("/Users/a b/.armada-harbor/launchers/sign-in-claudecode-abc.command", mac.ScriptPath);
                string quoted = "'/Users/a b/.armada/logins/it'\\''s $(touch pwned)'";
                AssertStartsWith("#!/bin/sh\ncd " + quoted + " || exit 1\nCLAUDE_CONFIG_DIR=" + quoted + " claude auth login --email personal@example.com\n", mac.ScriptContents!);
                AssertContains("read -r answer", mac.ScriptContents!, "the window waits so the outcome can be read");
                AssertEqual(1, mac.Launches.Count);
                AssertEqual("open", mac.Launches[0].FileName);
                AssertEqual("-a|Terminal|" + mac.ScriptPath, String.Join("|", mac.Launches[0].Arguments));
                AssertNull(mac.Launches[0].RawArguments, "arguments are passed one by one");
                AssertTrue(mac.Launches[0].WaitForExitMs > 0, "a missing Terminal is reported");

                string winDirectory = "C:\\Users\\a b\\.armada\\logins\\it's";
                RuntimeLoginTerminalPlan windows = RuntimeLoginTerminalBuilder.Build(HostPlatformEnum.Windows, winDirectory, SignInCommand(winDirectory), "C:\\Users\\a b\\.armada-harbor\\launchers", "sign-in-claudecode-abc");
                AssertNull(windows.ScriptPath, "nothing is written on Windows");
                AssertEqual(2, windows.Launches.Count);
                AssertEqual("wt.exe", windows.Launches[0].FileName);
                AssertEqual("-d", windows.Launches[0].Arguments[0]);
                AssertEqual(winDirectory, windows.Launches[0].Arguments[1], "the folder is one argument");
                AssertEqual("powershell.exe", windows.Launches[1].FileName);
                AssertTrue(windows.Launches[1].UseShellExecute, "PowerShell gets a window of its own");
                List<string> psArguments = windows.Launches[1].Arguments;
                AssertEqual("-NoExit", psArguments[0]);
                AssertEqual("-EncodedCommand", psArguments[1]);
                string decoded = System.Text.Encoding.Unicode.GetString(Convert.FromBase64String(psArguments[2]));
                AssertStartsWith("Set-Location -LiteralPath 'C:\\Users\\a b\\.armada\\logins\\it''s'\n$env:CLAUDE_CONFIG_DIR = 'C:\\Users\\a b\\.armada\\logins\\it''s'; claude auth login --email 'personal@example.com'\n", decoded);
                AssertEqual(psArguments[2], windows.Launches[0].Arguments[windows.Launches[0].Arguments.Count - 1], "both terminals run the same script");
                RuntimeLoginTerminalPlan semicolon = RuntimeLoginTerminalBuilder.Build(HostPlatformEnum.Windows, "C:\\a;b", SignInCommand("C:\\a;b"), "C:\\l", "n");
                AssertEqual("powershell.exe", semicolon.Launches[0].FileName, "Windows Terminal reads ';' as a separator, so it is skipped");

                string linuxDirectory = "/home/a/.armada/logins/work";
                RuntimeLoginTerminalPlan linux = RuntimeLoginTerminalBuilder.Build(HostPlatformEnum.Linux, linuxDirectory, SignInCommand(linuxDirectory), "/home/a/.armada-harbor/launchers", "n");
                AssertNull(linux.ScriptPath);
                List<string> names = new List<string>();
                foreach (Armada.Core.Hosting.ShellLaunch launch in linux.Launches)
                {
                    names.Add(launch.FileName);
                    AssertNull(launch.RawArguments, launch.FileName + " gets its arguments one by one");
                    int count = launch.Arguments.Count;
                    AssertEqual("sh", launch.Arguments[count - 3], launch.FileName);
                    AssertEqual("-c", launch.Arguments[count - 2], launch.FileName);
                    AssertStartsWith("cd /home/a/.armada/logins/work || exit 1\nCLAUDE_CONFIG_DIR=/home/a/.armada/logins/work claude auth login", launch.Arguments[count - 1], launch.FileName);
                    AssertEqual(linuxDirectory, launch.WorkingDirectory, launch.FileName);
                }

                AssertEqual("x-terminal-emulator,gnome-terminal,konsole,xterm", String.Join(",", names), "tried in this order");
                AssertEqual("--", linux.Launches[1].Arguments[1], "gnome-terminal takes the command after --");

                AssertThrows<PlatformNotSupportedException>(() => RuntimeLoginTerminalBuilder.Build(HostPlatformEnum.Unknown, "/x", SignInCommand("/x"), "/l", "n"), "unknown platform");
                AssertThrows<ArgumentException>(() => RuntimeLoginTerminalBuilder.Build(HostPlatformEnum.MacOs, "/x", SignInCommand("/x"), "/l", "../escape"), "launcher name with a path");
                return Task.CompletedTask;
            }));

            cases.Add(Case("terminal_launcher_never_opens_in_tests", "Sign in creates the login directory, writes an owner-only macOS script with no secret, and refuses API-key, Mux and desktop-less hosts", TestTags.Positive, ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-terminal");
                List<List<Armada.Core.Hosting.ShellLaunch>> started = new List<List<Armada.Core.Hosting.ShellLaunch>>();
                string launchers = Path.Combine(kit.Root, "launchers");
                RuntimeLoginTerminalLauncher launcher = new RuntimeLoginTerminalLauncher(kit.Operations, launchers)
                {
                    Starter = launches => { started.Add(launches); return null; },
                    DesktopCheck = () => null
                };

                string directory = kit.LoginDirectory("personal", false);
                RuntimeLoginTerminalOutcome opened = launcher.OpenSignIn(AgentRuntimeEnum.ClaudeCode, "personal@example.com", RuntimeLoginModeEnum.ConfigDirectory, directory);
                AssertTrue(opened.Opened, opened.Error);
                AssertEqual(1, started.Count, "one start request, faked");
                AssertTrue(Directory.Exists(directory), "the login directory is created");
                AssertEqual(directory, opened.WorkingDirectory);
                AssertContains("CLAUDE_CONFIG_DIR", opened.Command!);
                AssertContains(OperatingSystem.IsWindows() ? "--email 'personal@example.com'" : "--email personal@example.com", opened.Command!, "PowerShell reads a bare @ as an operator, so it is quoted there");
                string name = RuntimeLoginTerminalLauncher.LauncherName(AgentRuntimeEnum.ClaudeCode, RuntimeLoginModeEnum.ConfigDirectory, directory);
                AssertTrue(System.Text.RegularExpressions.Regex.IsMatch(name, "^sign-in-claudecode-[0-9a-f]{12}$"), name);
                AssertEqual("sign-in-codex-default", RuntimeLoginTerminalLauncher.LauncherName(AgentRuntimeEnum.Codex, RuntimeLoginModeEnum.HostDefault, null));
                if (OperatingSystem.IsMacOS())
                {
                    string script = Path.Combine(launchers, name + ".command");
                    AssertTrue(File.Exists(script), "the launcher script is written");
                    AssertEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(script), "owner-only and executable");
                    string text = File.ReadAllText(script);
                    AssertContains(directory, text);
                    AssertFalse(text.Contains("token", StringComparison.OrdinalIgnoreCase) || text.Contains("apiKey", StringComparison.OrdinalIgnoreCase), "no credential in the script");
                }
                else
                {
                    AssertFalse(Directory.Exists(launchers), "nothing is written off macOS");
                }

                RuntimeLoginTerminalOutcome hostDefault = launcher.OpenSignIn(AgentRuntimeEnum.ClaudeCode, null, RuntimeLoginModeEnum.HostDefault, null);
                AssertTrue(hostDefault.Opened, hostDefault.Error);
                AssertEqual(kit.Platform.HomeDirectory, hostDefault.WorkingDirectory, "a host default login starts in the home directory");
                AssertFalse(hostDefault.Command!.Contains("CLAUDE_CONFIG_DIR", StringComparison.Ordinal), "the host default sets no login variable");

                started.Clear();
                RuntimeLoginTerminalOutcome apiKey = launcher.OpenSignIn(AgentRuntimeEnum.ClaudeCode, null, RuntimeLoginModeEnum.ApiKey, directory);
                AssertFalse(apiKey.Opened);
                AssertContains("API-key", apiKey.Error!);
                RuntimeLoginTerminalOutcome mux = launcher.OpenSignIn(AgentRuntimeEnum.Mux, null, RuntimeLoginModeEnum.ConfigDirectory, directory);
                AssertFalse(mux.Opened);
                AssertContains("Mux", mux.Error!);
                RuntimeLoginTerminalOutcome noDirectory = launcher.OpenSignIn(AgentRuntimeEnum.Codex, null, RuntimeLoginModeEnum.ConfigDirectory, null);
                AssertFalse(noDirectory.Opened);
                AssertEqual(0, started.Count, "nothing starts for a refused sign-in");

                launcher.DesktopCheck = () => "This Harbor has no desktop session.";
                RuntimeLoginTerminalOutcome headless = launcher.OpenSignIn(AgentRuntimeEnum.Codex, null, RuntimeLoginModeEnum.ConfigDirectory, directory);
                AssertFalse(headless.Opened);
                AssertContains("no desktop session", headless.Error!);
                AssertContains("CODEX_HOME", headless.Command!, "the command is still returned so it can be copied");
                AssertEqual(0, started.Count, "nothing starts without a desktop");

                launcher.DesktopCheck = () => null;
                launcher.Starter = launches => "No terminal could be started (xterm: not found).";
                RuntimeLoginTerminalOutcome failed = launcher.OpenSignIn(AgentRuntimeEnum.Codex, null, RuntimeLoginModeEnum.ConfigDirectory, directory);
                AssertFalse(failed.Opened);
                AssertContains("xterm: not found", failed.Error!);
                return Task.CompletedTask;
            }));

            cases.Add(Case("local_inventory_merge", "The Logins view joins this host's candidates with the Admiral's records by harness and directory, and warns only for logins Armada uses", TestTags.Positive, ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-inventory-merge");
                string claudeA = kit.LoginDirectory("claude-a");
                string codexB = kit.LoginDirectory("codex-b");
                List<RuntimeLoginCandidate> candidates = new List<RuntimeLoginCandidate>
                {
                    new RuntimeLoginCandidate { Runtime = AgentRuntimeEnum.Codex, Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = codexB, Status = RuntimeLoginStatusEnum.SignedIn, AccountEmail = "codex-b@example.com" },
                    new RuntimeLoginCandidate { Runtime = AgentRuntimeEnum.ClaudeCode, Mode = RuntimeLoginModeEnum.HostDefault, Status = RuntimeLoginStatusEnum.SignedIn, AccountEmail = "personal@example.com", AccountPlan = "max" },
                    new RuntimeLoginCandidate { Runtime = AgentRuntimeEnum.ClaudeCode, Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = claudeA, Status = RuntimeLoginStatusEnum.SignedOut },
                    new RuntimeLoginCandidate { Runtime = AgentRuntimeEnum.Gemini, Mode = RuntimeLoginModeEnum.HostDefault, Status = RuntimeLoginStatusEnum.SignedOut }
                };
                List<RuntimeLogin> tracked = new List<RuntimeLogin>
                {
                    new RuntimeLogin { Id = "rlg_default", Name = "Personal", Runtime = AgentRuntimeEnum.ClaudeCode, Mode = RuntimeLoginModeEnum.HostDefault, Status = RuntimeLoginStatusEnum.SignedIn },
                    new RuntimeLogin { Id = "rlg_found", Name = "Foundation", Runtime = AgentRuntimeEnum.ClaudeCode, Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = OperatingSystem.IsLinux() ? claudeA : claudeA.ToUpperInvariant(), Status = RuntimeLoginStatusEnum.SignedIn, AccountEmail = "foundation@example.org" },
                    new RuntimeLogin { Id = "rlg_away", Name = "Codex A", Runtime = AgentRuntimeEnum.Codex, Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = Path.Combine(kit.Root, "elsewhere"), Status = RuntimeLoginStatusEnum.Expired, AccountEmail = "codex-a@example.com", Active = false }
                };

                List<RuntimeLoginLocalEntry> entries = RuntimeLoginLocalInventory.Merge(candidates, tracked, kit.Platform);
                AssertEqual(5, entries.Count, "four candidates and one record discovery did not find");
                List<string> order = new List<string>();
                foreach (RuntimeLoginLocalEntry entry in entries) order.Add(RuntimeLoginLocalInventory.RuntimeName(entry.Runtime) + ":" + entry.Label);
                AssertEqual("Claude Code:Personal,Claude Code:Foundation,Codex:Codex A,Codex:codex-b@example.com,Gemini:Host default", String.Join(",", order), "by harness, host default first, then by label");

                AssertEqual("rlg_default", entries[0].LoginId, "host defaults match by harness");
                AssertEqual("personal@example.com", entries[0].AccountEmail);
                AssertEqual("rlg_found", entries[1].LoginId, "directories match under this host's case rules");
                AssertEqual(RuntimeLoginStatusEnum.SignedOut, entries[1].Status, "this host's probe wins over the Admiral's record");
                AssertEqual("foundation@example.org", entries[1].AccountEmail, "the Admiral fills what the probe did not report");
                AssertNull(entries[2].LocalStatus, "a record discovery did not find is not probed by Merge");
                AssertEqual(RuntimeLoginStatusEnum.Expired, entries[2].Status, "the Admiral's status until probed here");
                AssertFalse(entries[2].Active);
                AssertFalse(entries[3].IsTracked);
                AssertTrue(entries[4].NeedsSignIn && !entries[4].WarnsWhenSignedOut, "an installed harness never signed in does not warn");

                AssertEqual("2 logins are signed out", RuntimeLoginLocalInventory.SignedOutWarning(entries));
                entries[2].LocalStatus = RuntimeLoginStatusEnum.SignedIn;
                AssertEqual("Claude Code login Foundation is signed out", RuntimeLoginLocalInventory.SignedOutWarning(entries));
                entries[1].LocalStatus = RuntimeLoginStatusEnum.SignedIn;
                AssertNull(RuntimeLoginLocalInventory.SignedOutWarning(entries), "no warning when every used login is signed in");
                return Task.CompletedTask;
            }));

            cases.Add(Case("local_inventory_scan", "A scan discovers the managed root and probes, on this host, a tracked login that lives elsewhere", TestTags.Positive, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-inventory-scan");
                string managed = kit.LoginDirectory("mux-a");
                RuntimeLoginHostTestKit.WriteFile(Path.Combine(managed, "endpoints.json"), "{}");
                string elsewhere = Path.Combine(kit.Root, "elsewhere-mux");
                RuntimeLoginHostTestKit.WriteFile(Path.Combine(elsewhere, "endpoints.json"), "{}");
                List<RuntimeLogin> tracked = new List<RuntimeLogin>
                {
                    new RuntimeLogin { Id = "rlg_mux", Name = "Mux elsewhere", Runtime = AgentRuntimeEnum.Mux, Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = elsewhere, Status = RuntimeLoginStatusEnum.SignedOut }
                };

                RuntimeLoginLocalInventory inventory = new RuntimeLoginLocalInventory(kit.Operations);
                List<RuntimeLoginLocalEntry> entries = await inventory.ScanAsync(null, tracked, 0, ct).ConfigureAwait(false);
                AssertEqual(2, entries.Count, "no CLI is installed, so no host default appears");
                RuntimeLoginLocalEntry away = entries.Find(e => e.LoginId == "rlg_mux")!;
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, away.LocalStatus, "probed here");
                AssertNotNull(away.ProbedUtc);
                RuntimeLoginLocalEntry found = entries.Find(e => !e.IsTracked)!;
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, found.Status);
                AssertNull(RuntimeLoginLocalInventory.SignedOutWarning(entries));

                List<RuntimeLoginLocalEntry> offline = await inventory.ScanAsync(null, null, 0, ct).ConfigureAwait(false);
                AssertEqual(1, offline.Count, "without the Admiral only this host's view is shown");
            }));

            return new TestSuiteDescriptor(
                suiteId: "Services.HarborRuntimeLogins",
                displayName: "Harbor Runtime Logins",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static RuntimeLoginSignInCommand SignInCommand(string directory)
        {
            RuntimeLoginSignInCommand command = new RuntimeLoginSignInCommand { Executable = "claude" };
            command.Variables.Add(new KeyValuePair<string, string>("CLAUDE_CONFIG_DIR", directory));
            command.Arguments.Add("auth");
            command.Arguments.Add("login");
            command.Arguments.Add("--email");
            command.Arguments.Add("personal@example.com");
            return command;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: "Services.HarborRuntimeLogins",
                caseId: caseId,
                displayName: displayName,
                executeAsync: body,
                tags: new List<string> { tag });
        }

        #endregion
    }
}
