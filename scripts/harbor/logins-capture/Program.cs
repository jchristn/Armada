namespace Armada.Harbor.LoginsCapture
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Harbor;
    using Armada.Runtimes.Logins;
    using Avalonia;
    using Avalonia.Controls;
    using Avalonia.Headless;
    using Avalonia.Media.Imaging;
    using Avalonia.Styling;
    using Avalonia.Threading;
    using Avalonia.VisualTree;

    /// <summary>
    /// Renders Harbor's Status window on its Logins tab, headless, in fixed states (populated, empty, Admiral unavailable,
    /// scanning, scan error, an action result) at the minimum window size and a large one, light and dark, and writes one
    /// PNG per combination: logins-STATE-WIDTHxHEIGHT-THEME.png. Example accounts only; nothing on this computer is probed
    /// and no Admiral is contacted. Usage: LoginsCapture OUTPUT_DIRECTORY.
    /// </summary>
    public static class Program
    {
        /// <summary>
        /// Entry point.
        /// </summary>
        /// <param name="args">The output directory.</param>
        /// <returns>Exit code.</returns>
        public static int Main(string[] args)
        {
            if (args.Length != 1)
            {
                Console.Error.WriteLine("Usage: LoginsCapture OUTPUT_DIRECTORY");
                return 2;
            }

            string output = Path.GetFullPath(args[0]);
            Directory.CreateDirectory(output);
            // Harbor's settings, logs and launchers go to a throwaway folder, never the user's ~/.armada-harbor.
            string home = Path.Combine(Path.GetTempPath(), "armada-harbor-capture-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(home);
            Environment.SetEnvironmentVariable("ARMADA_HARBOR_HOME", home);

            AppBuilder.Configure<App>()
                .UseSkia()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
                .SetupWithoutStarting();

            int written = 0;
            foreach (string theme in new[] { "light", "dark" })
            {
                Application.Current!.RequestedThemeVariant = theme == "light" ? ThemeVariant.Light : ThemeVariant.Dark;
                foreach (int[] size in new[] { new[] { 720, 520 }, new[] { 1400, 900 } })
                {
                    foreach (string state in new[] { "populated", "empty", "noadmiral", "scanning", "scanerror", "note" })
                    {
                        string file = Path.Combine(output, "logins-" + state + "-" + size[0] + "x" + size[1] + "-" + theme + ".png");
                        Render(state, size[0], size[1], file);
                        written++;
                    }
                }
            }

            try
            {
                Directory.Delete(home, true);
            }
            catch (IOException)
            {
            }

            Console.WriteLine("Wrote " + written + " captures to " + output);
            return 0;
        }

        private static void Render(string state, int width, int height, string file)
        {
            HarborAppSettings settings = new HarborAppSettings();
            settings.HarborId = "hbr_example";
            MainWindow main = new MainWindow(settings);
            HarborSession session = new HarborSession(settings, main);
            DateTime now = DateTime.UtcNow;
            switch (state)
            {
                case "empty":
                    session.Logins.ShowState(new List<RuntimeLoginLocalEntry>(), null, now, null, null, false);
                    break;
                case "noadmiral":
                    session.Logins.ShowState(Untracked(now), null, now, "The Admiral's records are not shown: cannot reach the Admiral (connection refused).", null, false);
                    break;
                case "scanning":
                    session.Logins.ShowState(new List<RuntimeLoginLocalEntry>(), null, null, null, null, true);
                    break;
                case "scanerror":
                    session.Logins.ShowState(Populated(now), Usage(), now, null, "Could not scan this computer's logins: access to /Users/example/.armada/logins is denied.", false);
                    break;
                default:
                    session.Logins.ShowState(Populated(now), Usage(), now, null, null, false);
                    break;
            }

            StatusWindow window = new StatusWindow(session) { Width = width, Height = height };
            window.Show();
            window.ShowTab(StatusTabEnum.Logins);
            Pump();
            if (state == "note")
            {
                HarborLoginRow? row = window.GetVisualDescendants().OfType<HarborLoginRow>().Skip(1).FirstOrDefault();
                row?.ShowNote("Signed in as research@example.org. The Admiral recorded it.", false);
                Pump();
            }

            WriteableBitmap? frame = window.CaptureRenderedFrame();
            if (frame == null) throw new InvalidOperationException("No frame was rendered for " + file);
            frame.Save(file, new PngBitmapEncoderOptions());
            window.Close();
            main.Close();
        }

        private static void Pump()
        {
            for (int i = 0; i < 5; i++)
            {
                Dispatcher.UIThread.RunJobs();
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            }
        }

        private static List<RuntimeLoginLocalEntry> Populated(DateTime now)
        {
            List<RuntimeLoginLocalEntry> entries = new List<RuntimeLoginLocalEntry>
            {
                Entry(AgentRuntimeEnum.ClaudeCode, RuntimeLoginModeEnum.ConfigDirectory, "/Users/example/.armada/logins/claude-foundation", "rlg_foundation", "foundation", "foundation@example.org", "Max", RuntimeLoginStatusEnum.SignedIn, null, now),
                Entry(AgentRuntimeEnum.ClaudeCode, RuntimeLoginModeEnum.ConfigDirectory, "/Users/example/.armada/logins/claude-a-very-long-directory-name-for-the-research-team-account", "rlg_research", "research-two", "a.really.long.research.account.name.for.testing@subdomain.example.org", null, RuntimeLoginStatusEnum.SignedOut, "claude auth status reported no signed-in account. Sign in, then choose Verify.", now),
                Entry(AgentRuntimeEnum.ClaudeCode, RuntimeLoginModeEnum.HostDefault, null, null, null, "dev@example.com", "Pro", RuntimeLoginStatusEnum.SignedIn, null, now),
                Entry(AgentRuntimeEnum.Codex, RuntimeLoginModeEnum.ConfigDirectory, "/Users/example/.armada/logins/codex-ops", "rlg_ops", "ops", "ops@example.net", null, RuntimeLoginStatusEnum.Expired, "The token expired.", now),
                Entry(AgentRuntimeEnum.Codex, RuntimeLoginModeEnum.ApiKey, null, "rlg_key", "billing", null, null, RuntimeLoginStatusEnum.SignedIn, null, now)
            };
            entries[3].Active = false;
            return entries;
        }

        private static List<RuntimeLoginLocalEntry> Untracked(DateTime now)
        {
            return new List<RuntimeLoginLocalEntry>
            {
                Entry(AgentRuntimeEnum.ClaudeCode, RuntimeLoginModeEnum.HostDefault, null, null, null, "dev@example.com", "Pro", RuntimeLoginStatusEnum.SignedIn, null, now),
                Entry(AgentRuntimeEnum.Codex, RuntimeLoginModeEnum.ConfigDirectory, "/Users/example/.armada/logins/codex-ops", null, null, "ops@example.net", null, RuntimeLoginStatusEnum.SignedIn, null, now)
            };
        }

        private static Dictionary<string, RuntimeLoginUsageSummary> Usage()
        {
            return new Dictionary<string, RuntimeLoginUsageSummary>(StringComparer.Ordinal)
            {
                ["rlg_foundation"] = new RuntimeLoginUsageSummary { FiveHourUsedPercent = 12, WeeklyUsedPercent = 62, SnapshotCount = 1, Stale = false },
                ["rlg_ops"] = new RuntimeLoginUsageSummary { FiveHourUsedPercent = 71, WeeklyUsedPercent = 88, SnapshotCount = 1, Stale = true }
            };
        }

        private static RuntimeLoginLocalEntry Entry(AgentRuntimeEnum runtime, RuntimeLoginModeEnum mode, string? directory, string? loginId, string? name,
            string? account, string? plan, RuntimeLoginStatusEnum status, string? detail, DateTime now)
        {
            return new RuntimeLoginLocalEntry
            {
                Runtime = runtime,
                Mode = mode,
                ConfigDirectory = directory,
                LoginId = loginId,
                Name = name,
                AccountEmail = account,
                AccountPlan = plan,
                LocalStatus = status,
                LocalStatusDetail = detail,
                ProbedUtc = now.AddMinutes(-3)
            };
        }
    }
}
