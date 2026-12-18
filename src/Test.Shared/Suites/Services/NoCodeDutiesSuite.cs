namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Contracts;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Duties without code and typed results (AG-6.13): what a report and a triage decision must hold, an employee's JSON
    /// Schemas, the output checks that need no repository with their one repair, and the record of a run that was given
    /// what a Research stage found (AG-6.11).
    /// </summary>
    public sealed class NoCodeDutiesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.NoCodeDuties";
        private const string Link = "https://docs.example.com/limits";
        private const string ReportJson = "{\"summary\":\"The limit is 50.\",\"body\":\"The provider documents a limit of 50 requests.\",\"sources\":[{\"title\":\"Provider docs\",\"url\":\"" + Link + "\"}],\"confidence\":\"high\"}";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Duties without code and typed results", new List<TestCaseDescriptor>
            {
                Case("report_is_checked", "A report needs a summary, a body or an artifact, a source with a link and a stated confidence", TestTags.Negative, ReportAsync),
                Case("triage_is_checked", "A triage decision needs a classification, a priority, and a routing with a reason", TestTags.Negative, TriageAsync),
                Case("schema_check", "A JSON Schema check reports each error by its path, and a keyword it does not know is refused, not ignored", TestTags.Negative, SchemaAsync),
                Case("employee_contract_is_validated", "An employee's schemas and checks are checked when they are saved", TestTags.Negative, ContractAsync),
                Case("submit_meets_the_result_schema", "A submission that does not match the employee's result schema comes back with the errors and is not stored", TestTags.Negative, SubmitAsync),
                Case("output_checks", "Schema, artifact, link and length checks each say what is wrong, and say nothing when the result is right", TestTags.Negative, ChecksAsync),
                Case("one_repair_then_failure", "A result that fails a check gets one repair attempt with the errors quoted, then fails the stage", TestTags.Negative, RepairAsync),
                Case("good_result_passes", "A Research stage whose result passes its checks finishes without a repository change", TestTags.Positive, PassAsync),
                Case("untrusted_input_is_recorded", "A run that was given marked content is recorded with its sources, once for each place", TestTags.Positive, RecordAsync)
            });
        }

        private static Task ReportAsync(CancellationToken ct)
        {
            StageSubmissionCheck ok = Check(StageSubmissionKindEnum.Report, DutyEnum.Research, ReportJson);
            AssertTrue(ok.Accepted, String.Join("; ", ok.Errors));
            string rendered = StageSubmissionText.Render(ok.Submission!);
            AssertContains(Link, rendered);
            AssertTrue(CompletionLine.HasCompletionLine(rendered), rendered);

            StageSubmissionCheck bad = Check(StageSubmissionKindEnum.Report, DutyEnum.Research, "{\"summary\":\"\",\"sources\":[{\"title\":\"x\",\"url\":\"file:///etc/passwd\"}],\"confidence\":\"sure\"}");
            AssertFalse(bad.Accepted);
            string errors = String.Join("\n", bad.Errors);
            foreach (string expected in new[] { "summary is required", "body or bodyArtifactId", "sources[0].url", "confidence must be high, medium or low" }) AssertContains(expected, errors);
            AssertFalse(Check(StageSubmissionKindEnum.Report, DutyEnum.Research, "{\"summary\":\"s\",\"body\":\"b\",\"sources\":[],\"confidence\":\"low\"}").Accepted, "no source");
            AssertFalse(Check(StageSubmissionKindEnum.Report, DutyEnum.Build, ReportJson).Accepted, "a Worker submits a result");
            return Task.CompletedTask;
        }

        private static Task TriageAsync(CancellationToken ct)
        {
            const string good = "{\"classification\":\"bug\",\"priority\":\"high\",\"duplicates\":[{\"reference\":\"#12\"}],\"routing\":{\"decision\":\"route\",\"target\":\"Billing\",\"reason\":\"It is about invoices.\"},\"summary\":\"Invoices show the wrong tax.\"}";
            StageSubmissionCheck ok = Check(StageSubmissionKindEnum.Triage, DutyEnum.Triage, good);
            AssertTrue(ok.Accepted, String.Join("; ", ok.Errors));
            AssertContains("Billing", StageSubmissionText.Render(ok.Submission!));
            string noTarget = String.Join("\n", Check(StageSubmissionKindEnum.Triage, DutyEnum.Triage, good.Replace("\"target\":\"Billing\",", "")).Errors);
            AssertContains("routing.target", noTarget);
            string wrong = String.Join("\n", Check(StageSubmissionKindEnum.Triage, DutyEnum.Triage, good.Replace("\"high\"", "\"asap\"").Replace("\"route\"", "\"forward\"")).Errors);
            AssertContains("priority must be", wrong);
            AssertContains("routing.decision must be", wrong);
            return Task.CompletedTask;
        }

        private static Task SchemaAsync(CancellationToken ct)
        {
            AssertNull(JsonSchemaCheck.TryRead("{\"type\":\"object\",\"required\":[\"amount\"],\"additionalProperties\":false,\"properties\":{\"amount\":{\"type\":\"number\",\"minimum\":0},\"tags\":{\"type\":\"array\",\"maxItems\":1,\"items\":{\"enum\":[\"a\",\"b\"]}}}}", out JsonSchemaNode? schema));
            AssertEqual(0, JsonSchemaCheck.Check(schema!, "{\"amount\":2,\"tags\":[\"a\"]}").Count);
            string errors = String.Join("\n", JsonSchemaCheck.Check(schema!, "{\"amount\":-1,\"tags\":[\"a\",\"z\"],\"more\":1}"));
            foreach (string part in new[] { "amount", "tags", "more" }) AssertContains(part, errors);
            AssertTrue(JsonSchemaCheck.Check(schema!, "{}").Count > 0, "a required field");
            AssertTrue(JsonSchemaCheck.Check(schema!, "not json").Count > 0, "not JSON");
            foreach (string refused in new[] { "{\"$ref\":\"https://example.com/s.json\"}", "{\"allOf\":[]}", "{\"type\":\"money\"}", "{\"pattern\":\"(\"}", "[]", "{" })
                AssertNotNull(JsonSchemaCheck.TryRead(refused, out JsonSchemaNode? _), refused);
            return Task.CompletedTask;
        }

        private static Task ContractAsync(CancellationToken ct)
        {
            AssertNull(EmployeeResultContract.Validate(new Employee("a", "t")));
            AssertContains("InputSchema", EmployeeResultContract.Validate(new Employee("a", "t") { InputSchema = "{\"$ref\":\"x\"}" })!);
            AssertContains("ResultSchema", EmployeeResultContract.Validate(new Employee("a", "t") { ResultSchema = "nope" })!);
            AssertNotNull(EmployeeResultContract.Validate(new Employee("a", "t") { OutputChecks = new List<StageOutputCheck> { new StageOutputCheck { Kind = StageOutputCheckKindEnum.SchemaValid } } }), "a schema check without a schema");
            AssertNotNull(EmployeeResultContract.Validate(new Employee("a", "t") { OutputChecks = new List<StageOutputCheck> { new StageOutputCheck { Kind = StageOutputCheckKindEnum.LengthWithin } } }), "a length check without a limit");
            return Task.CompletedTask;
        }

        private static async Task SubmitAsync(CancellationToken ct)
        {
            using Rig rig = await Rig.CreateAsync(e => e.ResultSchema = "{\"type\":\"object\",\"properties\":{\"summary\":{\"type\":\"string\",\"maxLength\":5}}}").ConfigureAwait(false);
            StageSubmitResult refused = await rig.SubmitAsync(ReportJson).ConfigureAwait(false);
            AssertFalse(refused.Accepted);
            AssertContains("resultSchema", refused.Errors.Single());
            AssertContains("summary", refused.Errors.Single());
            AssertNull(await rig.Db.Driver.StageSubmissions.ReadLatestForAttemptAsync(rig.Mission.Id, HandoffArtifact.AttemptIdFor(rig.Mission.Id, rig.Mission.StartedUtc), ct).ConfigureAwait(false));
            StageSubmitResult stored = await rig.SubmitAsync(ReportJson.Replace("The limit is 50.", "50")).ConfigureAwait(false);
            AssertTrue(stored.Accepted, String.Join("; ", stored.Errors));
        }

        private static async Task ChecksAsync(CancellationToken ct)
        {
            using Rig rig = await Rig.CreateAsync(e =>
            {
                e.ResultSchema = "{\"type\":\"object\"}";
                e.OutputChecks = new List<StageOutputCheck>
                {
                    new StageOutputCheck { Kind = StageOutputCheckKindEnum.SchemaValid },
                    new StageOutputCheck { Kind = StageOutputCheckKindEnum.ArtifactPresent },
                    new StageOutputCheck { Kind = StageOutputCheckKindEnum.LinksResolve },
                    new StageOutputCheck { Kind = StageOutputCheckKindEnum.LengthWithin, Limit = 20 }
                };
            }).ConfigureAwait(false);
            StageOutputCheckRunner runner = new StageOutputCheckRunner(rig.Db.Driver, Quiet(), rig.Outbound, new Artifacts());
            rig.Mission.AgentOutput = "nothing here that helps at all";
            string none = String.Join("\n", await runner.CheckAsync(rig.Mission, ct).ConfigureAwait(false));
            foreach (string part in new[] { "no structured result", "names no artifact", "no source link", "characters long" }) AssertContains(part, none);

            rig.Mission.AgentOutput = "See atf_known_Ab1.";
            await rig.SubmitAsync(ReportJson.Replace("The provider documents a limit of 50 requests.", "See atf_known_Ab1.")).ConfigureAwait(false);
            AssertEqual("", String.Join("\n", await runner.CheckAsync(rig.Mission, ct).ConfigureAwait(false)));
            rig.Outbound.Statuses[Link] = HttpStatusCode.Gone;
            AssertContains(Link + " answered 410", String.Join("\n", await runner.CheckAsync(rig.Mission, ct).ConfigureAwait(false)));
            rig.Outbound.Statuses.Clear();
            rig.Outbound.Refused.Add(Link);
            AssertContains("did not answer", String.Join("\n", await runner.CheckAsync(rig.Mission, ct).ConfigureAwait(false)), "the policy decides what a check may reach");
            rig.Mission.AgentOutput = "atf_gone";
            AssertContains("no artifact atf_gone", String.Join("\n", await runner.CheckAsync(rig.Mission, ct).ConfigureAwait(false)));
        }

        private static async Task RepairAsync(CancellationToken ct)
        {
            using Rig rig = await Rig.CreateAsync(e => e.OutputChecks = new List<StageOutputCheck> { new StageOutputCheck { Kind = StageOutputCheckKindEnum.LinksResolve } }).ConfigureAwait(false);
            rig.Outbound.Statuses[Link] = HttpStatusCode.NotFound;
            await rig.SubmitAsync(ReportJson).ConfigureAwait(false);
            await rig.CompleteAsync().ConfigureAwait(false);
            Mission repaired = await rig.ReadAsync().ConfigureAwait(false);
            AssertNotEqual(MissionStatusEnum.Failed, repaired.Status, "repaired first: " + repaired.FailureReason);
            AssertEqual(1, repaired.OutputRepairAttempts);
            AssertContains(Link + " answered 404", MissionNotes.EffectiveDescription(repaired), "the repair quotes the error");

            await rig.RunAgainAsync(repaired).ConfigureAwait(false);
            await rig.SubmitAsync(ReportJson).ConfigureAwait(false);
            await rig.CompleteAsync().ConfigureAwait(false);
            Mission failed = await rig.ReadAsync().ConfigureAwait(false);
            AssertEqual(MissionStatusEnum.Failed, failed.Status);
            AssertEqual(MissionFailureKindEnum.InvalidOutput, failed.FailureKind);
            AssertContains("answered 404", failed.FailureReason ?? "");
            AssertEqual(1, failed.OutputRepairAttempts, "one repair only");
        }

        private static async Task PassAsync(CancellationToken ct)
        {
            using Rig rig = await Rig.CreateAsync(e => e.OutputChecks = new List<StageOutputCheck> { new StageOutputCheck { Kind = StageOutputCheckKindEnum.LinksResolve } }).ConfigureAwait(false);
            await rig.SubmitAsync(ReportJson).ConfigureAwait(false);
            await rig.CompleteAsync().ConfigureAwait(false);
            Mission done = await rig.ReadAsync().ConfigureAwait(false);
            AssertNotEqual(MissionStatusEnum.Failed, done.Status, done.FailureReason);
            AssertEqual(0, done.OutputRepairAttempts);
            AssertContains("The limit is 50.", done.AgentOutput ?? "", "the report is the stage's output");
        }

        private static async Task RecordAsync(CancellationToken ct)
        {
            using Rig rig = await Rig.CreateAsync(null).ConfigureAwait(false);
            string prompt = "Do it.\n" + UntrustedContent.Wrap(UntrustedSourceEnum.ResearchResult, "a", "mission msn_x") + "\n" + UntrustedContent.Wrap(UntrustedSourceEnum.GitHubIssue, "b") + "\n" + UntrustedContent.Wrap(UntrustedSourceEnum.GitHubIssue, "c");
            List<string> sources = UntrustedInputRecorder.SourcesOf(prompt);
            AssertEqual(2, sources.Count, String.Join(", ", sources));
            AssertEqual(0, UntrustedInputRecorder.SourcesOf("a plain prompt").Count);
            await UntrustedInputRecorder.RecordAsync(rig.Db.Driver, Quiet(), rig.Mission, "instructions", sources, ct).ConfigureAwait(false);
            await UntrustedInputRecorder.RecordAsync(rig.Db.Driver, Quiet(), rig.Mission, "prompt", new List<string>(), ct).ConfigureAwait(false);
            ArmadaEvent recorded = (await rig.Db.Driver.Events.EnumerateByTypeAsync(UntrustedInputRecorder.EventType, 10, ct).ConfigureAwait(false)).Single();
            AssertEqual(rig.Mission.Id, recorded.MissionId);
            AssertEqual(rig.Mission.EmployeeId, recorded.EmployeeId);
            UntrustedInputPayload payload = JsonSerializer.Deserialize<UntrustedInputPayload>(recorded.Payload!)!;
            AssertEqual("instructions", payload.Where);
            AssertEqual(2, payload.Sources.Count);
        }

        private static StageSubmissionCheck Check(StageSubmissionKindEnum kind, DutyEnum duty, string json)
        {
            return StageSubmissionValidator.Check(kind, duty, json, Constants.DefaultMaxHierarchyDepth);
        }

        private static LoggingModule Quiet()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag });
        }

        private sealed class Artifacts : IStageArtifactLookup
        {
            public Task<bool> ExistsAsync(string? tenantId, string artifactId, CancellationToken token = default)
            {
                return Task.FromResult(artifactId == "atf_known_Ab1");
            }
        }

        private sealed class Rig : IDisposable
        {
            internal TestDatabase Db { get; private set; } = null!;

            internal StubOutboundPolicy Outbound { get; } = new StubOutboundPolicy();

            internal Mission Mission { get; private set; } = null!;

            private Captain _Captain = null!;
            private MissionService _Missions = null!;

            internal static async Task<Rig> CreateAsync(Action<Employee>? configure)
            {
                Rig rig = new Rig { Db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false) };
                string root = TestTemp.NewDirectory("nocode");
                ArmadaSettings settings = new ArmadaSettings { DocksDirectory = Path.Combine(root, "docks"), ReposDirectory = Path.Combine(root, "repos"), LogDirectory = Path.Combine(root, "logs") };
                IGitService git = new DirCreatingGitService();
                IDockService docks = new DockService(Quiet(), rig.Db.Driver, settings, git);
                CaptainService captains = new CaptainService(Quiet(), rig.Db.Driver, settings, git, docks);
                rig._Missions = new MissionService(Quiet(), rig.Db.Driver, settings, docks, captains, git: git) { OutboundPolicy = rig.Outbound };
                rig._Missions.OnGetMissionOutput = _ => "Done.\n[ARMADA:RESULT] COMPLETE\nSee the report.";

                Employee employee = new Employee("Scout", "employee.scout") { TenantId = Constants.DefaultTenantId, Duties = new List<DutyEnum> { DutyEnum.Research } };
                configure?.Invoke(employee);
                await rig.Db.Driver.Employees.CreateAsync(employee).ConfigureAwait(false);
                Vessel vessel = await rig.Db.Driver.Vessels.CreateAsync(new Vessel("nocode", "https://example.invalid/nocode.git") { LocalPath = Path.Combine(root, "bare"), WorkingDirectory = Path.Combine(root, "work"), DefaultBranch = "main" }).ConfigureAwait(false);
                Captain captain = await CaptainAssignmentFixture.CreateAsync(rig.Db.Driver, new Captain("scout-captain", AgentRuntimeEnum.Codex) { State = CaptainStateEnum.Working }).ConfigureAwait(false);
                Voyage voyage = await rig.Db.Driver.Voyages.CreateAsync(new Voyage("look") { Status = VoyageStatusEnum.InProgress }).ConfigureAwait(false);
                Directory.CreateDirectory(Path.Combine(root, "dock"));
                Dock dock = await rig.Db.Driver.Docks.CreateAsync(new Dock(vessel.Id) { CaptainId = captain.Id, WorktreePath = Path.Combine(root, "dock"), BranchName = "armada/scout/look", Active = true }).ConfigureAwait(false);
                rig.Mission = await rig.Db.Driver.Missions.CreateAsync(new Mission("Look it up", "What is the limit?")
                {
                    TenantId = Constants.DefaultTenantId, VesselId = vessel.Id, VoyageId = voyage.Id, EmployeeId = employee.Id, EmployeeName = employee.Name, Duty = DutyEnum.Research,
                    Status = MissionStatusEnum.InProgress, CaptainId = captain.Id, DockId = dock.Id, BranchName = dock.BranchName, StartedUtc = DateTime.UtcNow.AddMinutes(-5)
                }).ConfigureAwait(false);
                captain.Assignment = rig.Mission;
                await CaptainAssignmentFixture.UpdateAsync(rig.Db.Driver, captain).ConfigureAwait(false);
                rig._Captain = captain;
                return rig;
            }

            internal Task<StageSubmitResult> SubmitAsync(string json)
            {
                return new StageSubmissionService(Db.Driver, Quiet()).SubmitAsync(Mission, StageSubmissionKindEnum.Report, json, StageSubmissionSourceEnum.Mcp);
            }

            internal Task CompleteAsync()
            {
                return _Missions.HandleCompletionAsync(_Captain, Mission.Id);
            }

            internal async Task<Mission> ReadAsync()
            {
                return (await Db.Driver.Missions.ReadAsync(Mission.Id).ConfigureAwait(false))!;
            }

            internal async Task RunAgainAsync(Mission repaired)
            {
                repaired.Status = MissionStatusEnum.InProgress;
                repaired.CaptainId = _Captain.Id;
                repaired.DockId = Mission.DockId;
                repaired.StartedUtc = DateTime.UtcNow;
                await Db.Driver.Missions.UpdateAsync(repaired).ConfigureAwait(false);
                Mission = repaired;
                _Captain = (await Db.Driver.Captains.ReadAsync(_Captain.Id).ConfigureAwait(false))!;
                _Captain.State = CaptainStateEnum.Working;
                _Captain.Assignment = repaired;
                await CaptainAssignmentFixture.UpdateAsync(Db.Driver, _Captain).ConfigureAwait(false);
            }

            public void Dispose()
            {
                Db.Dispose();
            }
        }
    }
}
