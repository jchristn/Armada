namespace Test.Shared.Suites.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core.Harbor;
    using Armada.Harbor;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Leaving Harbor while it works (restart plan 1.6): the app asks before it quits with jobs running and says how many
    /// would stop, whichever way the quit came, and a headless Harbor logs a stop signal and stores what was running.
    /// </summary>
    public sealed class HarborQuitSuite : IArmadaTestSuite
    {
        private const string Suite = "Harbor.Quit";
        private const string Question = "{count, plural, one {One job is running on this computer and would stop.} other {# jobs are running on this computer and would stop.}} Work that is not finished may be lost or repeated.";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Async(Suite, "quit_without_jobs_does_not_ask", "With no job running, Quit quits at once and a platform shutdown goes on", async () =>
            {
                List<int> asked = new List<int>();
                int quits = 0;
                HarborQuitPrompt prompt = new HarborQuitPrompt(() => 0, jobs => { asked.Add(jobs); return Task.FromResult(false); }, () => quits++);
                AssertTrue(prompt.AllowShutdown(false), "the platform's Quit goes on");
                AssertEqual(0, quits, "the platform quits, not the prompt");
                await prompt.RequestAsync().ConfigureAwait(false);
                AssertEqual(1, quits, "quit");
                AssertEqual(0, asked.Count, "no question");
            }));

            cases.Add(TuiCase.Async(Suite, "quit_with_jobs_asks", "With jobs running, Quit asks with their number; staying keeps Harbor, agreeing quits", async () =>
            {
                HarborJobState state = ThreeJobs();
                List<int> asked = new List<int>();
                bool answer = false;
                int quits = 0;
                HarborQuitPrompt prompt = new HarborQuitPrompt(() => state.LiveJobIds().Count, jobs => { asked.Add(jobs); return Task.FromResult(answer); }, () => quits++);
                await prompt.RequestAsync().ConfigureAwait(false);
                AssertEqual("3", String.Join(",", asked), "asked with the number of jobs");
                AssertEqual(0, quits, "the person stayed");

                answer = true;
                await prompt.RequestAsync().ConfigureAwait(false);
                AssertEqual("3,3", String.Join(",", asked), "a later Quit asks again");
                AssertEqual(1, quits, "the person agreed");
                AssertTrue(prompt.AllowShutdown(false), "an agreed quit is not asked about again");
                AssertEqual(2, asked.Count, "no third question");
            }));

            cases.Add(TuiCase.Async(Suite, "platform_quit_asks_once", "Command-Q and the Dock's Quit are held back while the one question is open; the system's shutdown never is", async () =>
            {
                TaskCompletionSource<bool> answer = new TaskCompletionSource<bool>();
                int jobs = 2;
                int asked = 0;
                int quits = 0;
                HarborQuitPrompt prompt = new HarborQuitPrompt(() => jobs, count => { asked++; return answer.Task; }, () => quits++);
                AssertTrue(prompt.AllowShutdown(true), "the system shuts down");
                AssertEqual(0, asked, "a system shutdown asks nothing");
                AssertFalse(prompt.AllowShutdown(false), "held back");
                AssertFalse(prompt.AllowShutdown(false), "held back again");
                await prompt.RequestAsync().ConfigureAwait(false);
                jobs = 0;
                AssertFalse(prompt.AllowShutdown(false), "the open question is answered first");
                AssertEqual(1, asked, "one question");
                answer.SetResult(true);
                AssertTrue(SpinWait.SpinUntil(() => Volatile.Read(ref quits) == 1, TimeSpan.FromSeconds(10)), "quits after the answer");
            }));

            cases.Add(TuiCase.Sync(Suite, "every_quit_goes_through_the_question", "The app ends only through the quit prompt, from its own menu and from the platform", () =>
            {
                string source = File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), "src", "Armada.Harbor", "App.axaml.cs"));
                AssertEqual(1, Regex.Matches(source, @"\.(Try)?Shutdown\(").Count, "one call that ends the app");
                AssertContains("new HarborQuitPrompt(() => _Window.LiveJobIds().Count, AskToQuitAsync, () => desktop.Shutdown())", source, "the prompt owns it");
                AssertContains("desktop.ShutdownRequested += (sender, args) => args.Cancel = !_QuitPrompt.AllowShutdown(!OperatingSystem.IsMacOS());", source, "the platform's Quit");
                AssertTrue(Regex.IsMatch(source, @"case HarborMenuCommandEnum\.Quit:\s+_ = _QuitPrompt\?\.RequestAsync\(\);"), "the menu's Quit");
                AssertContains(Question, source, "the question this suite reads");
            }));

            cases.Add(TuiCase.Sync(Suite, "question_names_the_number", "The question says how many jobs would stop, in every language", () =>
            {
                LocalizationService loc = new LocalizationService();
                loc.SetCatalog(CatalogFiles.Load());
                loc.SetLocale("en");
                AssertTrue(loc.T(Question, One(1)).StartsWith("One job is running on this computer and would stop.", StringComparison.Ordinal), "one: " + loc.T(Question, One(1)));
                AssertTrue(loc.T(Question, One(3)).StartsWith("3 jobs are running on this computer and would stop.", StringComparison.Ordinal), "three: " + loc.T(Question, One(3)));
                string english = loc.T(Question, One(7));
                foreach (I18nLocaleMeta locale in loc.SupportedLocales.ToList())
                {
                    loc.SetLocale(locale.Code);
                    string text = loc.T(Question, One(7));
                    AssertContains(loc.FormatNumber(7), text, locale.Code);
                    AssertFalse(text.Contains('{') || text.Contains("plural", StringComparison.Ordinal), locale.Code + ": " + text);
                    if (locale.Code != "en") AssertFalse(text == english, locale.Code + " is translated");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "stop_signal_is_logged_and_stored", "A stop signal logs the number of jobs, stores them, and ends the link; the next start reads the record once", () =>
            {
                string directory = TestTemp.NewDirectory("harbor-stop");
                LoggingModule logging = VaultFixtures.Logging(out string log);
                using CancellationTokenSource stop = new CancellationTokenSource();
                HarborHeadlessRunner.Stop("SIGTERM", ThreeJobs(), logging, directory, stop);
                AssertTrue(stop.IsCancellationRequested, "the link ends");
                string stored = File.ReadAllText(Path.Combine(directory, HarborStopRecord.FileName));
                AssertFalse(stored.Contains("private output", StringComparison.Ordinal), "no output is stored");

                HarborHeadlessRunner.Stop("Ctrl-C", new HarborJobState(), logging, directory, stop);
                HarborStopRecord record = HarborStopRecord.Take(directory, logging) ?? throw new AssertionException("no record");
                AssertEqual("SIGTERM", record.Reason, "a second signal changes nothing");
                AssertTrue(Math.Abs((DateTime.UtcNow - record.StoppedUtc).TotalMinutes) < 5, "time: " + record.StoppedUtc.ToString("o"));
                AssertEqual("job-0,job-1,job-2", String.Join(",", record.Jobs.Select(j => j.JobId)), "jobs, oldest first");
                AssertEqual("msn_0", record.Jobs[0].MissionId, "mission");
                AssertEqual(HarborJobKindEnum.Mission, record.Jobs[0].Kind, "kind");
                AssertEqual("ClaudeCode", record.Jobs[0].Runtime, "runtime");
                AssertNull(HarborStopRecord.Take(directory, logging), "read once");
                logging.Dispose();
                AssertContains("stopping on SIGTERM with 3 running job(s)", ReadLog(log), "log line");
            }));

            cases.Add(TuiCase.Sync(Suite, "stop_goes_on_when_the_record_fails", "A record that cannot be written or read does not hold up a stop or a start", () =>
            {
                string directory = TestTemp.NewDirectory("harbor-stop-fail");
                LoggingModule logging = VaultFixtures.Logging(out string log);
                string blocked = Path.Combine(directory, "file");
                File.WriteAllText(blocked, "not a folder");
                using CancellationTokenSource stop = new CancellationTokenSource();
                HarborHeadlessRunner.Stop("SIGTERM", ThreeJobs(), logging, blocked, stop);
                AssertTrue(stop.IsCancellationRequested, "the link ends all the same");
                AssertNull(HarborStopRecord.Take(directory, logging), "no record");
                string path = Path.Combine(directory, HarborStopRecord.FileName);
                File.WriteAllText(path, "{ cut off");
                AssertNull(HarborStopRecord.Take(directory, logging), "a damaged record is ignored");
                AssertFalse(File.Exists(path), "and removed");
                File.WriteAllText(path, "{\"Reason\":\"SIGTERM\",\"Jobs\":null}");
                AssertEqual(0, HarborStopRecord.Take(directory, logging)!.Jobs.Count, "no list");
                logging.Dispose();
                AssertContains("could not write", ReadLog(log), "the failure is logged");
            }));

            cases.Add(TuiCase.Async(Suite, "sigterm_stops_a_real_headless_harbor", "A headless Harbor process that gets SIGTERM logs it, stores its state and exits 0", async () =>
            {
                if (OperatingSystem.IsWindows()) return;
                string home = TestTemp.NewDirectory("harbor-sigterm");
                // Port 1 on loopback: nothing listens there, so this Harbor never reaches an Admiral of this computer.
                File.WriteAllText(Path.Combine(home, "settings.json"), "{\"ServerLinkUrl\":\"ws://127.0.0.1:1/v1.0/harbor/connect\",\"HarborId\":\"hbr_quit_suite\",\"Name\":\"quit-suite\"}");
                File.WriteAllText(Path.Combine(home, HarborStopRecord.FileName), "{\"Reason\":\"SIGTERM\",\"StoppedUtc\":\"2026-12-01T00:00:00Z\",\"Jobs\":[{\"JobId\":\"old\"}]}");
                ProcessStartInfo info = new ProcessStartInfo("dotnet") { UseShellExecute = false, WorkingDirectory = home, RedirectStandardOutput = true, RedirectStandardError = true };
                info.ArgumentList.Add(typeof(HarborHeadlessRunner).Assembly.Location);
                info.ArgumentList.Add(HarborHeadlessRunner.HeadlessFlag);
                info.Environment["ARMADA_HARBOR_HOME"] = home;
                info.Environment["SHELL"] = "/bin/sh";
                using Process harbor = Process.Start(info) ?? throw new AssertionException("could not start Harbor");
                _ = harbor.StandardOutput.ReadToEndAsync();
                _ = harbor.StandardError.ReadToEndAsync();
                try
                {
                    await WaitForLogAsync(home, harbor, "link Connecting").ConfigureAwait(false);
                    using (Process kill = Process.Start("/bin/kill", "-TERM " + harbor.Id)) await kill.WaitForExitAsync().ConfigureAwait(false);
                    using CancellationTokenSource limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    await harbor.WaitForExitAsync(limit.Token).ConfigureAwait(false);
                    AssertEqual(0, harbor.ExitCode, "exit code");
                }
                finally
                {
                    if (!harbor.HasExited) harbor.Kill(true);
                }

                string log = HomeLog(home);
                AssertContains("the last headless run was stopped by SIGTERM at 2026-12-01 00:00:00Z with 1 running job(s)", log, "the earlier stop");
                AssertContains("stopping on SIGTERM with 0 running job(s)", log, "the log line");
                AssertContains("headless run stopped", log, "the run ended by itself");
                HarborStopRecord record = HarborStopRecord.Take(home, BlackBoxTestKit.Logging()) ?? throw new AssertionException("no record");
                AssertEqual("SIGTERM", record.Reason, "reason");
                AssertEqual(0, record.Jobs.Count, "this run's jobs, not the earlier run's");
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Harbor: quitting and stopping with jobs running", cases: cases);
        }

        private static Dictionary<string, object?> One(int count)
        {
            return new Dictionary<string, object?> { { "count", count } };
        }

        private static HarborJobState ThreeJobs()
        {
            HarborJobState state = new HarborJobState();
            for (int i = 2; i >= 0; i--)
            {
                HarborJobInfo job = new HarborJobInfo { JobId = "job-" + i, Kind = HarborJobKindEnum.Mission, MissionId = "msn_" + i, Runtime = "ClaudeCode", StartedUtc = DateTime.UtcNow.AddMinutes(i - 10) };
                job.AddRecentLine("private output");
                state.AddLiveJob(job);
            }

            return state;
        }

        private static async Task WaitForLogAsync(string home, Process harbor, string text)
        {
            DateTime limit = DateTime.UtcNow.AddSeconds(60);
            while (!HomeLog(home).Contains(text, StringComparison.Ordinal))
            {
                if (harbor.HasExited) throw new AssertionException("Harbor ended early with " + harbor.ExitCode + ": " + HomeLog(home));
                if (DateTime.UtcNow > limit) throw new AssertionException("Harbor did not log \"" + text + "\": " + HomeLog(home));
                await Task.Delay(100).ConfigureAwait(false);
            }
        }

        private static string HomeLog(string home)
        {
            string logs = Path.Combine(home, "logs");
            if (!Directory.Exists(logs)) return String.Empty;
            return String.Join("\n", Directory.GetFiles(logs, "harbor.log*").Select(ReadLog));
        }

        private static string ReadLog(string path)
        {
            using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using StreamReader reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
