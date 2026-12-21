namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Server;
    using Armada.Server.Responses;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The doctor rows about the agent CLIs look at the Harbors as well as the Admiral's host, and warn only when a captain has
    /// no host to start on. An Admiral in a container used to report every CLI of the developer's own machine as missing.
    /// </summary>
    public sealed class RuntimeHostCheckSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.RuntimeHostCheck";
        private static readonly List<HarborCapability> _Nothing = new List<HarborCapability>();

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("found_on_a_harbor", "A CLI that only a Harbor has is found, with the Harbor and the path", () =>
            {
                Harbor mac = Machine("hbr_mac", "mac", "ClaudeCode", "Codex", "Mux", "Antigravity");
                Dictionary<string, DoctorCheckResult> rows = Rows(_Nothing, new[] { mac }, _ => true, false, Captain("claude", AgentRuntimeEnum.ClaudeCode, "hbr_mac"), Captain("mux", AgentRuntimeEnum.Mux, null));
                AssertEqual(8, rows.Count);
                AssertEqual("Claude Code found on Harbor mac at /bin/ClaudeCode", rows["Claude Code"].Message);
                AssertEqual("Codex found on Harbor mac at /bin/Codex. No captain uses it.", rows["Codex"].Message);
                AssertEqual("Mux found on Harbor mac at /bin/Mux", rows["Mux"].Message);
                AssertTrue(rows.Values.All(r => r.Status == DoctorCheckStatusEnum.Pass), "nothing to warn about: " + String.Join(" | ", rows.Values.Select(r => r.Message)));
                AssertEqual("Pi not found on the Admiral's host or on a Harbor. No captain uses it.", rows["Pi"].Message);
            }));

            cases.Add(Case("both_hosts", "A CLI on the Admiral's host and on a Harbor names both", () =>
            {
                Dictionary<string, DoctorCheckResult> rows = Rows(Machine("x", "x", "Codex").Capabilities, new[] { Machine("hbr_mac", "mac", "Codex") }, _ => true, false);
                AssertEqual("Codex found on Harbor mac at /bin/Codex, on the Admiral's host at /bin/Codex. No captain uses it.", rows["Codex"].Message);
            }));

            cases.Add(Case("no_host_warns", "A captain whose CLI is nowhere, on a Harbor that is gone, or only on another host is a warning that names it", () =>
            {
                Harbor mac = Machine("hbr_mac", "mac", "ClaudeCode");
                Harbor other = Machine("hbr_other", "other", "Codex");
                Dictionary<string, DoctorCheckResult> rows = Rows(_Nothing, new[] { mac, other }, id => id != "hbr_mac", false,
                    Captain("claude", AgentRuntimeEnum.ClaudeCode, "hbr_mac"), Captain("codex-here", AgentRuntimeEnum.Codex, "hbr_mac"), Captain("codex-any", AgentRuntimeEnum.Codex, null), Captain("pi", AgentRuntimeEnum.Pi, null));
                AssertEqual(DoctorCheckStatusEnum.Warn, rows["Claude Code"].Status);
                AssertContains("on Harbor mac at /bin/ClaudeCode (not connected now)", rows["Claude Code"].Message, "says that the Harbor is away");
                AssertEqual(DoctorCheckStatusEnum.Warn, rows["Codex"].Status);
                AssertContains("start this captain now: codex-here.", rows["Codex"].Message, "the free captain can start on the other Harbor");
                AssertEqual(DoctorCheckStatusEnum.Warn, rows["Pi"].Status);
                AssertContains("Pi not found", rows["Pi"].Message, "nowhere");
            }));

            cases.Add(Case("launch_rule", "The Admiral's own CLI does not count when a Harbor is required, and neither a publishing host nor a disabled Harbor takes a free captain", () =>
            {
                List<HarborCapability> own = Machine("x", "x", "Codex").Capabilities;
                Captain free = Captain("free", AgentRuntimeEnum.Codex, null);
                AssertEqual(DoctorCheckStatusEnum.Pass, Rows(own, Array.Empty<Harbor>(), _ => true, false, free)["Codex"].Status, "on the Admiral");
                AssertEqual(DoctorCheckStatusEnum.Warn, Rows(own, Array.Empty<Harbor>(), _ => true, true, free)["Codex"].Status, "a Harbor is required");
                Harbor publisher = Machine("hbr_pub", "pub", "Codex");
                publisher.PublishingHost = true;
                AssertEqual(DoctorCheckStatusEnum.Warn, Rows(_Nothing, new[] { publisher }, _ => true, false, free)["Codex"].Status, "publishing host");
                Harbor off = Machine("hbr_off", "off", "Codex");
                off.Enabled = false;
                AssertContains("Codex not found on the Admiral's host.", Rows(_Nothing, new[] { off }, _ => true, false, free)["Codex"].Message, "a disabled Harbor is not a host");
                free.Active = false;
                AssertEqual(DoctorCheckStatusEnum.Pass, Rows(_Nothing, Array.Empty<Harbor>(), _ => true, false, free)["Codex"].Status, "an inactive captain needs nothing");
            }));

            cases.Add(Case("other_peoples_harbors", "A person who may not see a Harbor reads neither its name nor a path on it", () =>
            {
                DoctorCheckResult row = new RuntimeHostCheck(_Nothing, new[] { Machine("hbr_mac", "mac", "Codex") }, _ => true, false).Inspect(new List<Captain>(), _ => false).Single(r => r.Name == "Codex");
                AssertEqual("Codex found on a Harbor. No captain uses it.", row.Message);
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Runtime Host Check", cases: cases);
        }

        private static Harbor Machine(string id, string name, params string[] runtimes)
        {
            List<HarborCapability> has = Enum.GetNames<AgentRuntimeEnum>().Select(r => new HarborCapability { Name = r, Available = runtimes.Contains(r), Detail = runtimes.Contains(r) ? "/bin/" + r : "'" + r + "' was not found on PATH" }).ToList();
            return new Harbor { Id = id, Name = name, Capabilities = has };
        }

        private static Captain Captain(string name, AgentRuntimeEnum runtime, string? harborId)
        {
            return new Captain(name, runtime) { UsageCaptureHarborId = harborId };
        }

        private static Dictionary<string, DoctorCheckResult> Rows(IReadOnlyList<HarborCapability> admiral, IReadOnlyList<Harbor> harbors, Func<string, bool> connected, bool required, params Captain[] captains)
        {
            return new RuntimeHostCheck(admiral, harbors, connected, required).Inspect(captains, _ => true).ToDictionary(r => r.Name, StringComparer.Ordinal);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Action body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: _ => { body(); return Task.CompletedTask; });
        }
    }
}
