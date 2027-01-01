namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Xml.Linq;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Every CLI command that deletes or stops something asks first, takes <c>--yes</c>, and without a terminal changes nothing.
    /// </summary>
    public sealed class HelmConfirmationSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.HelmConfirmation";

        private static readonly HashSet<string> _Verbs = new HashSet<string>(StringComparer.Ordinal)
        {
            "cancel", "clean", "clear", "delete", "disconnect", "gc", "purge", "remove", "reset", "restart", "retire", "retry-landing", "revert", "revoke", "rotate", "rotate-key", "stop"
        };

        private static readonly string[] _Commands = new[]
        {
            "mission cancel msn_1", "mission retry-landing msn_1", "voyage cancel vyg_1", "blackbox delete bbx_1 bbx_2", "blackbox gc", "battery cancel btr_1", "executive retire Lead",
            "executive members remove Lead usr_1", "authority revoke Worker aui_1", "employee retire Worker", "employee memory remove Worker mem_1", "a2a peer remove peer_1",
            "org disconnect tcn_1", "org revert mfa_1", "action cancel far_1", "playbook remove pbk_1", "backlog delete obj_1", "vessel remove vsl_1", "captain stop cpt_1",
            "captain remove cpt_1", "freeze tenant --cancel", "budget clear bdg_1", "trial stop trl_1", "fleet remove flt_1", "server stop", "server restart",
            "token revoke crd_1", "token rotate crd_1", "token rotate --issued-before-upgrade", "scratch clean swk_1", "toolserver remove tls_1", "toolserver revoke tls_1 Worker",
            "release cancel rel_1", "registry remove npm", "notify remove nep_1", "secret revoke sgr_1", "secret remove key", "trigger delete nightly", "wake cancel wak_1"
        };

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("every_command_takes_yes", "every command whose name deletes or stops something has --yes", TestTags.Positive, () =>
            {
                List<string> without = new List<string>();
                int found = 0;
                foreach (XElement command in XDocument.Parse(Program.DescribeCommandModelXml()).Descendants("Command"))
                {
                    string name = command.Attribute("Name")?.Value ?? "";
                    if (!_Verbs.Contains(name) || command.Elements("Command").Any()) continue;
                    found++;
                    bool yes = command.Elements("Parameters").Elements("Option").Any(option => (option.Attribute("Long")?.Value ?? "").Split(',').Contains("yes"));
                    if (!yes) without.Add(String.Join(" ", command.AncestorsAndSelf("Command").Reverse().Select(c => c.Attribute("Name")?.Value)));
                }

                AssertTrue(found > 30, "the command model was read: " + found);
                AssertEqual("", String.Join(", ", without), "commands without --yes");
                return Task.CompletedTask;
            }));

            cases.Add(CaseAsync("no_terminal_changes_nothing", "without a terminal and without --yes each command says what it would do, names --yes, exits 1 and sends nothing that changes", TestTags.Negative, async () =>
            {
                foreach (string command in _Commands)
                {
                    foreach (bool json in new[] { false, true })
                    {
                        if (json && command.StartsWith("server ", StringComparison.Ordinal)) continue;
                        using RecordingAdmiralStub stub = Stub();
                        HelmCliRun run = await RunAsync(stub, (command + (json ? " --json" : "")).Split(' ')).ConfigureAwait(false);
                        string what = command + (json ? " --json" : "") + ": " + run.StandardError + run.Output;
                        AssertEqual(1, run.ExitCode, what);
                        AssertContains("Not confirmed:", run.StandardError, what);
                        AssertContains("--yes", run.StandardError, what);
                        AssertContains("Nothing was changed", run.StandardError, what);
                        AssertEqual("", String.Join(", ", stub.Requests().Where(r => r.Method != "GET" && !r.Path.Contains("/enumerate", StringComparison.Ordinal) && !r.Path.EndsWith("/preview", StringComparison.Ordinal)).Select(r => r.Method + " " + r.Path)), what);
                        if (json) AssertEqual("", run.StandardOutput.Trim(), "standard output holds only JSON: " + what);
                    }
                }
            }));

            cases.Add(CaseAsync("yes_goes_ahead", "--yes goes ahead without a question, and a freeze without --cancel needs none", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                stub.Replies["DELETE /api/v1/fleets/flt_1"] = StubAdmiralReply.Json("", 204);
                HelmCliRun run = await RunAsync(stub, "fleet", "remove", "flt_1", "-y").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                AssertTrue(stub.Requests().Any(r => r.Method == "DELETE" && r.Path == "/api/v1/fleets/flt_1"), "removed");

                stub.Replies["POST /api/v1/freezes"] = Json(new FreezeDetail { Freeze = new Freeze { Id = "frz_1" } });
                run = await RunAsync(stub, "freeze", "tenant").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Helm confirmation", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static RecordingAdmiralStub Stub()
        {
            RecordingAdmiralStub stub = new RecordingAdmiralStub();
            Employee worker = new Employee("Worker", "employee.worker") { Id = "emp_worker" };
            Employee lead = new Employee("Lead", "employee.worker") { Id = "emp_lead", OwnerUserId = "usr_1", HasOffice = true };
            stub.Replies["GET /api/v1/employees/by-name/Worker"] = Json(worker);
            stub.Replies["GET /api/v1/employees/by-name/Lead"] = Json(lead);
            stub.Replies["GET /api/v1/missions/msn_1"] = Json(new Mission("Add the export", "text") { Id = "msn_1", Status = MissionStatusEnum.LandingFailed });
            stub.Replies["GET /api/v1/fleets"] = Page(new Fleet("web") { Id = "flt_1" });
            stub.Replies["GET /api/v1/playbooks/pbk_1"] = Json(new Playbook("rules.md", "text") { Id = "pbk_1" });
            stub.Replies["GET /api/v1/objectives/obj_1"] = Json(new Objective { Id = "obj_1", Title = "Goal" });
            stub.Replies["GET /api/v1/users"] = Page(new UserMaster { Id = "usr_1", Email = "someone@example.com" });
            stub.Replies["POST /api/v1/registries/enumerate"] = Page(new PackageRegistry { Id = "reg_1", Name = "npm" });
            stub.Replies["POST /api/v1/employees/emp_worker/retire/preview"] = Json(new RetirePreview { EmployeeId = worker.Id, EmployeeName = worker.Name });
            stub.Replies["POST /api/v1/employees/emp_lead/retire/preview"] = Json(new RetirePreview { EmployeeId = lead.Id, EmployeeName = lead.Name });
            return stub;
        }

        private static StubAdmiralReply Json(object value)
        {
            return StubAdmiralReply.Json(ArmadaJson.Serialize(value));
        }

        private static StubAdmiralReply Page<T>(params T[] items)
        {
            return Json(new EnumerationResult<T> { Objects = items.ToList(), TotalRecords = items.Length });
        }

        private static Task<HelmCliRun> RunAsync(RecordingAdmiralStub stub, params string[] args)
        {
            return HelmCliHarness.RunHandledAsync(args.Concat(new[] { "--server", stub.BaseUrl, "--token", "confirmation-token" }).ToArray());
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: (CancellationToken ct) => body(), tags: new List<string> { tag });
        }

        #endregion
    }
}
