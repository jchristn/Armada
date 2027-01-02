namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Armada.Core.Hosting;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// How long each platform lets the Admiral finish after asking it to stop (restart plan 1.6): 120 seconds in the compose
    /// files, the systemd unit and the launchd agent (built in or written by a startup script), 150 in Kubernetes, and no update
    /// script that cuts it short.
    /// </summary>
    public sealed class StopTimesSuite : IArmadaTestSuite
    {
        private const string Suite = "Services.StopTimes";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "compose_gives_the_server_120_seconds", "The server of every compose file has stop_grace_period 120s and restart unless-stopped", () =>
            {
                Dictionary<string, string> servers = new Dictionary<string, string>
                {
                    { "docker/armada/compose.yaml", "armada-server" },
                    { "docker/armada/compose.split.yaml", "armada-server" },
                    { "docker/demo/compose.yaml", "armada-demo" }
                };
                foreach (KeyValuePair<string, string> server in servers)
                {
                    string service = Service(Read(server.Key), server.Value);
                    AssertEqual(1, Regex.Matches(service, "^    stop_grace_period: 120s$", RegexOptions.Multiline).Count, server.Key + " stop time");
                    AssertEqual(1, Regex.Matches(service, "^    restart: unless-stopped$", RegexOptions.Multiline).Count, server.Key + " restart policy");
                }

                // A new compose file that runs the Admiral has to be listed above.
                string docker = Path.Combine(DashboardSource.RepoRoot(), "docker");
                List<string> files = Directory.EnumerateFiles(docker, "compose*.yaml", SearchOption.AllDirectories)
                    .Where(f => Regex.IsMatch(File.ReadAllText(f), @"^\s+image:.*jchristn77/armada-server", RegexOptions.Multiline))
                    .Select(f => "docker/" + Path.GetRelativePath(docker, f).Replace('\\', '/')).OrderBy(f => f, StringComparer.Ordinal).ToList();
                AssertEqual(String.Join(",", servers.Keys.OrderBy(f => f, StringComparer.Ordinal)), String.Join(",", files), "compose files that run the Admiral");
            }));

            cases.Add(TuiCase.Sync(Suite, "statefulset_gives_150_seconds", "The Admiral's pod has 150 seconds, and no overlay changes it", () =>
            {
                AssertEqual(1, Regex.Matches(Read("k8s/admiral/statefulset.yaml"), "^      terminationGracePeriodSeconds: 150$", RegexOptions.Multiline).Count, "pod spec");
                foreach (string folder in new[] { "k8s", "k3s", "minikube" })
                {
                    foreach (string file in Directory.EnumerateFiles(Path.Combine(DashboardSource.RepoRoot(), folder), "*.yaml", SearchOption.AllDirectories))
                    {
                        if (file.EndsWith(Path.Combine("admiral", "statefulset.yaml"), StringComparison.Ordinal)) continue;
                        AssertFalse(File.ReadAllText(file).Contains("terminationGracePeriodSeconds", StringComparison.Ordinal), file);
                    }
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "service_managers_give_120_seconds", "The systemd unit of both scopes and the launchd agent wait 120 seconds", () =>
            {
                RegistrationContext context = new RegistrationContext { Platform = HostPlatformEnum.Linux, ExecutablePath = "/opt/armada/Armada.Server" };
                foreach (bool systemScope in new[] { false, true })
                    AssertEqual(1, Regex.Matches(SystemdUnitBuilder.Build(context, systemScope), "^TimeoutStopSec=120$", RegexOptions.Multiline).Count, "systemd, system scope " + systemScope);
                AssertContains("    <key>ExitTimeOut</key>\n    <integer>120</integer>\n", LaunchdPlistBuilder.BuildServiceAgent(context), "launchd");
            }));

            cases.Add(TuiCase.Sync(Suite, "startup_scripts_give_the_same_time", "The systemd unit and the launchd agent that the startup scripts write wait as long as the built-in ones", () =>
            {
                string seconds = SystemdUnitBuilder.StopTimeoutSeconds.ToString(CultureInfo.InvariantCulture);
                foreach (string name in new[] { "install-startup.sh", "update-startup.sh" })
                {
                    string linux = "scripts/linux/" + name;
                    string script = Read(linux);
                    Match service = Regex.Match(HereDocument(script, "UNIT", linux), @"^\[Service\]\n(?<body>(?:[^\[\n].*\n|\n)*)", RegexOptions.Multiline);
                    AssertTrue(service.Success, linux + " writes a [Service] section");
                    AssertEqual(seconds, OnlyValue(service.Groups["body"].Value, "^TimeoutStopSec=(.*)$", linux), linux + " TimeoutStopSec");
                    AssertEqual(1, Regex.Matches(script, "TimeoutStopSec").Count, linux + " sets the stop time in the [Service] section only");

                    // Four spaces: a key of the agent itself, not of a dictionary inside it.
                    string macos = "scripts/macos/" + name;
                    string plist = HereDocument(Read(macos), "PLIST", macos);
                    AssertEqual(seconds, OnlyValue(plist, "^    <key>ExitTimeOut</key>\n    <integer>(.*)</integer>$", macos), macos + " ExitTimeOut");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "update_scripts_keep_the_stop_time", "The update scripts pass no shorter time, kill nothing, and give a container from before the setting its 120 seconds before down", () =>
            {
                foreach (string file in new[] { "docker/update.sh", "docker/update.bat" })
                {
                    List<string> commands = Read(file).Split('\n').Select(l => l.Trim()).Where(l => !l.StartsWith('#') && !l.StartsWith("rem ", StringComparison.Ordinal)).ToList();
                    string code = String.Join("\n", commands);
                    int down = commands.FindIndex(l => Regex.IsMatch(l, @"^docker compose -f \S+ down$"));
                    int stop = commands.FindIndex(l => Regex.IsMatch(l, @"docker stop -t 120 \S+$"));
                    AssertTrue(down > 0, file + " runs down with no stop time of its own");
                    AssertTrue(stop > 0 && stop < down, file + " stops an older container before down");
                    AssertEqual(1, Regex.Matches(code, @"\s(-t|--time|--timeout)[\s=]").Count, file + " sets one stop time");
                    AssertFalse(Regex.IsMatch(code, @"docker (compose .*)?(kill|rm)\b|--force"), file + " kills nothing");
                    AssertContains("{{if not .Config.StopTimeout}}unset{{end}}", code, file + " leaves a container with its own stop time alone");
                    AssertContains("armada-server armada-demo", code, file + " knows both names of the Admiral's service");
                }
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Time the platforms give the Admiral to stop", cases: cases);
        }

        private static string Service(string compose, string name)
        {
            Match match = Regex.Match(compose, "^  " + Regex.Escape(name) + @":\n(?<body>(?:(?:    .*|\s*|\s*#.*)\n)+)", RegexOptions.Multiline);
            AssertTrue(match.Success, "service " + name);
            return match.Groups["body"].Value;
        }

        private static string HereDocument(string script, string marker, string file)
        {
            Match match = Regex.Match(script, "<<" + marker + @"\n(?<body>(?:.*\n)*?)" + marker + @"\n");
            AssertTrue(match.Success, file + " writes a " + marker + " document");
            return match.Groups["body"].Value;
        }

        private static string OnlyValue(string text, string pattern, string file)
        {
            MatchCollection matches = Regex.Matches(text, pattern, RegexOptions.Multiline);
            AssertEqual(1, matches.Count, file + " lines that match " + pattern);
            return matches[0].Groups[1].Value;
        }

        private static string Read(string path)
        {
            return File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), path.Replace('/', Path.DirectorySeparatorChar))).Replace("\r\n", "\n", StringComparison.Ordinal);
        }
    }
}
