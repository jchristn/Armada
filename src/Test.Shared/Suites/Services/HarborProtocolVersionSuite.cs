namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Harbor protocol version is compared on connect by both ends, each refusal says what to install, a refused link
    /// runs no work, the wait between refusals grows and resets, and a launch carries the employee to the job list.
    /// </summary>
    public sealed class HarborProtocolVersionSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.HarborProtocolVersion";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("major_decides", "Only the major number decides, and a missing or malformed version is never the same", TestTags.Positive, () =>
            {
                AssertEqual("2.0", HarborProtocol.Version);
                foreach (string same in new string[] { "2.0", "2.7", "2", " 2.1 " })
                {
                    AssertNull(HarborProtocolVersion.RefuseHarbor(same), same);
                    AssertNull(HarborProtocolVersion.RefuseAdmiral(same), same);
                }

                foreach (string? other in new string?[] { null, "", "1.0", "1", "3.0", "20.0", "-2.0", "two" })
                {
                    AssertNotNull(HarborProtocolVersion.RefuseHarbor(other), "harbor " + other);
                    AssertNotNull(HarborProtocolVersion.RefuseAdmiral(other), "admiral " + other);
                }
            }));

            cases.Add(Case("refusals_say_what_to_install", "Each refusal names the side to update and the release", TestTags.Positive, () =>
            {
                AssertContains("Install Armada Harbor 2.0.0 or later on this computer", HarborProtocolVersion.RefuseHarbor("1.0")!);
                AssertContains("speaks 1.0", HarborProtocolVersion.RefuseHarbor("1.0")!);
                AssertContains("Install Armada Harbor 2.0.0 or later on this computer", HarborProtocolVersion.RefuseHarbor(null)!);
                AssertContains("Update the Admiral", HarborProtocolVersion.RefuseHarbor("3.0")!);
                AssertContains("is an Armada 1.x release", HarborProtocolVersion.RefuseAdmiral(null)!);
                AssertContains("Install Armada 2.0.0 or later on the Admiral's computer", HarborProtocolVersion.RefuseAdmiral(null)!);
                AssertContains("Install the Armada Harbor release that matches the Admiral", HarborProtocolVersion.RefuseAdmiral("3.0")!);
            }));

            cases.Add(CaseAsync("admiral_refuses_1x_harbor", "A 2.0 Admiral refuses a 1.x Harbor before it registers it, and accepts a 2.x one", TestTags.Negative, async () =>
            {
                using (TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    HarborService harbors = new HarborService(db.Driver, CreateLogging());
                    HarborConnectionManager manager = new HarborConnectionManager(harbors, CreateLogging(), "http://127.0.0.1:1/mcp");
                    HarborHandshakeAck refused = await manager.OnHandshakeAsync(new HarborHandshake { HarborId = "hbr_old", Name = "Old", ProtocolVersion = "1.0" }, "ten_v", "usr_v", NoopSend).ConfigureAwait(false);
                    AssertFalse(refused.Accepted, "1.x Harbor");
                    AssertEqual(HarborProtocol.Version, refused.ProtocolVersion, "a refusal states the Admiral's version too");
                    AssertContains("Install Armada Harbor 2.0.0 or later", refused.Reason!);
                    AssertNull(refused.McpBaseUrl);
                    AssertFalse(manager.IsConnected("hbr_old"), "not linked");
                    AssertNull(await db.Driver.Harbors.ReadAsync("hbr_old").ConfigureAwait(false), "not registered");

                    HarborHandshakeAck accepted = await manager.OnHandshakeAsync(new HarborHandshake { HarborId = "hbr_new", Name = "New", ProtocolVersion = "2.3" }, "ten_v", "usr_v", NoopSend).ConfigureAwait(false);
                    AssertTrue(accepted.Accepted, "2.x Harbor");
                    AssertEqual(HarborProtocol.Version, accepted.ProtocolVersion);
                }
            }));

            cases.Add(CaseAsync("harbor_refuses_1x_admiral", "A 2.0 Harbor refuses a 1.x Admiral that accepted it, ends the session and runs none of the work it sent", TestTags.Negative, async () =>
            {
                QueueHarborTransport transport = new QueueHarborTransport { HoldOpen = true };
                transport.Enqueue(new HarborGitRequest { RequestId = "early", WorkingDirectory = "/repo", Arguments = new List<string> { "status" } });
                transport.Enqueue(new HarborHandshakeAck { Accepted = true, McpBaseUrl = "http://old/mcp" });
                transport.Enqueue(new HarborGitRequest { RequestId = "late", WorkingDirectory = "/repo", Arguments = new List<string> { "status" } });
                CountingHostCommandExecutor executor = new CountingHostCommandExecutor();
                List<string> log = new List<string>();
                HarborLinkClient client = new HarborLinkClient("hbr_v", "Rig", new List<HarborCapability>(), 1, executor, CreateLogging(), 0, entry => { lock (log) log.Add(entry.Message); });
                bool connected = false;

                // The transport stays open, as a 1.x Admiral's does: only the Harbor's own refusal ends the session.
                await client.RunSessionAsync(transport, CancellationToken.None, () => connected = true).WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);

                AssertFalse(connected, "never reported connected");
                AssertContains("Install Armada 2.0.0 or later on the Admiral's computer", client.RefusalReason!);
                AssertNull(client.McpBaseUrl);
                AssertEqual(0, executor.Count, "no command ran");
                AssertTrue(transport.Closed, "the Harbor closed the link");
                AssertEqual(1, transport.SentMessages().Count, "only the handshake was sent");
                lock (log) AssertTrue(log.Exists(line => line.Contains("Admiral refused by this Harbor")), "the activity log has it");
            }));

            cases.Add(CaseAsync("harbor_keeps_the_admirals_reason", "A refusal by the Admiral (a tenant limit) ends the session with the Admiral's reason", TestTags.Negative, async () =>
            {
                QueueHarborTransport transport = new QueueHarborTransport { HoldOpen = true };
                transport.Enqueue(new HarborHandshakeAck { ProtocolVersion = HarborProtocol.Version, Accepted = false, Reason = "The tenant is at its limit of 1 Harbors." });
                HarborLinkClient client = new HarborLinkClient("hbr_v", "Rig", new List<HarborCapability>(), 1, new CountingHostCommandExecutor(), CreateLogging(), 0);
                await client.RunSessionAsync(transport, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
                AssertEqual("The tenant is at its limit of 1 Harbors.", client.RefusalReason);

                // The same client forgets it when a later session is accepted.
                QueueHarborTransport second = new QueueHarborTransport();
                second.Enqueue(new HarborHandshakeAck { ProtocolVersion = HarborProtocol.Version, Accepted = true });
                await client.RunSessionAsync(second, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
                AssertNull(client.RefusalReason);
            }));

            cases.Add(CaseAsync("early_work_runs_after_accept", "Work the Admiral sends before its reply runs once the link is accepted", TestTags.Positive, async () =>
            {
                QueueHarborTransport transport = new QueueHarborTransport { HoldOpen = true };
                transport.Enqueue(new HarborGitRequest { RequestId = "early", WorkingDirectory = "/repo", Arguments = new List<string> { "status" } });
                transport.Enqueue(new HarborHandshakeAck { ProtocolVersion = HarborProtocol.Version, Accepted = true });
                CountingHostCommandExecutor executor = new CountingHostCommandExecutor();
                HarborLinkClient client = new HarborLinkClient("hbr_v", "Rig", new List<HarborCapability>(), 1, executor, CreateLogging(), 0);
                Task session = client.RunSessionAsync(transport, CancellationToken.None);
                await executor.Ran.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
                transport.End();
                await session.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
                AssertEqual(1, executor.Count);
            }));

            cases.Add(Case("refusal_waits_grow_and_reset", "Refusals wait 10 s to 5 min, never stop, and a drop in between returns to 3 s", TestTags.Positive, () =>
            {
                HarborReconnectPolicy policy = new HarborReconnectPolicy();
                int[] expected = new int[] { 10, 20, 40, 80, 160, 300, 300 };
                foreach (int seconds in expected) AssertEqual(seconds, (int)policy.AfterRefusal().TotalSeconds);
                for (int i = 0; i < 1000; i++) AssertEqual(300, (int)policy.AfterRefusal().TotalSeconds);
                AssertEqual(3, (int)policy.AfterDrop().TotalSeconds, "the Admiral went away, as it does when it is updated");
                AssertEqual(10, (int)policy.AfterRefusal().TotalSeconds, "counting starts again");
                AssertEqual("3 seconds", HarborReconnectPolicy.Describe(TimeSpan.FromSeconds(3)));
                AssertEqual("80 seconds", HarborReconnectPolicy.Describe(TimeSpan.FromSeconds(80)));
                AssertEqual("1 minute", HarborReconnectPolicy.Describe(TimeSpan.FromSeconds(60)));
                AssertEqual("5 minutes", HarborReconnectPolicy.Describe(TimeSpan.FromMinutes(5)));
            }));

            cases.Add(Case("window_tray_and_status_show_the_reason", "The window, the tray and the Status page show the reason of a refusal", TestTags.Positive, () =>
            {
                string reason = HarborProtocolVersion.RefuseAdmiral(null)!;
                string detail = HarborRefusalText.Detail(reason, TimeSpan.FromSeconds(10));
                AssertContains(reason, detail);
                AssertContains("Trying again in 10 seconds", detail);
                AssertEqual("Refused: " + reason, HarborRefusalText.Status(reason));
                string tray = HarborRefusalText.Tray("admiral:7890", reason);
                AssertContains("Refused by admiral:7890: ", tray);
                AssertTrue(tray.Length <= "Refused by admiral:7890: ".Length + HarborRefusalText.MaxTrayReasonChars + 3, "cut for a menu");
                AssertEqual("Refused: No reason was given.", HarborRefusalText.Status(" "));
            }));

            cases.Add(Case("launch_carries_the_employee", "A launch carries the employee over the wire to the job list, and a launch without one reads as before", TestTags.Positive, () =>
            {
                HarborLaunchRequest launch = new HarborLaunchRequest
                {
                    JobId = "job-e",
                    Runtime = "ClaudeCode",
                    JobKind = "Mission",
                    MissionId = "msn_e",
                    EmployeeId = "emp_ada",
                    EmployeeName = "Ada",
                    Duty = "Judge",
                    RevisionId = "rev_7",
                    Display = new HarborLaunchDisplay { MissionTitle = "Check it", CaptainName = "c1", Stage = "Judge" }
                };
                HarborLaunchRequest read = (HarborLaunchRequest)HarborProtocol.Deserialize(HarborProtocol.Serialize(launch));
                AssertEqual("emp_ada", read.EmployeeId);
                AssertEqual("Ada", read.EmployeeName);
                AssertEqual("Judge", read.Duty);
                AssertEqual("rev_7", read.RevisionId);

                HarborJobInfo job = HarborJobInfo.FromLaunch(read, DateTime.UtcNow).Clone();
                AssertEqual("emp_ada", job.EmployeeId);
                AssertEqual("rev_7", job.RevisionId);
                AssertEqual("Ada", job.Display!.EmployeeName);
                HarborRunningJobView row = HarborRunningJobView.From(job, DateTime.UtcNow, null);
                AssertEqual("Ada  -  Judge duty", row.Employee);
                AssertEqual("Captain c1", row.Captain, "the stage is not said twice");

                launch.Display = null;
                AssertEqual("Ada", HarborJobInfo.FromLaunch(launch, DateTime.UtcNow).Display!.EmployeeName, "shown without other display fields");

                HarborLaunchRequest plain = new HarborLaunchRequest { JobId = "job-p", Runtime = "ClaudeCode", JobKind = "Mission", MissionId = "msn_p", Display = new HarborLaunchDisplay { CaptainName = "c1", Stage = "Judge" } };
                string wire = HarborProtocol.Serialize(plain);
                AssertFalse(wire.Contains("employee", StringComparison.OrdinalIgnoreCase), "absent fields stay off the wire");
                HarborRunningJobView plainRow = HarborRunningJobView.From(HarborJobInfo.FromLaunch(plain, DateTime.UtcNow), DateTime.UtcNow, null);
                AssertNull(plainRow.Employee);
                AssertEqual("Captain c1  -  Judge stage", plainRow.Captain);
            }));

            cases.Add(Case("launch_carries_lineage_and_executive", "A launch carries its lineage and executive to the job row, and work nobody's executive started is shown as Direct", TestTags.Positive, () =>
            {
                HarborLaunchRequest launch = new HarborLaunchRequest
                {
                    JobId = "job-l", Runtime = "ClaudeCode", JobKind = "Mission", MissionId = "msn_l", EmployeeId = "emp_jo", EmployeeName = "Jo", Duty = "Build",
                    LineageId = "lin_1", ExecutiveId = "emp_ada", ExecutiveName = "Ada"
                };
                HarborLaunchRequest read = (HarborLaunchRequest)HarborProtocol.Deserialize(HarborProtocol.Serialize(launch));
                AssertEqual("lin_1", read.LineageId);
                AssertEqual("emp_ada", read.ExecutiveId);
                AssertEqual("Ada", read.ExecutiveName);
                HarborJobInfo job = HarborJobInfo.FromLaunch(read, DateTime.UtcNow).Clone();
                AssertEqual("lin_1", job.LineageId);
                AssertEqual("emp_ada", job.ExecutiveId);
                HarborRunningJobView row = HarborRunningJobView.From(job, DateTime.UtcNow, null);
                AssertEqual("Executive Ada", row.Executive);
                AssertEqual("lin_1", row.LineageId);
                AssertEqual("Jo  -  Build duty", row.Employee);

                HarborLaunchRequest turn = new HarborLaunchRequest { JobId = "job-t", Runtime = "ClaudeCode", JobKind = "AskTurn", EmployeeId = "emp_ada", EmployeeName = "Ada", LineageId = "lin_2", ExecutiveId = "emp_ada", ExecutiveName = "Ada" };
                row = HarborRunningJobView.From(HarborJobInfo.FromLaunch(turn, DateTime.UtcNow), DateTime.UtcNow, null);
                AssertEqual("Executive Ada", row.Executive);
                AssertNull(row.Employee, "an executive's own turn does not say its name twice");

                HarborLaunchRequest direct = new HarborLaunchRequest { JobId = "job-d", Runtime = "ClaudeCode", JobKind = "Mission", MissionId = "msn_d", LineageId = "lin_3" };
                AssertEqual("Direct", HarborRunningJobView.From(HarborJobInfo.FromLaunch(direct, DateTime.UtcNow), DateTime.UtcNow, null).Executive);

                HarborLaunchRequest plain = new HarborLaunchRequest { JobId = "job-p", Runtime = "ClaudeCode", JobKind = "Mission", MissionId = "msn_p" };
                string wire = HarborProtocol.Serialize(plain);
                AssertFalse(wire.Contains("lineage", StringComparison.OrdinalIgnoreCase) || wire.Contains("executive", StringComparison.OrdinalIgnoreCase), "absent fields stay off the wire");
                AssertNull(HarborRunningJobView.From(HarborJobInfo.FromLaunch(plain, DateTime.UtcNow), DateTime.UtcNow, null).Executive, "nothing is claimed without a lineage");
            }));

            cases.Add(Case("job_row_shows_title_and_manager", "A job row names the employee with its title, and its manager (AG-3.27); an executive's own turn shows neither", TestTags.Positive, () =>
            {
                HarborLaunchRequest launch = new HarborLaunchRequest
                {
                    JobId = "job-m", Runtime = "ClaudeCode", JobKind = "Mission", MissionId = "msn_m", EmployeeId = "emp_jo",
                    Display = new HarborLaunchDisplay { EmployeeName = "Jo", EmployeeTitle = "Staff Engineer", ManagerName = "Grace", Duty = "Build" }
                };
                HarborLaunchRequest read = (HarborLaunchRequest)HarborProtocol.Deserialize(HarborProtocol.Serialize(launch));
                AssertEqual("Staff Engineer", read.Display!.EmployeeTitle);
                AssertEqual("Grace", read.Display.ManagerName);
                HarborRunningJobView row = HarborRunningJobView.From(HarborJobInfo.FromLaunch(read, DateTime.UtcNow).Clone(), DateTime.UtcNow, null);
                AssertEqual("Jo, Staff Engineer  -  Build duty", row.Employee);
                AssertEqual("Reports to Grace", row.Manager);

                HarborLaunchRequest untitled = new HarborLaunchRequest { JobId = "job-u", Runtime = "ClaudeCode", JobKind = "Mission", MissionId = "msn_u", EmployeeName = "Jo" };
                HarborRunningJobView plainRow = HarborRunningJobView.From(HarborJobInfo.FromLaunch(untitled, DateTime.UtcNow), DateTime.UtcNow, null);
                AssertEqual("Jo", plainRow.Employee);
                AssertNull(plainRow.Manager, "no manager is claimed when the Admiral named none");

                HarborLaunchRequest turn = new HarborLaunchRequest
                {
                    JobId = "job-e", Runtime = "ClaudeCode", JobKind = "AskTurn", EmployeeId = "emp_ada", LineageId = "lin_e", ExecutiveId = "emp_ada",
                    Display = new HarborLaunchDisplay { EmployeeName = "Ada", ExecutiveName = "Ada", ManagerName = "Nobody" }
                };
                HarborRunningJobView executiveRow = HarborRunningJobView.From(HarborJobInfo.FromLaunch(turn, DateTime.UtcNow), DateTime.UtcNow, null);
                AssertNull(executiveRow.Employee);
                AssertNull(executiveRow.Manager, "an executive's own turn shows no manager");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Harbor Protocol Version", cases: cases);
        }

        private static Task NoopSend(HarborMessage message, CancellationToken token)
        {
            return Task.CompletedTask;
        }

        private static LoggingModule CreateLogging()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return CaseAsync(caseId, displayName, tag, () =>
            {
                body();
                return Task.CompletedTask;
            });
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: (CancellationToken ct) => body(), tags: new List<string> { tag });
        }
    }
}
