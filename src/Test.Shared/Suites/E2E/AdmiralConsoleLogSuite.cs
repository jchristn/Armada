namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Settings;
    using Armada.Onboarding.Settings;
    using Armada.Onboarding;
    using Armada.Proxy.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// An Admiral whose standard output is not a terminal (Docker, systemd, launchd) still prints its log lines there, and so
    /// do the Proxy and the Onboarding service. The tests that kill an Admiral at such a line say so when it never came.
    /// </summary>
    public sealed class AdmiralConsoleLogSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.AdmiralConsoleLog";
        private const int ServiceStartTimeoutMs = 60000;
        private const int LogLineTimeoutMs = 15000;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "The log lines of an Admiral, a Proxy and an Onboarding service whose output is redirected", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "redirected_output_has_log_lines", "An Admiral with redirected output prints its log lines, without color codes", ct => RedirectedAsync(true, ct),
                    tags: new List<string> { TestTags.Positive, TestTags.EndToEnd }),
                new TestCaseDescriptor(SuiteId, "redirected_output_without_syslog", "An Admiral without syslog servers prints its log lines too", ct => RedirectedAsync(false, ct),
                    tags: new List<string> { TestTags.Positive, TestTags.EndToEnd }),
                new TestCaseDescriptor(SuiteId, "never_killed_says_so", "A test Admiral that was to be killed, and got ready or exited instead, fails with an error that says so", NeverKilledAsync,
                    tags: new List<string> { TestTags.Negative, TestTags.EndToEnd }),
                new TestCaseDescriptor(SuiteId, "proxy_redirected_output_has_log_lines", "A Proxy with redirected output prints its log lines, without color codes", ct => ProxyAsync(true, ct),
                    tags: new List<string> { TestTags.Positive, TestTags.EndToEnd }),
                new TestCaseDescriptor(SuiteId, "proxy_redirected_output_without_syslog", "A Proxy without syslog servers prints its log lines too", ct => ProxyAsync(false, ct),
                    tags: new List<string> { TestTags.Positive, TestTags.EndToEnd }),
                new TestCaseDescriptor(SuiteId, "onboarding_redirected_output_says_it_waits", "An Onboarding service with redirected output says that it waits for its database, without color codes", OnboardingAsync,
                    tags: new List<string> { TestTags.Positive, TestTags.EndToEnd })
            });
        }

        #endregion

        #region Private-Methods

        private static async Task RedirectedAsync(bool syslog, CancellationToken ct)
        {
            string directory = TestTemp.NewDirectory("consolelog");
            try
            {
                using IsolatedTestDatabase database = await IsolatedTestDatabase.CreateAsync("consolelog", directory, ct).ConfigureAwait(false);
                ArmadaSettings settings = SettingsFor(database, directory);
                AssertTrue(settings.SyslogServers.Count > 0, "a syslog server is the default, and the logger is made in another way without one");
                if (!syslog) settings.SyslogServers.Clear();

                using UpgradeAdmiralProcess admiral = await UpgradeAdmiralProcess.StartAsync(settings).ConfigureAwait(false);
                string output = admiral.Output;
                AssertContains("Admiral running on port " + settings.AdmiralPort, output, "the capture sees what the Admiral prints itself");
                AssertContains("[Program] starting Admiral on port " + settings.AdmiralPort, output, "its first log line");
                AssertContains("applying migration v1:", output, "the log lines of the database");
                AssertFalse(output.Contains('\u001b'), "no color codes outside a terminal");
            }
            finally
            {
                TestTemp.TryDelete(directory);
            }
        }

        private static async Task NeverKilledAsync(CancellationToken ct)
        {
            const int noSuchMigration = 999999;
            const string neverKilled = "The Admiral was never killed: it did not print \"applying migration v999999:\". ";
            string directory = TestTemp.NewDirectory("neverkilled");
            try
            {
                using IsolatedTestDatabase database = await IsolatedTestDatabase.CreateAsync("neverkilled", directory, ct).ConfigureAwait(false);
                ArmadaSettings settings = SettingsFor(database, directory);
                string ready = await FailureAsync(settings, noSuchMigration, true).ConfigureAwait(false);
                AssertContains(neverKilled + "It got ready.", ready, "every migration ran and none was the chosen one");
                AssertContains("Admiral running on port " + settings.AdmiralPort, ready, "the error shows the output");

                await File.WriteAllTextAsync(settings.SettingsFilePath, "{ not json", ct).ConfigureAwait(false);
                AssertContains(neverKilled + "It exited by itself with code ", await FailureAsync(settings, noSuchMigration, false).ConfigureAwait(false), "it ended before any migration");
                string plain = await FailureAsync(settings, null, false).ConfigureAwait(false);
                AssertContains("The Admiral did not get ready. It exited by itself with code ", plain, "no kill was asked for");
                AssertFalse(plain.Contains("never killed", StringComparison.Ordinal), "so the error does not speak of one");
            }
            finally
            {
                TestTemp.TryDelete(directory);
            }
        }

        private static async Task ProxyAsync(bool syslog, CancellationToken ct)
        {
            string directory = TestTemp.NewDirectory("proxyconsolelog");
            try
            {
                ProxySettings settings = new ProxySettings
                {
                    DataDirectory = directory,
                    LogDirectory = Path.Combine(directory, "logs"),
                    Hostname = "127.0.0.1",
                    Port = TestPorts.Reserve(1)[0],
                    Password = Guid.NewGuid().ToString("N")
                };
                AssertTrue(settings.SyslogServers.Count > 0, "a syslog server is the default, and the logger is made in another way without one");
                if (!syslog) settings.SyslogServers.Clear();
                string path = Path.Combine(directory, "proxysettings.json");
                await File.WriteAllTextAsync(path, JsonSerializer.Serialize(settings), ct).ConfigureAwait(false);

                await PrintsAsync(typeof(Armada.Proxy.Program).Assembly.Location, directory, path,
                    "Proxy running on http://127.0.0.1:" + settings.Port, "[Program] starting Proxy on port " + settings.Port, ct).ConfigureAwait(false);
            }
            finally
            {
                TestTemp.TryDelete(directory);
            }
        }

        private static async Task OnboardingAsync(CancellationToken ct)
        {
            string directory = TestTemp.NewDirectory("onboardingconsolelog");
            try
            {
                int[] ports = TestPorts.Reserve(2);
                OnboardingSettings settings = new OnboardingSettings { Hostname = "127.0.0.1", Port = ports[0] };
                settings.Database.Type = Armada.Onboarding.Enums.DatabaseTypeEnum.Postgresql;
                settings.Database.ConnectionString = "Host=127.0.0.1;Port=" + ports[1] + ";Database=none;Username=none;Password=none";
                string path = Path.Combine(directory, "onboarding.json");
                await File.WriteAllTextAsync(path, JsonSerializer.Serialize(settings, OnboardingJson.Indented), ct).ConfigureAwait(false);

                await PrintsAsync(typeof(Armada.Onboarding.Program).Assembly.Location, directory, path,
                    " Onboarding v", "[Program] waiting for the database: ", ct).ConfigureAwait(false);
            }
            finally
            {
                TestTemp.TryDelete(directory);
            }
        }

        // Runs a service with redirected output and a home of its own until it printed both lines, ended, or the time is up.
        private static async Task PrintsAsync(string assembly, string directory, string settingsPath, string own, string logged, CancellationToken ct)
        {
            ProcessStartInfo info = new ProcessStartInfo("dotnet")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = directory
            };
            foreach (string argument in new[] { "exec", assembly, "--config", settingsPath }) info.ArgumentList.Add(argument);
            foreach (string name in info.Environment.Keys.Where(k => k.StartsWith("ARMADA_", StringComparison.OrdinalIgnoreCase)).ToList()) info.Environment.Remove(name);
            string home = Path.Combine(directory, "process-home");
            Directory.CreateDirectory(home);
            foreach (string name in new[] { "HOME", "USERPROFILE", "XDG_DATA_HOME", "XDG_CONFIG_HOME", "XDG_CACHE_HOME" }) info.Environment[name] = home;
            // .NET itself drops colors when the output is redirected, unless these are set: with them, only the logger's setting does.
            info.Environment["DOTNET_SYSTEM_CONSOLE_ALLOW_ANSI_COLOR_REDIRECTION"] = "1";
            info.Environment["TERM"] = "xterm-256color";

            StringBuilder captured = new StringBuilder();
            string Output()
            {
                lock (captured) return captured.ToString();
            }

            void OnLine(string? line)
            {
                if (line == null) return;
                lock (captured) captured.AppendLine(line);
            }

            using Process process = new Process { StartInfo = info };
            Task<bool> PrintedAsync(string text, int timeoutMs)
            {
                return LiveServerSetup.WaitUntilAsync(() =>
                {
                    ct.ThrowIfCancellationRequested();
                    return Task.FromResult(process.HasExited || Output().Contains(text, StringComparison.Ordinal));
                }, timeoutMs);
            }

            process.OutputDataReceived += (sender, e) => OnLine(e.Data);
            process.ErrorDataReceived += (sender, e) => OnLine(e.Data);
            AssertTrue(process.Start(), "the service process started");
            try
            {
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                await PrintedAsync(own, ServiceStartTimeoutMs).ConfigureAwait(false);
                await PrintedAsync(logged, LogLineTimeoutMs).ConfigureAwait(false);
            }
            finally
            {
                if (!process.HasExited) process.Kill();
                process.WaitForExit(10000);
            }

            string output = Output();
            AssertContains(own, output, "the capture sees what the service prints itself");
            AssertContains(logged, output, "its log line");
            AssertFalse(output.Contains('\u001b'), "no color codes outside a terminal");
        }

        private static async Task<string> FailureAsync(ArmadaSettings settings, int? killAtVersion, bool save)
        {
            try
            {
                using UpgradeAdmiralProcess admiral = await UpgradeAdmiralProcess.StartAsync(settings, killAtVersion, save).ConfigureAwait(false);
            }
            catch (TimeoutException ex)
            {
                return ex.Message;
            }

            throw new AssertionException("the start was to fail, and did not");
        }

        private static ArmadaSettings SettingsFor(IsolatedTestDatabase database, string directory)
        {
            ArmadaSettings settings = new ArmadaSettings { DataDirectory = directory, Database = database.Settings };
            settings.SettingsFilePath = Path.Combine(directory, "settings.json");
            settings.LogDirectory = Path.Combine(directory, "logs");
            settings.DocksDirectory = Path.Combine(directory, "docks");
            settings.ReposDirectory = Path.Combine(directory, "repos");
            settings.UsageCapture.Enabled = false;
            settings.Rest.Hostname = "127.0.0.1";
            if (database.Type == DatabaseTypeEnum.Sqlite) settings.DatabasePath = database.SqlitePath!;
            return settings;
        }

        #endregion
    }
}
