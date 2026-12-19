namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Envelopes and the fit check over REST, the .NET client, the WebSocket and MCP (AG-6.19 to AG-6.22).
    /// </summary>
    public sealed class PlanFitSurfaceSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.PlanFit";
        private readonly StubCaptainBehavior _Behavior = new StubCaptainBehavior();

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("client", "The .NET client sets an envelope, previews a plan against it, and reads the refusals", TestTags.Positive, ClientAsync),
                Case("voyage_refused", "A voyage with a slice too large answers 400 PlanDoesNotFit with the report, and creates nothing", TestTags.Negative, VoyageAsync),
                Case("socket_and_mcp", "The commands and tools answer over the WebSocket and MCP", TestTags.Positive, SocketAndMcpAsync),
                Case("live_plan", "While a live plan waits for review its slices are given to captains over REST and MCP; a subscriber hears plan.fit when it is dispatched, and the missions follow the choice", TestTags.Positive, LivePlanAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Envelopes and the fit check over REST, WebSocket and MCP", cases);
        }

        private static async Task ClientAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "fit-a").ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "fit-b").ConfigureAwait(false);
            using ArmadaClient mine = Client(fx, admin);
            using ArmadaClient other = Client(fx, stranger);
            Employee builder = await BuilderAsync(mine).ConfigureAwait(false);
            EmployeeEnvelopeView view = (await mine.Envelopes.SetAsync(builder.Id, new EmployeeEnvelopeRequest { Duty = DutyEnum.Build, MaxFiles = 3 }).ConfigureAwait(false))!;
            AssertEqual(3, view.Configured.Single().MaxFiles);
            AssertEqual(1, (await mine.Envelopes.ReadAsync(builder.Id).ConfigureAwait(false))!.Configured.Count);
            await ExpectAsync(404, () => other.Envelopes.ReadAsync(builder.Id)).ConfigureAwait(false);
            await ExpectAsync(404, () => other.Envelopes.SetAsync(builder.Id, new EmployeeEnvelopeRequest { MaxFiles = 1 })).ConfigureAwait(false);
            await ExpectAsync(400, () => mine.Envelopes.SetAsync(builder.Id, new EmployeeEnvelopeRequest { MaxFiles = -1 })).ConfigureAwait(false);

            PlanFitReport report = (await mine.Envelopes.PreviewFitAsync(new PlanFitPreviewRequest { Plan = Plan(9) }).ConfigureAwait(false))!;
            AssertFalse(report.Fits, report.Summary);
            AssertTrue(report.Findings.Any(f => f.Slice == 1 && f.Field == "missions[1].estimate" && f.Code == PlanSliceFindingCodeEnum.TooLarge), String.Join(" | ", report.Findings));
            await ExpectAsync(400, () => mine.Envelopes.PreviewFitAsync(new PlanFitPreviewRequest())).ConfigureAwait(false);
            await ExpectAsync(404, () => mine.Envelopes.SetSliceTargetAsync("msn_missing", 1, new SliceTargetRequest { Tier = CaptainTierEnum.Economy })).ConfigureAwait(false);
            await ExpectAsync(404, () => mine.Envelopes.ReadFitAsync("msn_missing")).ConfigureAwait(false);
        }

        private static async Task VoyageAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "fit-voyage").ConfigureAwait(false);
            using ArmadaClient mine = Client(fx, admin);
            Employee builder = await BuilderAsync(mine).ConfigureAwait(false);
            await mine.Envelopes.SetAsync(builder.Id, new EmployeeEnvelopeRequest { MaxFiles = 3 }).ConfigureAwait(false);
            Vessel vessel = (await mine.Vessels.CreateAsync(new Vessel { Name = "fit-vessel", RepoUrl = TestRepoHelper.GetLocalBareRepoUrl() }).ConfigureAwait(false))!;
            using HttpClient http = new HttpClient { BaseAddress = new Uri(fx.BaseUrl) };
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin.BearerToken);
            using HttpResponseMessage response = await http.PostAsync("/api/v1/voyages", JsonHelper.ToJsonContent(new
            {
                Title = "Too large",
                VesselId = vessel.Id,
                Missions = new[] { new { Title = "Big", Description = "d", Employee = builder.Name, Estimate = new { files = 9 } } }
            })).ConfigureAwait(false);
            string text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertEqual(HttpStatusCode.BadRequest, response.StatusCode, text);
            AssertContains("PlanDoesNotFit", text);
            AssertContains("missions[1].estimate", text);
            AssertContains("\"Report\"", text);
            using HttpResponseMessage list = await http.PostAsync("/api/v1/voyages/enumerate", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false);
            AssertEqual(0L, (await JsonHelper.DeserializeAsync<EnumerationResult<Voyage>>(list).ConfigureAwait(false)).TotalRecords, "nothing created");
        }

        private static async Task SocketAndMcpAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "fit-mcp").ConfigureAwait(false);
            using ArmadaClient mine = Client(fx, admin);
            Employee builder = await BuilderAsync(mine).ConfigureAwait(false);
            using ArmadaSocket socket = await ConnectAsync(fx, admin.BearerToken).ConfigureAwait(false);
            EmployeeEnvelopeView view = (await socket.CommandAsync<EmployeeEnvelopeView>("set_employee_envelope", new ArmadaSocketCommand(builder.Id) { Data = new EmployeeEnvelopeRequest { MaxFiles = 3 } }).ConfigureAwait(false))!;
            AssertEqual(3, view.Configured.Single().MaxFiles);
            AssertEqual(1, (await socket.CommandAsync<EmployeeEnvelopeView>("get_employee_envelopes", new ArmadaSocketCommand(builder.Id)).ConfigureAwait(false))!.Configured.Count);
            AssertFalse((await socket.CommandAsync<PlanFitReport>("preview_fit", new ArmadaSocketCommand { Data = new PlanFitPreviewRequest { Plan = Plan(9) } }).ConfigureAwait(false))!.Fits);

            using HttpClient mcp = new HttpClient { BaseAddress = fx.McpClient.BaseAddress };
            mcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin.BearerToken);
            AssertContains("\"MaxFiles\":5", Compact(await CallAsync(mcp, "set_employee_envelope", new { employeeId = builder.Id, maxFiles = 5 }).ConfigureAwait(false)));
            AssertContains("TooLarge", await CallAsync(mcp, "preview_fit", new { plan = Plan(9) }).ConfigureAwait(false));
            AssertContains("NotFound", await CallAsync(mcp, "set_slice_target", new { planId = "msn_missing", sliceNumber = 1, tier = "Economy" }).ConfigureAwait(false));
        }

        private async Task LivePlanAsync(E2EServerFixture fx)
        {
            ArchitectPlan plan = PlanFitHarness.PlanOf(2, 2);
            string answer = "```armada-plan\n" + JsonSerializer.Serialize(plan) + "\n```\n[ARMADA:RESULT] COMPLETE";
            _Behavior.OnMission = launch => launch.Prompt.Contains("armada-plan", StringComparison.Ordinal)
                ? new StubMissionScript { Commit = false, Lines = answer.Split('\n').ToList(), FinalMessage = answer } : new StubMissionScript();
            StubCaptainRuntime.Install(fx.Server, _Behavior);
            using ArmadaClient admin = LiveServerSetup.Admin(fx);
            Captain captain = await LiveServerSetup.CreateCaptainAsync(admin, "fit-live").ConfigureAwait(false);
            captain = (await fx.Server.Database.Captains.ReadAsync(captain.Id).ConfigureAwait(false))!;
            captain.Tier = CaptainTierEnum.Economy;
            await fx.Server.Database.Captains.UpdateAsync(captain).ConfigureAwait(false);
            AssertTrue((await admin.Envelopes.PreviewFitAsync(new PlanFitPreviewRequest { Plan = plan }).ConfigureAwait(false))!.Findings.Count == 0, "the plan itself has no finding");
            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(admin, "fit-live").ConfigureAwait(false);
            Pipeline pipeline = (await admin.Pipelines.CreateAsync(new Pipeline
            {
                Name = "FitLive" + Guid.NewGuid().ToString("N").Substring(0, 8),
                Stages = new List<PipelineStage> { new PipelineStage { EmployeeName = "Architect", Order = 1, RequiresReview = true }, new PipelineStage { EmployeeName = "Worker", Order = 2 } }
            }).ConfigureAwait(false))!;

            using ArmadaSocket socket = await ConnectAsync(fx, fx.AdminToken).ConfigureAwait(false);
            TaskCompletionSource<string> heard = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            string planId = "";
            socket.MessageReceived += (sender, message) => { if (message.Type == "plan.fit" && planId.Length > 0 && message.RawJson.Contains(planId, StringComparison.Ordinal)) heard.TrySetResult(message.RawJson); };
            VoyageCreateRequest request = new VoyageCreateRequest { Title = "Live plan", VesselId = setup.Vessel.Id, Pipeline = pipeline.Name };
            request.Missions.Add(new DispatchRequest { Title = "Plan it", Description = "Plan it" });
            Voyage voyage = (await admin.Voyages.CreateAsync(request).ConfigureAwait(false))!;
            Mission? planned = null;
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                planned = (await fx.Server.Database.Missions.EnumerateByVoyageAsync(voyage.Id).ConfigureAwait(false)).Single(m => m.EmployeeName == "Architect");
                return planned.Status == MissionStatusEnum.Review || MissionStateMachine.IsTerminal(planned.Status);
            }, 60000).ConfigureAwait(false);
            AssertEqual(MissionStatusEnum.Review, planned!.Status, planned.FailureReason + " " + String.Join("; ", _Behavior.Errors));
            planId = planned.Id;

            PlanFitReport waiting = (await admin.Envelopes.ReadFitAsync(planId).ConfigureAwait(false))!;
            AssertEqual(2, waiting.Slices.Count, waiting.Summary);
            AssertNull(waiting.Slices[0].Tier, "nothing is chosen yet");
            AssertEqual(0, (await fx.Server.Database.PlanSlices.EnumerateByPlanAsync(planId).ConfigureAwait(false)).Count, "reading stores nothing");
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "fit-stranger").ConfigureAwait(false);
            using ArmadaClient other = Client(fx, stranger);
            await ExpectAsync(404, () => other.Envelopes.ReadFitAsync(planId)).ConfigureAwait(false);
            PlanFitReport first = (await admin.Envelopes.SetSliceTargetAsync(planId, 1, new SliceTargetRequest { Tier = CaptainTierEnum.Economy, Reason = "small" }).ConfigureAwait(false))!;
            AssertEqual(CaptainTierEnum.Economy, first.Slices[0].Tier);
            AssertEqual(SliceChoiceSourceEnum.Person, first.Slices[0].ChosenBy);
            PlanFitReport chosen = (await socket.CommandAsync<PlanFitReport>("get_plan_fit", new ArmadaSocketCommand(planId)).ConfigureAwait(false))!;
            AssertEqual(CaptainTierEnum.Economy, chosen.Slices[0].Tier, "a later read shows the choice");
            AssertEqual(SliceChoiceSourceEnum.Person, chosen.Slices[0].ChosenBy);
            using HttpClient mcp = new HttpClient { BaseAddress = fx.McpClient.BaseAddress };
            mcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", fx.AdminToken);
            AssertContains(captain.Id, await CallAsync(mcp, "set_slice_target", new { planId, sliceNumber = 2, captainTarget = new { kind = "Captain", captainId = captain.Id } }).ConfigureAwait(false));
            AssertContains("\"fits\":true", (await CallAsync(mcp, "preview_fit", new { plan }).ConfigureAwait(false)).Replace(" ", "").ToLowerInvariant());
            AssertFalse(heard.Task.IsCompleted, "nothing is announced before the plan is dispatched");

            await admin.Missions.ApproveReviewAsync(planId, new MissionReviewApproveRequest { Comment = "go" }).ConfigureAwait(false);
            AssertTrue(await Task.WhenAny(heard.Task, Task.Delay(30000)).ConfigureAwait(false) == heard.Task, "a subscriber hears plan.fit");
            AssertContains("Dispatched", await heard.Task.ConfigureAwait(false));
            List<PlanSlice> slices = await fx.Server.Database.PlanSlices.EnumerateByPlanAsync(planId).ConfigureAwait(false);
            AssertEqual(2, slices.Count(s => s.MissionId != null), "each slice knows its mission");
            Mission one = (await fx.Server.Database.Missions.ReadAsync(slices[0].MissionId!).ConfigureAwait(false))!;
            AssertEqual(CaptainTierEnum.Economy, one.Tier, "the tier a person chose");
            AssertEqual(captain.Id, (await fx.Server.Database.Missions.ReadAsync(slices[1].MissionId!).ConfigureAwait(false))!.CaptainTarget?.CaptainId);
            AssertEqual(one.LineageId, slices[0].LineageId, "the slice is attributed to the lineage of its work");
            PlanSlice? launched = null;
            await LiveServerSetup.WaitUntilAsync(async () => (launched = await fx.Server.Database.PlanSlices.ReadByMissionAsync(one.Id).ConfigureAwait(false))?.RevisionId != null, 60000).ConfigureAwait(false);
            AssertNotNull(launched?.RevisionId, "and, once it runs, to the revision of the employee that builds it");
            // The mission's own row is written a moment after the slice's, with the intent to launch.
            string? revision = null;
            await LiveServerSetup.WaitUntilAsync(async () => (revision = (await fx.Server.Database.Missions.ReadAsync(one.Id).ConfigureAwait(false))!.RevisionId) != null, 60000).ConfigureAwait(false);
            AssertEqual(revision, launched!.RevisionId);
            AssertEqual(WorkTriggerKindEnum.Person, slices[0].TriggerKind);
        }

        private static ArchitectPlan Plan(int files)
        {
            ArchitectPlan plan = PlanFitHarness.PlanOf(files);
            plan.Missions[0].Employee = "Fit builder";
            return plan;
        }

        private static async Task<Employee> BuilderAsync(ArmadaClient client)
        {
            return (await client.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Fit builder", Duties = new List<DutyEnum> { DutyEnum.Build } }).ConfigureAwait(false))!;
        }

        private static string Compact(string text)
        {
            return text.Replace(" ", "").Replace("\\n", "").Replace("\\r", "");
        }

        private static async Task<string> CallAsync(HttpClient mcp, string tool, object arguments)
        {
            return (await McpTestCalls.CallToolAsync(mcp, tool, arguments).ConfigureAwait(false)).Replace("\\u0022", "\"").Replace("\\\"", "\"");
        }

        private static ArmadaClient Client(E2EServerFixture fx, E2ETenantUser user)
        {
            return new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = user.BearerToken });
        }

        private static async Task<ArmadaSocket> ConnectAsync(E2EServerFixture fx, string token)
        {
            ArmadaSocket socket = new ArmadaSocket(new ArmadaSocketOptions(fx.BaseUrl, () => token));
            TaskCompletionSource snapshot = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            socket.MessageReceived += (sender, message) => { if (message.Type == ArmadaEventTypes.StatusSnapshot) snapshot.TrySetResult(); };
            socket.Start();
            AssertTrue(await Task.WhenAny(snapshot.Task, Task.Delay(15000)).ConfigureAwait(false) == snapshot.Task, "the socket is connected and subscribed");
            return socket;
        }

        private static async Task ExpectAsync(int status, Func<Task> call)
        {
            try
            {
                await call().ConfigureAwait(false);
            }
            catch (ArmadaApiException ex)
            {
                AssertEqual(status, ex.StatusCode, ex.Method + " " + ex.Path + ": " + ex.Message);
                return;
            }

            throw new AssertionException("expected HTTP " + status);
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct => await body(await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false)).ConfigureAwait(false),
                tags: new List<string> { TestTags.EndToEnd, tag });
        }
    }
}
