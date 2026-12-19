namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Kit;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;

    /// <summary>
    /// An Admiral with a waiting plan, artifacts, tool servers, a scratch workspace and a mission without a repository.
    /// </summary>
    internal static class TuiPlanningFixtures
    {
        internal const string PlanId = "msn_plan";
        internal const string QuestionId = "msn_ask";
        internal static readonly DateTime When = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

        internal static StubHttpHandler Server(bool regular = false)
        {
            StubHttpHandler stub = regular ? TuiEntityFixtures.RegularUserServer() : TuiEntityFixtures.Server();
            Employee[] employees = new[] { Engineer(), Senior(), Researcher() };
            stub.Page("/api/v1/employees/enumerate", "[" + String.Join(",", employees.Select(e => ArmadaJson.Serialize(e))) + "]");
            foreach (Employee employee in employees)
            {
                string path = "/api/v1/employees/" + employee.Id;
                stub.Json("GET", path, ArmadaJson.Serialize(employee));
                stub.Page(path + "/revisions/enumerate", "[]");
                stub.Page(path + "/authority/enumerate", "[]");
                stub.Json("GET", path + "/envelopes", ArmadaJson.Serialize(Envelopes(employee)));
                stub.Json("PUT", path + "/envelopes", ArmadaJson.Serialize(Envelopes(employee)));
                stub.Json("GET", path + "/tool-grants", ArmadaJson.Serialize(new EmployeeToolGrants { EmployeeId = employee.Id, Grants = new List<EmployeeToolGrant> { Grant(employee.Id) } }));
                stub.Json("POST", path + "/tool-grants", ArmadaJson.Serialize(Grant(employee.Id)));
                stub.Json("DELETE", path + "/tool-grants/tsv_docs", "{}");
            }

            stub.Page("/api/v1/trials/enumerate", "[]");
            stub.Json("GET", "/api/v1/captains", TuiEntityFixtures.Page("{\"Id\":\"cpt_small\",\"Name\":\"Small one\",\"State\":\"Idle\"}", "{\"Id\":\"cpt_strong\",\"Name\":\"Strong one\",\"State\":\"Idle\"}"));
            stub.Json("GET", "/api/v1/plans/" + PlanId + "/fit", ArmadaJson.Serialize(Plan()));
            for (int slice = 1; slice <= 4; slice++) stub.Json("PUT", "/api/v1/plans/" + PlanId + "/slices/" + slice + "/target", ArmadaJson.Serialize(Plan(true)));
            stub.Json("GET", "/api/v1/missions/" + PlanId, ArmadaJson.Serialize(PlanMission()));
            stub.Json("GET", "/api/v1/missions/" + QuestionId, ArmadaJson.Serialize(Question()));
            stub.Json("POST", "/api/v1/missions", ArmadaJson.Serialize(Question()));
            foreach (string id in new[] { PlanId, QuestionId })
            {
                stub.Json("GET", "/api/v1/missions/" + id + "/log", "{\"MissionId\":\"" + id + "\",\"Log\":\"\",\"Lines\":0,\"TotalLines\":0}");
                stub.Json("GET", "/api/v1/missions/" + id + "/assignment", ArmadaJson.Serialize(Why(id)));
            }

            stub.Page("/api/v1/artifacts/enumerate", "[" + String.Join(",", new[] { Report(), Table(), Picture() }.Select(a => ArmadaJson.Serialize(a))) + "]");
            File(stub, Report(), "# Which one costs less\n\nThe **second** proposal costs 12 percent less.\n\n- Read both offers\n- Compared the totals\n");
            File(stub, Table(), "Offer,Total,Status\nFirst,\"1,200\",Pending\nSecond,1060,\"Ready, signed\"\n");
            File(stub, Picture(), "not shown");
            stub.Page("/api/v1/tool-servers/enumerate", "[" + ArmadaJson.Serialize(Docs()) + "," + ArmadaJson.Serialize(Tickets()) + "]");
            foreach (ToolServer server in new[] { Docs(), Tickets() })
            {
                string path = "/api/v1/tool-servers/" + server.Id;
                stub.Json("GET", path, ArmadaJson.Serialize(server));
                stub.Json("PUT", path, ArmadaJson.Serialize(server));
                stub.Json("DELETE", path, "{}");
                stub.Json("POST", path + "/probe", ArmadaJson.Serialize(new ToolServerProbeResult { ToolServerId = server.Id, Health = ToolServerHealthEnum.Healthy, Tools = new List<string> { "search", "read" } }));
            }

            stub.Json("POST", "/api/v1/tool-servers", ArmadaJson.Serialize(Docs()));
            stub.Page("/api/v1/scratch-workspaces/enumerate", "[" + ArmadaJson.Serialize(Scratch()) + "," + ArmadaJson.Serialize(Kept()) + "]");
            stub.Json("GET", "/api/v1/scratch-workspaces/swk_1", ArmadaJson.Serialize(Scratch()));
            stub.Json("POST", "/api/v1/scratch-workspaces/swk_1/clean", ArmadaJson.Serialize(Scratch()));
            stub.Json("GET", "/api/v1/workspace/scratch/swk_1/tree", Tree(Entry("notes", true), Entry("summary.md", false), Entry("picture.png", false)));
            stub.Json("GET", "/api/v1/workspace/scratch/swk_1/file", ArmadaJson.Serialize(new WorkspaceFileResponse { Path = "summary.md", Name = "summary.md", Content = "The second one costs less.\n", ContentHash = "hash_1", IsEditable = true, SizeBytes = 27 }));
            stub.Json("PUT", "/api/v1/workspace/scratch/swk_1/file", ArmadaJson.Serialize(new WorkspaceSaveResult { Path = "summary.md", ContentHash = "hash_2" }));
            stub.Json("GET", "/api/v1/workspace/scratch/swk_1/search", ArmadaJson.Serialize(new WorkspaceSearchResult { Query = "costs", TotalMatches = 1, Matches = new List<WorkspaceSearchMatch> { new WorkspaceSearchMatch { Path = "summary.md", LineNumber = 1, Preview = "The second one costs less." } } }));
            return stub;
        }

        internal static void File(StubHttpHandler stub, Artifact artifact, string content)
        {
            stub.Json("GET", "/api/v1/artifacts/" + artifact.Id, ArmadaJson.Serialize(artifact));
            stub.Json("DELETE", "/api/v1/artifacts/" + artifact.Id, "{}");
            stub.On("GET", "/api/v1/artifacts/" + artifact.Id + "/content", body =>
            {
                HttpResponseMessage answer = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Encoding.UTF8.GetBytes(content)) };
                answer.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                return answer;
            });
        }

        internal static Employee Engineer()
        {
            return new Employee("Engineer", "employee.worker") { Id = "emp_eng", TenantId = "ten_default", Title = "Builds small changes", Duties = new List<DutyEnum> { DutyEnum.Build } };
        }

        internal static Employee Senior()
        {
            return new Employee("Senior Engineer", "employee.worker") { Id = "emp_senior", TenantId = "ten_default", Title = "Builds large changes", Duties = new List<DutyEnum> { DutyEnum.Build } };
        }

        internal static Employee Researcher()
        {
            return new Employee("Researcher", "employee.worker") { Id = "emp_res", TenantId = "ten_default", Title = "Answers questions", Duties = new List<DutyEnum> { DutyEnum.Research } };
        }

        internal static Mission PlanMission()
        {
            return new Mission("Break down the billing export", "Plan it") { Id = PlanId, TenantId = "ten_default", VoyageId = "vyg_1", VesselId = "vsl_demo", Status = MissionStatusEnum.Review, Duty = DutyEnum.Plan, EmployeeName = "Architect", RequiresReview = true, CreatedUtc = When };
        }

        internal static Mission Question()
        {
            return new Mission("Which offer costs less?", "Compare both offers") { Id = QuestionId, TenantId = "ten_default", Status = MissionStatusEnum.Complete, WorkspaceKind = WorkspaceKindEnum.Scratch, EmployeeId = "emp_res", EmployeeName = "Researcher", Duty = DutyEnum.Research, CreatedUtc = When };
        }

        internal static MissionAssignmentExplanation Why(string missionId)
        {
            return new MissionAssignmentExplanation
            {
                MissionId = missionId, EmployeeId = "emp_res", EmployeeName = "Researcher", Duty = DutyEnum.Research, EmployeeReason = "You named Researcher.", CaptainId = "cpt_small", CaptainName = "Small one", Model = "small-model", Tier = CaptainTierEnum.Economy,
                Chooser = RoutingChooserEnum.Default, Summary = "Small one was idle and passes this kind of work most often.", FitResult = "Fits",
                PassedOver = new List<AssignmentCandidate> { new AssignmentCandidate { CaptainId = "cpt_strong", CaptainName = "Strong one", Reason = "Busy with another mission" } },
                TrackRecord = new List<FirstPassRate> { new FirstPassRate { EmployeeId = "emp_res", Verified = 10, FirstPass = 9 } }
            };
        }

        internal static PlanFitReport Plan(bool moved = false)
        {
            PlanFitReport report = new PlanFitReport { PlanId = PlanId, ContractVersion = 5, Fits = false, Result = SliceFitResultEnum.NoCandidate, Summary = "2 slices do not fit" };
            report.Slices.Add(Slice(1, "Add the export button", SliceFitResultEnum.Fits, 2, 8, 12000));
            SliceFit large = Slice(2, "Move every invoice table to the new schema", moved ? SliceFitResultEnum.Fits : SliceFitResultEnum.TooLarge, 14, 60, 90000);
            if (moved)
            {
                large.EmployeeId = "emp_senior";
                large.EmployeeName = "Senior Engineer";
                large.ChosenBy = SliceChoiceSourceEnum.Person;
                large.Limit = new SliceLimit { MaxFiles = 30, MaxSteps = 120, MaxContextTokens = 200000, Sources = new List<string> { "the envelope of Senior Engineer" } };
            }

            report.Slices.Add(large);
            SliceFit nobody = Slice(3, "Write the settlement job", SliceFitResultEnum.NoCandidate, 2, 9, 16000);
            nobody.Tier = CaptainTierEnum.Premium;
            nobody.Reasons = new List<string> { "No captain can take it", "Small one: is Economy and the slice asks for Premium" };
            report.Slices.Add(nobody);
            SliceFit unknown = Slice(4, "Update the docs", SliceFitResultEnum.Unknown, 0, 0, 0);
            unknown.Estimate = null;
            unknown.ChosenBy = SliceChoiceSourceEnum.Default;
            report.Slices.Add(unknown);
            report.Findings.Add(new PlanSliceFinding { Slice = 1, Field = "verifier", Code = PlanSliceFindingCodeEnum.VerifierIsBuilder, Message = "Engineer builds this slice and cannot also check it" });
            return report;
        }

        internal static Artifact Report()
        {
            return new Artifact { Id = "atf_report", TenantId = "ten_default", UserId = "usr_admin", Name = "answer.md", MediaType = "text/markdown", SizeBytes = 2048, Sha256 = new string('a', 64), Origin = ArtifactOriginEnum.Mission, MissionId = QuestionId, EmployeeId = "emp_res", LineageId = "lin_1", WrittenByAgent = true, CreatedUtc = When, ExpiresUtc = When.AddDays(30), Attachments = new List<ArtifactAttachment> { new ArtifactAttachment { ArtifactId = "atf_report", Kind = ArtifactAttachmentKindEnum.Mission, TargetId = QuestionId } } };
        }

        internal static Artifact Table()
        {
            return new Artifact { Id = "atf_table", TenantId = "ten_default", UserId = "usr_admin", Name = "offers.csv", MediaType = "text/csv", SizeBytes = 70, Origin = ArtifactOriginEnum.Person, CreatedUtc = When };
        }

        internal static Artifact Picture()
        {
            return new Artifact { Id = "atf_picture", TenantId = "ten_default", UserId = "usr_other", Name = "chart.png", MediaType = "image/png", SizeBytes = 20480, Origin = ArtifactOriginEnum.A2A, CreatedUtc = When };
        }

        internal static ToolServer Docs()
        {
            return new ToolServer { Id = "tsv_docs", TenantId = "ten_default", Name = "docs", Description = "Searches the handbook", Transport = ToolServerTransportEnum.Stdio, Command = "docs-mcp", Arguments = new List<string> { "--root", "/srv/docs" }, EffectClass = ToolServerEffectClassEnum.ReadOnly, Health = ToolServerHealthEnum.Healthy, ProbedTools = new List<string> { "search", "read" }, LastProbeUtc = When, CreatedByUserId = "usr_admin", CreatedUtc = When };
        }

        internal static ToolServer Tickets()
        {
            return new ToolServer { Id = "tsv_tickets", TenantId = "ten_default", Name = "tickets", Description = "Opens and closes tickets", Transport = ToolServerTransportEnum.Http, Url = "https://tickets.example.com/mcp", EffectClass = ToolServerEffectClassEnum.Writes, Health = ToolServerHealthEnum.Unknown, CreatedUtc = When };
        }

        internal static ScratchWorkspace Scratch()
        {
            return new ScratchWorkspace { Id = "swk_1", TenantId = "ten_default", UserId = "usr_admin", Kind = ScratchWorkspaceKindEnum.Mission, Status = ScratchWorkspaceStatusEnum.Ready, EmployeeId = "emp_res", MissionId = QuestionId, BytesUsed = 4096, CreatedUtc = When };
        }

        internal static ScratchWorkspace Kept()
        {
            return new ScratchWorkspace { Id = "swk_2", TenantId = "ten_default", UserId = "usr_other", Kind = ScratchWorkspaceKindEnum.Persistent, Status = ScratchWorkspaceStatusEnum.Pending, EmployeeId = "emp_eng", CreatedUtc = When };
        }

        internal static WorkspaceTreeEntry Entry(string path, bool directory)
        {
            return new WorkspaceTreeEntry { Name = path.Split('/').Last(), RelativePath = path, IsDirectory = directory, IsEditable = !directory, SizeBytes = directory ? null : 27, LastWriteUtc = When };
        }

        internal static string Tree(params WorkspaceTreeEntry[] entries)
        {
            return ArmadaJson.Serialize(new WorkspaceTreeResult { Entries = entries.ToList(), TotalRecords = entries.Length });
        }

        // The whole catalog, as the server sends it, in a language whose words are longer than the English ones.
        internal static void InGerman(TuiTestHost host)
        {
            string path = System.IO.Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "src", "Armada.Core", "Resources", "i18n", "armada.json");
            host.Tui.Context.Loc.SetCatalog(ArmadaJson.Deserialize<I18nCatalog>(System.IO.File.ReadAllText(path)));
            host.Tui.Context.Loc.SetLocale("de");
        }

        internal static ConfirmDialog Confirmation(TuiTestHost host, string title)
        {
            TuiEntityFixtures.WaitFor(host, () => host.App.Modals.Top is ConfirmDialog, title);
            TuiCase.Contains(host.Screen(), title, "the question");
            return (ConfirmDialog)host.App.Modals.Top!;
        }

        internal static bool Toasted(TuiTestHost host, string text)
        {
            return host.PumpUntil(() => host.Tui.Context.Notifications.ActiveToasts().Any(t => t.Text.Contains(text, StringComparison.Ordinal)));
        }

        private static SliceFit Slice(int number, string title, SliceFitResultEnum result, int files, int steps, int context)
        {
            return new SliceFit
            {
                Slice = number, Title = title, Duty = DutyEnum.Build, EmployeeId = "emp_eng", EmployeeName = "Engineer", EmployeeNamed = true, ChosenBy = SliceChoiceSourceEnum.Planner, Tier = CaptainTierEnum.Economy, TierFromEnvelope = number == 1, Result = result,
                CaptainTarget = number == 1 ? new CaptainTarget { Kind = CaptainTargetKindEnum.Captain, CaptainId = "cpt_small" } : null, Estimate = new SliceEstimate { Files = files, Steps = steps, ContextTokens = context }, Verifier = "emp_senior",
                Limit = new SliceLimit { MaxFiles = 3, MaxSteps = 12, MaxContextTokens = 32000, Sources = new List<string> { "the envelope of Engineer" } },
                CandidateCaptainIds = result == SliceFitResultEnum.Fits ? new List<string> { "cpt_small" } : new List<string>(), CandidateCaptainCount = result == SliceFitResultEnum.Fits ? 1 : 0
            };
        }

        private static EmployeeEnvelopeView Envelopes(Employee employee)
        {
            EmployeeEnvelopeView view = new EmployeeEnvelopeView { EmployeeId = employee.Id, EmployeeName = employee.Name };
            view.Configured.Add(new EmployeeEnvelope { EmployeeId = employee.Id, Duty = DutyEnum.Build, Tier = CaptainTierEnum.Economy, MaxFiles = 3, MaxSteps = 12, MaxContextTokens = 32000 });
            view.Measured.Add(new EnvelopeMeasurement { Duty = DutyEnum.Build, Tier = CaptainTierEnum.Economy, SizeBand = SizeBandEnum.Medium, MaxFiles = 8, MaxSteps = 40, MaxContextTokens = 64000, SampleCount = 10, FirstPassCount = 9, AttemptsRead = 14, Summary = "9 of the last 10 Medium tasks passed the first time." });
            view.Measured.Add(new EnvelopeMeasurement { Duty = DutyEnum.Build, Tier = CaptainTierEnum.Premium, SampleCount = 2, FirstPassCount = 1, AttemptsRead = 2, Summary = "Not enough finished work." });
            return view;
        }

        private static EmployeeToolGrant Grant(string employeeId)
        {
            return new EmployeeToolGrant { TenantId = "ten_default", EmployeeId = employeeId, ToolServerId = "tsv_docs", ToolServerName = "docs", EffectClass = ToolServerEffectClassEnum.ReadOnly, GrantedByUserId = "usr_admin", CreatedUtc = When };
        }
    }
}
