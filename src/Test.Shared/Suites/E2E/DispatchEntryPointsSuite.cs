namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Routing;
    using Armada.Core.Services.Triggers;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A person asks for a container image at each place that starts work, chooses the DevOps Engineer or its duty there, and the
    /// DevOps Engineer gets the mission. No captain runs, so no image is built and nothing is pushed.
    /// </summary>
    public sealed class DispatchEntryPointsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.DispatchEntryPoints";
        private const string _Title = "Build the Docker image of the storefront";
        private const string _Brief = "Build the image storefront:test from docker/Dockerfile with the stand-in registry and report its digest.";
        private const int _TimeoutMs = 60000;

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "A Docker image build goes to the DevOps Engineer", new List<TestCaseDescriptor>
            {
                Case("rest", "A voyage over REST that names the duty", RestAsync),
                Case("mcp", "The dispatch tool with the employee's name", McpAsync),
                Case("chat", "The dispatch form of a conversation with the employee's id", ChatAsync),
                Case("trigger", "A signed webhook on a trigger that names the employee", TriggerAsync),
                Case("standing_order", "A wake of a Dispatch order that names the duty", OrderAsync),
                Case("fleet_action", "A run of a fleet action with the duty", FleetActionAsync),
                Case("mcp_standing_order", "The standing order tools name the worker, and a worker that cannot do it is refused", McpOrderAsync),
                Case("rest_refuses", "REST answers 400 to a worker that cannot do the work, on create and on update, and stores nothing", RestRefusesAsync)
            });
        }

        private static async Task RestAsync(World w)
        {
            HttpResponseMessage answer = await w.Person.PostAsync("/api/v1/voyages", JsonHelper.ToJsonContent(new
            {
                Title = "Images", VesselId = w.Vessel.Id, Missions = new[] { new { Title = _Title, Description = _Brief, Duty = "Operate" } }
            }));
            AssertTrue(answer.IsSuccessStatusCode, await answer.Content.ReadAsStringAsync());
            Voyage voyage = await JsonHelper.DeserializeAsync<Voyage>(answer);
            await w.ExpectDevOpsAsync(voyage.Id);
        }

        private static async Task McpAsync(World w)
        {
            using HttpClient mcp = new HttpClient { BaseAddress = w.Fx.McpClient.BaseAddress };
            mcp.DefaultRequestHeaders.Add("Authorization", "Bearer " + w.User.BearerToken);
            string answer = await McpTestCalls.CallToolAsync(mcp, "dispatch", new { title = "Images", vesselId = w.Vessel.Id, missions = new[] { new { title = _Title, description = _Brief, employee = BuiltInEmployeeNames.DevOpsEngineer } } });
            AssertContains(BuiltInEmployeeNames.DevOpsEngineer, answer);
            await w.ExpectDevOpsAsync(await w.StartedAsync());
        }

        private static async Task ChatAsync(World w)
        {
            Conversation thread = (await w.Client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "Images" }))!;
            // What the form sends (the dashboard's buildDispatchArguments).
            HttpResponseMessage answer = await w.Person.PostAsync("/api/v1/conversations/" + thread.Id + "/actions", JsonHelper.ToJsonContent(new
            {
                ToolName = "dispatch",
                Arguments = new { title = _Title, vesselId = w.Vessel.Id, missions = new[] { new { title = _Title, description = _Brief, employee = w.DevOps.Id } } }
            }));
            AssertTrue(answer.IsSuccessStatusCode, await answer.Content.ReadAsStringAsync());
            await w.ExpectDevOpsAsync(await w.StartedAsync());
        }

        private static async Task TriggerAsync(World w)
        {
            await w.GrantAsync();
            TriggerWriteResult created = (await w.Client.Triggers.CreateAsync(new TriggerWriteRequest
            {
                Name = _Title, Kind = TriggerKindEnum.Webhook, TargetKind = TriggerTargetKindEnum.Pipeline, Employee = w.Head.Id, VesselId = w.Vessel.Id,
                WorkEmployee = BuiltInEmployeeNames.DevOpsEngineer, WorkDuty = DutyEnum.Operate, AuthorityKinds = new List<AuthorityKindEnum> { AuthorityKindEnum.Dispatch, AuthorityKindEnum.ChoosePipeline }
            }))!;
            AssertEqual(w.DevOps.Id, created.Trigger.WorkEmployeeId);
            AssertEqual(w.Head.Id, created.Trigger.EmployeeId);
            string body = "{\"image\":\"storefront\"}";
            using HttpRequestMessage delivery = new HttpRequestMessage(HttpMethod.Post, created.Trigger.WebhookPath!) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
            delivery.Headers.Add(TriggerSignature.ArmadaHeader, TriggerSignature.SignArmada(created.SigningSecret!, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), Encoding.UTF8.GetBytes(body)));
            using HttpClient sender = new HttpClient { BaseAddress = new Uri(w.Fx.BaseUrl) };
            AssertEqual(202, (int)(await sender.SendAsync(delivery)).StatusCode);
            await w.ExpectDevOpsAsync(await w.StartedAsync(async () => String.Join("; ", (await w.Client.Triggers.EnumerateFiresAsync(created.Trigger.Id))!.Objects.Select(f => f.Result + " " + f.ResultMessage))));
        }

        private static async Task OrderAsync(World w)
        {
            await w.GrantAsync();
            StandingOrder order = (await w.Client.StandingOrders.CreateAsync(new StandingOrderRequest
            {
                EmployeeId = w.Head.Id, Title = _Title, Objective = _Brief, Action = StandingOrderActionEnum.Dispatch, VesselId = w.Vessel.Id, WorkDuty = DutyEnum.Operate
            }))!;
            AssertEqual(DutyEnum.Operate, order.Definition.WorkDuty);
            AssertEqual(w.Head.Id, order.EmployeeId);
            Wake wake = (await w.Client.StandingOrders.WakeAsync(order.Id))!;
            await w.ExpectDevOpsAsync(await w.StartedAsync(async () => (await w.Client.Wakes.GetAsync(wake.Id))?.Summary));
        }

        private static async Task FleetActionAsync(World w)
        {
            FleetAction action = (await w.Client.FleetActions.CreateAsync(new FleetActionUpsertRequest { Name = _Title, Kind = FleetActionKindEnum.Mission, PromptTemplate = _Brief, Duty = DutyEnum.Operate }))!;
            AssertEqual(DutyEnum.Operate, action.Duty);
            AssertNull(action.EmployeeId, "whoever holds the duty when it runs");
            HttpResponseMessage started = await w.Person.PostAsync("/api/v1/fleet-actions/" + action.Id + "/run", JsonHelper.ToJsonContent(new { vesselIds = new[] { w.Vessel.Id } }));
            AssertTrue(started.IsSuccessStatusCode, await started.Content.ReadAsStringAsync());
            await w.ExpectDevOpsAsync(await w.StartedAsync());
        }

        private static async Task McpOrderAsync(World w)
        {
            await w.GrantAsync();
            using HttpClient mcp = new HttpClient { BaseAddress = w.Fx.McpClient.BaseAddress };
            mcp.DefaultRequestHeaders.Add("Authorization", "Bearer " + w.User.BearerToken);
            string nobody = "nobody-" + Guid.NewGuid().ToString("N");
            string refused = await McpTestCalls.CallToolAsync(mcp, "create_standing_order", new { employeeId = w.Head.Id, title = _Title, objective = _Brief, action = "Dispatch", vesselId = w.Vessel.Id, workEmployee = nobody });
            AssertContains("Employee " + nobody + " was not found", refused);
            AssertFalse(refused.Contains(w.User.BearerToken, StringComparison.Ordinal), "the refusal repeats no credential");
            AssertEqual(0L, (await w.Client.StandingOrders.EnumerateAsync(new StandingOrderEnumerateRequest { EmployeeId = w.Head.Id }))!.TotalRecords, "a refused order is not stored");

            string made = await McpTestCalls.CallToolAsync(mcp, "create_standing_order", new { employeeId = w.Head.Id, title = _Title, objective = _Brief, action = "Dispatch", vesselId = w.Vessel.Id, workEmployee = BuiltInEmployeeNames.DevOpsEngineer, workDuty = "Operate" });
            StandingOrder order = (await w.Client.StandingOrders.EnumerateAsync(new StandingOrderEnumerateRequest { EmployeeId = w.Head.Id }))!.Objects.SingleOrDefault() ?? throw new AssertionException("no order: " + made);
            AssertEqual(w.DevOps.Id, order.Definition.WorkEmployeeId);
            AssertEqual(DutyEnum.Operate, order.Definition.WorkDuty);
            await McpTestCalls.CallToolAsync(mcp, "update_standing_order", new { standingOrderId = order.Id, title = "Images" });
            StandingOrderDefinition kept = (await w.Client.StandingOrders.GetAsync(order.Id))!.Order.Definition;
            AssertEqual("Images", kept.Title);
            AssertEqual(w.DevOps.Id, kept.WorkEmployeeId, "a change of something else keeps the worker");
            Wake wake = (await w.Client.StandingOrders.WakeAsync(order.Id))!;
            await w.ExpectDevOpsAsync(await w.StartedAsync(async () => (await w.Client.Wakes.GetAsync(wake.Id))?.Summary));
        }

        private static async Task RestRefusesAsync(World w)
        {
            string nobody = "nobody-" + Guid.NewGuid().ToString("N");
            string pipeline = w.Vessel.DefaultPipelineId!;
            object[] workers = new object[]
            {
                new { WorkEmployee = nobody },
                new { WorkEmployee = BuiltInEmployeeNames.DevOpsEngineer, WorkDuty = "Judge" },
                new { WorkDuty = "Operate", Pipeline = pipeline },
                new { WorkDuty = "Nonsense" },
                new { WorkDuty = "" }
            };
            object trigger = new { Name = _Title, Kind = "Webhook", TargetKind = "Pipeline", Employee = w.Head.Id, VesselId = w.Vessel.Id };
            object order = new { EmployeeId = w.Head.Id, Title = _Title, Objective = _Brief, Action = "Dispatch", VesselId = w.Vessel.Id };
            foreach (object worker in workers)
            {
                await RefusedAsync(w, HttpMethod.Post, "/api/v1/triggers", trigger, worker);
                await RefusedAsync(w, HttpMethod.Post, "/api/v1/standing-orders", order, worker);
            }

            AssertEqual(0L, (await w.Client.Triggers.ListAsync())!.TotalRecords, "no trigger was stored");
            AssertEqual(0L, (await w.Client.StandingOrders.EnumerateAsync(new StandingOrderEnumerateRequest { EmployeeId = w.Head.Id }))!.TotalRecords, "no order was stored");

            // The same request with a worker that can do it is accepted, so the refusals are about the worker.
            Trigger madeTrigger = (await JsonHelper.DeserializeAsync<TriggerWriteResult>(await SendAsync(w, HttpMethod.Post, "/api/v1/triggers", trigger, new { WorkDuty = "Operate" }))).Trigger;
            StandingOrder madeOrder = await JsonHelper.DeserializeAsync<StandingOrder>(await SendAsync(w, HttpMethod.Post, "/api/v1/standing-orders", order, new { WorkDuty = "Operate" }));
            foreach (object worker in workers)
            {
                await RefusedAsync(w, HttpMethod.Put, "/api/v1/triggers/" + madeTrigger.Id, new { }, worker);
                await RefusedAsync(w, HttpMethod.Put, "/api/v1/standing-orders/" + madeOrder.Id, new { }, worker);
            }

            AssertEqual(DutyEnum.Operate, (await w.Client.Triggers.ListAsync())!.Objects.Single().WorkDuty, "a refused change stores nothing");
            StandingOrderDefinition kept = (await w.Client.StandingOrders.GetAsync(madeOrder.Id))!.Order.Definition;
            AssertEqual(DutyEnum.Operate, kept.WorkDuty, "a refused change stores nothing");
            AssertNull(kept.Pipeline);
        }

        private static async Task RefusedAsync(World w, HttpMethod method, string path, object fields, object worker)
        {
            HttpResponseMessage answer = await SendAsync(w, method, path, fields, worker);
            string body = await answer.Content.ReadAsStringAsync();
            string because = method + " " + path + " " + JsonHelper.Serialize(worker) + ": " + body;
            AssertEqual(400, (int)answer.StatusCode, because);
            AssertFalse(body.Contains("whsec_", StringComparison.Ordinal), "a refusal shows no signing secret");
        }

        private static Task<HttpResponseMessage> SendAsync(World w, HttpMethod method, string path, object fields, object worker)
        {
            Dictionary<string, object?> body = new Dictionary<string, object?>();
            foreach (object part in new[] { fields, worker })
                foreach (System.Reflection.PropertyInfo property in part.GetType().GetProperties()) body[property.Name] = property.GetValue(part);
            return w.Person.SendAsync(new HttpRequestMessage(method, path) { Content = JsonHelper.ToJsonContent(body) });
        }

        private static TestCaseDescriptor Case(string id, string name, Func<World, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async (CancellationToken _) =>
            {
                using World world = await World.CreateAsync(await E2EServerFixture.AcquireAsync(new DispatchEntryPointsSuite()));
                await body(world);
            }, tags: new List<string> { TestTags.Positive, TestTags.EndToEnd });
        }

        // One tenant with its admin signed in, the built-in employees, a head that may dispatch, and a vessel with a reviewed default pipeline.
        private sealed class World : IDisposable
        {
            internal E2EServerFixture Fx { get; private set; } = null!;

            internal E2ETenantUser User { get; private set; } = null!;

            internal ArmadaClient Client { get; private set; } = null!;

            internal HttpClient Person { get; private set; } = null!;

            internal Vessel Vessel { get; private set; } = null!;

            internal Employee DevOps { get; private set; } = null!;

            internal Employee Head { get; private set; } = null!;

            private DatabaseDriver Db
            {
                get { return Fx.Server.Components.Database; }
            }

            internal static async Task<World> CreateAsync(E2EServerFixture fx)
            {
                World w = new World { Fx = fx, User = await E2ETenantUser.CreateAsync(fx.AuthClient, "entry") };
                string session = (await TestAdmin.SignInAsync(fx.Server, w.User.TenantId, w.User.UserId)).Session;
                w.Client = new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = session });
                w.Person = new HttpClient { BaseAddress = new Uri(fx.BaseUrl), Timeout = TimeSpan.FromSeconds(60) };
                w.Person.DefaultRequestHeaders.Add("Authorization", "Bearer " + session);
                string name = "storefront-" + Guid.NewGuid().ToString("N").Substring(0, 8);
                Pipeline pipeline = (await w.Client.Pipelines.CreateAsync(new Pipeline(name) { Stages = new List<PipelineStage> { new PipelineStage(1, BuiltInEmployeeNames.SoftwareEngineer) { Duty = DutyEnum.Build }, new PipelineStage(2, BuiltInEmployeeNames.CodeReviewer) { Duty = DutyEnum.Judge } } }))!;
                w.Vessel = (await w.Client.Vessels.CreateAsync(new Vessel(name, "https://example.invalid/" + name + ".git") { DefaultPipelineId = pipeline.Id }))!;
                w.DevOps = (await w.Db.Employees.ReadByNameAsync(w.User.TenantId, BuiltInEmployeeNames.DevOpsEngineer))!;
                w.Head = (await w.Client.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Head " + name }))!;
                return w;
            }

            // The head dispatches by itself; granting is tested elsewhere.
            internal async Task GrantAsync()
            {
                foreach (AuthorityKindEnum kind in new[] { AuthorityKindEnum.Dispatch, AuthorityKindEnum.ChoosePipeline })
                    await Db.AuthorityItems.CreateAsync(new AuthorityItem
                    {
                        TenantId = User.TenantId, EmployeeId = Head.Id, Kind = kind, GrantedByUserId = User.UserId,
                        Scopes = new List<AuthorityScope> { new AuthorityScope(kind == AuthorityKindEnum.Dispatch ? AuthorityScopeKindEnum.Vessel : AuthorityScopeKindEnum.Pipeline, AuthorityScope.Any) }
                    });
            }

            // The one voyage of the vessel, once it is there.
            internal async Task<string> StartedAsync(Func<Task<string?>>? why = null)
            {
                Mission? mission = null;
                await LiveServerSetup.WaitUntilAsync(async () =>
                {
                    mission = (await Db.Missions.EnumerateByVesselAsync(Vessel.Id)).FirstOrDefault();
                    return mission != null;
                }, _TimeoutMs);
                if (mission == null) throw new AssertionException("nothing was dispatched: " + (why == null ? "" : await why()));
                return mission.VoyageId!;
            }

            internal async Task ExpectDevOpsAsync(string voyageId)
            {
                Mission mission = (await Db.Missions.EnumerateByVoyageAsync(voyageId)).Single();
                AssertEqual(BuiltInEmployeeNames.DevOpsEngineer, mission.EmployeeName);
                AssertEqual(DevOps.Id, mission.EmployeeId);
                AssertEqual(DutyEnum.Operate, mission.Duty);
                AssertFalse((await Db.Events.EnumerateByMissionAsync(mission.Id)).Any(e => e.EventType == DispatchRouter.AdviceEvent), "the choice was right, so the routing check had nothing to say");
            }

            public void Dispose()
            {
                Client.Dispose();
                Person.Dispose();
            }
        }
    }
}
