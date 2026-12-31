namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Triggers;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Who does the work that a trigger, a standing order or a fleet action dispatches: an employee, a duty or a pipeline. The
    /// choice is checked when it is saved and again when it fires, records stored before the choice existed run as they did, and a
    /// duty on a fleet action keeps the review of the vessel's default pipeline.
    /// </summary>
    public sealed class DispatchWorkerSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.DispatchWorker";
        private const string _Image = "Build the Docker image of the API";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Who does dispatched work", new List<TestCaseDescriptor>
            {
                Case("trigger_fires_each_choice", "A trigger with an employee, a duty or a pipeline dispatches to it, also when only the pipeline is stored", TestTags.Positive, TriggerFiresAsync),
                Case("trigger_choice_replaces", "On a trigger a pipeline and a worker replace each other, both at once are refused, and a change of something else keeps the choice", TestTags.Positive, TriggerReplacesAsync),
                Case("trigger_refuses", "A trigger refuses a worker that does not exist, lacks the duty, takes no missions, is retired or is out of reach, and a duty nobody holds", TestTags.Negative, TriggerRefusesAsync),
                Case("trigger_checks_when_fired", "A trigger whose worker was retired, or lost the duty, since it was saved starts nothing and says why", TestTags.Negative, TriggerFiredLaterAsync),
                Case("order_dispatches_each_choice", "A standing order with an employee, a duty, a pipeline or none dispatches to it", TestTags.Positive, OrderDispatchesAsync),
                Case("order_choice_replaces", "On a standing order a pipeline and a worker replace each other, both at once are refused, and a revision keeps the choice", TestTags.Positive, OrderReplacesAsync),
                Case("order_refuses", "A standing order refuses the same workers when it is saved, and an order whose worker is gone is refused when it is due", TestTags.Negative, OrderRefusesAsync),
                Case("fleet_action_keeps_review", "A duty on a fleet action does the work and the default pipeline still reviews it; Build work runs the whole default pipeline", TestTags.Positive, FleetReviewAsync),
                Case("fleet_action_without_review", "A report, an employee, a duty that changes nothing and a default pipeline without a review add no stage", TestTags.Positive, FleetNoReviewAsync),
                Case("built_in_actions_dispatch", "Every built-in Mission action gives its work to the holder of its duty and keeps the review when it changes the repository", TestTags.Positive, BuiltInsAsync),
                Case("choice_from_json", "A field left out or null keeps the choice, an empty or blank one clears it, and a value replaces it, for REST, MCP and trigger tool arguments; a duty that does not exist is refused", TestTags.Negative, FromJsonAsync),
                Case("changed_duty_is_checked", "Changing only the duty checks it against the stored employee, a refused change stores nothing, and the person's own employee may be named", TestTags.Negative, ChangedDutyAsync)
            });
        }

        private static async Task TriggerFiresAsync(CancellationToken ct)
        {
            using TriggerTestKit kit = await TriggerTestKit.CreateAsync();
            DispatchRoutingSuite.World w = await DispatchRoutingSuite.World.CreateAsync(kit.Employees);
            await w.GrantAsync(kit.Executive);
            kit.Dispatcher.Admiral = w.Admiral;
            Pipeline pipeline = await w.PipelineAsync("Image work", DutyEnum.Build, DutyEnum.Judge);
            Employee devops = await EmployeeAsync(w, BuiltInEmployeeNames.DevOpsEngineer);

            TriggerWriteResult byName = await kit.CreateAsync(Request(w, "by name", r => r.WorkEmployee = devops.Name));
            AssertEqual(devops.Id, byName.Trigger.WorkEmployeeId, "named by name, stored by id");
            AssertEqual(kit.Executive.Id, byName.Trigger.EmployeeId, "the employee it acts as is separate");
            AssertNull(byName.Trigger.PipelineId);
            TriggerWriteResult byDuty = await kit.CreateAsync(Request(w, "by duty", r => r.WorkDuty = DutyEnum.Operate));
            AssertNull(byDuty.Trigger.WorkEmployeeId, "a duty pins nobody");
            TriggerWriteResult byBoth = await kit.CreateAsync(Request(w, "by both", r => { r.WorkEmployee = devops.Id; r.WorkDuty = DutyEnum.Operate; }));
            TriggerWriteResult byPipeline = await kit.CreateAsync(Request(w, "by pipeline", r => r.Pipeline = pipeline.Name));
            AssertNull(byPipeline.Trigger.WorkDuty, "as a trigger stored before the choice existed");

            foreach (TriggerWriteResult created in new[] { byName, byDuty, byBoth })
            {
                Mission mission = (await FireAsync(kit, created, ct)).Single();
                AssertEqual(devops.Name, mission.EmployeeName, created.Trigger.Name);
                AssertEqual(DutyEnum.Operate, mission.Duty, created.Trigger.Name);
            }

            AssertEqual("Build, Judge", Duties(await FireAsync(kit, byPipeline, ct)), "the pipeline as before");
            TriggerTestResult test = await kit.Triggers.TestAsync(kit.Employees.AdminA, byName.Trigger.Id, new TriggerTestRequest { Payload = "{}" }, ct);
            AssertEqual(devops.Name, test.WorkEmployeeName);
            AssertContains(devops.Name, test.Explanation);
        }

        private static async Task TriggerReplacesAsync(CancellationToken ct)
        {
            using TriggerTestKit kit = await TriggerTestKit.CreateAsync();
            DispatchRoutingSuite.World w = await DispatchRoutingSuite.World.CreateAsync(kit.Employees);
            Pipeline pipeline = await w.PipelineAsync("Image work", DutyEnum.Build);
            await ThrowsAsync<ArgumentException>(() => kit.CreateAsync(Request(w, "both", r => { r.Pipeline = pipeline.Id; r.WorkDuty = DutyEnum.Operate; })));
            await ThrowsAsync<ArgumentException>(() => kit.CreateAsync(Request(w, "neither", r => { })));
            string id = (await kit.CreateAsync(Request(w, "image", r => r.Pipeline = pipeline.Id))).Trigger.Id;

            async Task<Trigger> ChangeAsync(TriggerWriteRequest request) => (await kit.Triggers.UpdateAsync(kit.Employees.AdminA, id, request, ct)).Trigger;
            Trigger worked = await ChangeAsync(new TriggerWriteRequest { WorkEmployee = BuiltInEmployeeNames.DevOpsEngineer, WorkDuty = DutyEnum.Operate });
            AssertNull(worked.PipelineId, "the worker replaces the pipeline");
            Trigger renamed = await ChangeAsync(new TriggerWriteRequest { RatePerMinute = 5 });
            AssertEqual(worked.WorkEmployeeId, renamed.WorkEmployeeId, "kept");
            AssertEqual(DutyEnum.Operate, renamed.WorkDuty, "kept");
            // What a form sends: every field, the empty ones too.
            Trigger duty = await ChangeAsync(new TriggerWriteRequest { Pipeline = "", WorkEmployee = "", WorkDuty = DutyEnum.Test });
            AssertNull(duty.WorkEmployeeId);
            AssertEqual(DutyEnum.Test, duty.WorkDuty);
            Trigger back = await ChangeAsync(new TriggerWriteRequest { Pipeline = pipeline.Id, WorkEmployee = "" });
            AssertEqual(pipeline.Id, back.PipelineId);
            AssertNull(back.WorkDuty, "the pipeline replaces the worker");
            await ThrowsAsync<ArgumentException>(() => ChangeAsync(new TriggerWriteRequest { Pipeline = "" }));
            Trigger stored = (await kit.Db.Triggers.ReadByIdAsync(id, ct))!;
            AssertEqual(pipeline.Id, stored.PipelineId, "a refused change stores nothing");
        }

        private static async Task TriggerRefusesAsync(CancellationToken ct)
        {
            using TriggerTestKit kit = await TriggerTestKit.CreateAsync();
            DispatchRoutingSuite.World w = await DispatchRoutingSuite.World.CreateAsync(kit.Employees);
            await RefusalsAsync(w, (employee, duty) => kit.CreateAsync(Request(w, "refused " + Guid.NewGuid().ToString("N"), r => { r.WorkEmployee = employee; r.WorkDuty = duty; })));
            AssertEqual(0, (await kit.Db.Triggers.EnumerateEnabledAsync(TriggerKindEnum.Webhook, ct)).Count, "nothing was stored");
        }

        private static async Task TriggerFiredLaterAsync(CancellationToken ct)
        {
            using TriggerTestKit kit = await TriggerTestKit.CreateAsync();
            DispatchRoutingSuite.World w = await DispatchRoutingSuite.World.CreateAsync(kit.Employees);
            await w.GrantAsync(kit.Executive);
            kit.Dispatcher.Admiral = w.Admiral;
            Employee leaver = await w.EmployeeAsync("Image builder", DutyEnum.Operate);
            Employee changer = await w.EmployeeAsync("Image pusher", DutyEnum.Operate, DutyEnum.Build);
            TriggerWriteResult retired = await kit.CreateAsync(Request(w, "retired", r => r.WorkEmployee = leaver.Id));
            TriggerWriteResult changed = await kit.CreateAsync(Request(w, "changed", r => { r.WorkEmployee = changer.Id; r.WorkDuty = DutyEnum.Operate; }));
            await w.RetireAsync(leaver.Name);
            changer.Duties = new List<DutyEnum> { DutyEnum.Build };
            await EmployeeStore.UpdateAsync(kit.Db.Employees, changer, ct);
            foreach (TriggerWriteResult created in new[] { retired, changed })
            {
                TriggerFire fire = await FiredAsync(kit, created, ct);
                AssertEqual(TriggerFireResultEnum.Failed, fire.Result, created.Trigger.Name);
                AssertContains("The work was not dispatched", fire.ResultMessage ?? "");
            }

            AssertEqual(0, (await kit.Db.Voyages.EnumerateAsync(ct)).Count, "nothing started");
        }

        private static async Task OrderDispatchesAsync(CancellationToken ct)
        {
            using EmployeeFixture fx = await EmployeeFixture.CreateAsync();
            DispatchRoutingSuite.World w = await DispatchRoutingSuite.World.CreateAsync(fx);
            w.Settings.DispatchRouting = DispatchRoutingModeEnum.Off;
            Employee head = await w.GrantedAsync("Operations head");
            Employee devops = await EmployeeAsync(w, BuiltInEmployeeNames.DevOpsEngineer);
            Pipeline pipeline = await w.PipelineAsync("Image work", DutyEnum.Build, DutyEnum.Judge);
            w.Vessel.DefaultPipelineId = pipeline.Id;
            await fx.Db.Vessels.UpdateAsync(w.Vessel, ct);

            AssertEqual("Operate", Duties(await OrderAsync(w, head, d => d.WorkEmployeeId = devops.Id, ct)), "an employee");
            List<Mission> byDuty = await OrderAsync(w, head, d => d.WorkDuty = DutyEnum.Operate, ct);
            AssertEqual("Operate", Duties(byDuty), "a duty");
            AssertEqual(devops.Name, byDuty.Single().EmployeeName);
            AssertEqual("Build, Judge", Duties(await OrderAsync(w, head, d => d.Pipeline = pipeline.Name, ct)), "a pipeline");
            AssertEqual("Build, Judge", Duties(await OrderAsync(w, head, d => { }, ct)), "as stored before: the default pipeline of the vessel");
        }

        private static async Task OrderReplacesAsync(CancellationToken ct)
        {
            using AuthorityFixture fx = await AuthorityFixture.CreateAsync();
            WakeRig rig = new WakeRig(fx);
            DispatchRoutingSuite.World w = await DispatchRoutingSuite.World.CreateAsync(fx.Employees);
            Employee devops = await EmployeeAsync(w, BuiltInEmployeeNames.DevOpsEngineer);
            StandingOrder order = await rig.CreateAsync(fx.Vp, r => { r.Action = StandingOrderActionEnum.Dispatch; r.VesselId = w.Vessel.Id; r.Pipeline = "Reviewed"; });
            AssertEqual("Reviewed", order.Definition.Pipeline);
            AssertNull(order.Definition.WorkEmployeeId);

            await ThrowsAsync<ArgumentException>(() => rig.Orders.UpdateAsync(fx.Admin, order.Id, new StandingOrderRequest { Pipeline = "Reviewed", WorkEmployee = devops.Id }, ct));
            StandingOrder worked = await rig.Orders.UpdateAsync(fx.Admin, order.Id, new StandingOrderRequest { WorkEmployee = devops.Name, WorkDuty = DutyEnum.Operate }, ct);
            AssertEqual(devops.Id, worked.Definition.WorkEmployeeId);
            AssertNull(worked.Definition.Pipeline, "the worker replaces the pipeline");
            AssertEqual(fx.Vp.Id, worked.EmployeeId, "the employee that keeps the order is separate");
            StandingOrder kept = await rig.Orders.UpdateAsync(fx.Admin, order.Id, new StandingOrderRequest { Title = "Images" }, ct);
            AssertEqual(DutyEnum.Operate, kept.Definition.WorkDuty, "kept");
            StandingOrderRevision revision = (await rig.Db.StandingOrders.EnumerateRevisionsAsync(order.Id, new EnumerationQuery { MaxResults = 1 }, ct)).Objects.Single();
            AssertEqual(devops.Id, revision.Definition.WorkEmployeeId, "the revision says who does the work");
            StandingOrder none = await rig.Orders.UpdateAsync(fx.Admin, order.Id, new StandingOrderRequest { Pipeline = "", WorkEmployee = "" }, ct);
            AssertNull(none.Definition.WorkEmployeeId);
            AssertNull(none.Definition.WorkDuty);
            AssertNull(none.Definition.Pipeline, "the default pipeline of the vessel");
        }

        private static async Task OrderRefusesAsync(CancellationToken ct)
        {
            using AuthorityFixture fx = await AuthorityFixture.CreateAsync();
            WakeRig rig = new WakeRig(fx);
            DispatchRoutingSuite.World w = await DispatchRoutingSuite.World.CreateAsync(fx.Employees);
            await RefusalsAsync(w, (employee, duty) => rig.CreateAsync(fx.Vp, r => { r.Action = StandingOrderActionEnum.Dispatch; r.VesselId = w.Vessel.Id; r.WorkEmployee = employee; r.WorkDuty = duty; }));

            Employee head = await w.GrantedAsync("Operations head");
            Employee leaver = await w.EmployeeAsync("Image builder", DutyEnum.Operate);
            await w.RetireAsync(leaver.Name);
            StandingOrderDispatchResult result = await DispatchOrderAsync(w, head, d => d.WorkEmployeeId = leaver.Id, ct);
            AssertNull(result.VoyageId, "nothing started");
            AssertContains("could not be dispatched", result.Reason ?? "");
        }

        private static async Task FleetReviewAsync(CancellationToken ct)
        {
            using EmployeeFixture fx = await EmployeeFixture.CreateAsync();
            DispatchRoutingSuite.World w = await DispatchRoutingSuite.World.CreateAsync(fx);
            Pipeline pipeline = await w.PipelineAsync("Planned", DutyEnum.Plan, DutyEnum.Build, DutyEnum.Test, DutyEnum.Judge);
            pipeline.Stages.Single(s => s.Duty == DutyEnum.Build).RequiresReview = true;
            pipeline.JudgeStrength = JudgeStrengthPolicyEnum.ProceedAndFlag;
            await fx.Db.Pipelines.UpdateAsync(pipeline, ct);
            w.Vessel.DefaultPipelineId = pipeline.Id;
            await fx.Db.Vessels.UpdateAsync(w.Vessel, ct);

            foreach (DutyEnum duty in new[] { DutyEnum.Test, DutyEnum.Lint, DutyEnum.Document, DutyEnum.ReviewUsability })
            {
                List<Mission> stages = await FleetAsync(w, d => d.Duty = duty, ct);
                AssertEqual(duty + ", Judge", Duties(stages), "the review stays");
                AssertTrue(stages[0].RequiresReview, duty + ": the review by a person stays");
                AssertEqual(stages[0].Id, stages[1].DependsOnMissionId, "the review reads that work");
                AssertEqual(JudgeStrengthPolicyEnum.ProceedAndFlag, (await fx.Db.Voyages.ReadAsync(stages[0].VoyageId!, ct))!.JudgeStrength, "with the pipeline's rule for its judge");
            }

            AssertEqual("Plan, Build, Test, Judge", Duties(await FleetAsync(w, d => d.Duty = DutyEnum.Build, ct)), "Build runs the default pipeline");
            AssertEqual("Plan, Build, Test, Judge", Duties(await FleetAsync(w, d => { }, ct)), "as an action without a duty");

            // Everywhere else a named duty is one stage, as before.
            Voyage plain = await w.VoyageAsync(new MissionDescription("Raise the coverage", "Add tests") { Duty = DutyEnum.Test });
            AssertEqual("Test", Duties(await w.StagesAsync(plain)), "a dispatch that names a duty");
        }

        private static async Task FleetNoReviewAsync(CancellationToken ct)
        {
            using EmployeeFixture fx = await EmployeeFixture.CreateAsync();
            DispatchRoutingSuite.World w = await DispatchRoutingSuite.World.CreateAsync(fx);
            Pipeline reviewed = await w.PipelineAsync("Checked", DutyEnum.Build, DutyEnum.Judge);
            Pipeline bare = await w.PipelineAsync("Bare", DutyEnum.Build);
            w.Vessel.DefaultPipelineId = reviewed.Id;
            await fx.Db.Vessels.UpdateAsync(w.Vessel, ct);
            AssertEqual("SecurityReview", Duties(await FleetAsync(w, d => { d.Duty = DutyEnum.SecurityReview; d.MissionMode = MissionModeEnum.Audit; }, ct)), "a report");
            AssertEqual("Lint", Duties(await FleetAsync(w, d => { d.Duty = DutyEnum.Lint; d.MissionMode = MissionModeEnum.Audit; }, ct)), "a report of the Code Quality Engineer");
            AssertEqual("Operate", Duties(await FleetAsync(w, d => d.Duty = DutyEnum.Operate, ct)), "operations change nothing to review");
            Employee qa = await EmployeeAsync(w, BuiltInEmployeeNames.QaEngineer);
            AssertEqual("Test", Duties(await FleetAsync(w, d => { d.EmployeeId = qa.Id; d.EmployeeName = qa.Name; d.Duty = DutyEnum.Test; }, ct)), "a named employee works alone, as before");
            w.Vessel.DefaultPipelineId = bare.Id;
            await fx.Db.Vessels.UpdateAsync(w.Vessel, ct);
            AssertEqual("Test", Duties(await FleetAsync(w, d => d.Duty = DutyEnum.Test, ct)), "the default pipeline has no review to keep");
        }

        private static async Task BuiltInsAsync(CancellationToken ct)
        {
            using EmployeeFixture fx = await EmployeeFixture.CreateAsync();
            DispatchRoutingSuite.World w = await DispatchRoutingSuite.World.CreateAsync(fx);
            Pipeline pipeline = await w.PipelineAsync("Checked", DutyEnum.Build, DutyEnum.Judge);
            w.Vessel.DefaultPipelineId = pipeline.Id;
            await fx.Db.Vessels.UpdateAsync(w.Vessel, ct);
            int seen = 0;
            foreach (FleetAction action in FleetActionBuiltInCatalog.Build(false).Where(a => a.Kind == FleetActionKindEnum.Mission))
            {
                List<Mission> stages = await FleetAsync(w, d => { d.Title = "Fleet action: " + action.Name; d.Prompt = action.PromptTemplate!; d.Duty = action.Duty; d.MissionMode = action.MissionMode; }, ct);
                bool report = action.MissionMode != MissionModeEnum.Implementation;
                AssertEqual(action.Duty + (report ? "" : ", Judge"), Duties(stages), action.BuiltInKey);
                AssertEqual(DutyCatalog.BuiltInEmployeeName(action.Duty!.Value), stages[0].EmployeeName, action.BuiltInKey);
                List<ArmadaEvent> events = await fx.Db.Events.EnumerateByMissionAsync(stages[0].Id, 100, ct);
                AssertFalse(events.Any(e => e.EventType == Armada.Core.Services.Routing.DispatchRouter.AdviceEvent), action.BuiltInKey + " needs no routing advice");
                seen++;
            }

            AssertEqual(15, seen);
        }

        private static Task FromJsonAsync(CancellationToken ct)
        {
            // The stored choice, what a request says, and the choice after it: pipeline / employee / duty.
            (string Stored, string Json, string After)[] rows = new[]
            {
                ("ppl_a//", "{}", "ppl_a//"),
                ("ppl_a//", "{\"pipeline\":null,\"workEmployee\":null,\"workDuty\":null}", "ppl_a//"),
                ("ppl_a//", "{\"workEmployee\":\"\"}", "ppl_a//"),
                ("ppl_a//", "{\"pipeline\":\"  \"}", "//"),
                ("ppl_a//", "{\"workDuty\":\"Operate\"}", "//Operate"),
                ("ppl_a//", "{\"pipeline\":\" \",\"workEmployee\":\" emp_b \"}", "/emp_b/"),
                ("/emp_a/Operate", "{}", "/emp_a/Operate"),
                ("/emp_a/Operate", "{\"workEmployee\":null,\"workDuty\":null}", "/emp_a/Operate"),
                ("/emp_a/Operate", "{\"pipeline\":\"\"}", "/emp_a/Operate"),
                ("/emp_a/Operate", "{\"workEmployee\":\"\"}", "//"),
                ("/emp_a/Operate", "{\"workEmployee\":\" \\t\"}", "//"),
                ("/emp_a/Operate", "{\"workEmployee\":\"emp_b\"}", "/emp_b/"),
                ("/emp_a/Operate", "{\"workDuty\":\"Test\"}", "/emp_a/Test"),
                ("/emp_a/Operate", "{\"workEmployee\":\"\",\"workDuty\":\"Test\"}", "//Test"),
                ("/emp_a/Operate", "{\"pipeline\":\"ppl_b\"}", "ppl_b//")
            };
            foreach ((string stored, string json, string after) in rows)
            {
                string[] parts = stored.Split('/');
                TriggerWriteRequest trigger = JsonHelper.Deserialize<TriggerWriteRequest>(json);
                TriggerWriteRequest tool = JsonHelper.Deserialize<Armada.Server.Mcp.TriggerToolArgs>(json).ToWriteRequest();
                StandingOrderRequest order = JsonHelper.Deserialize<StandingOrderRequest>(json);
                foreach ((string who, string? pipeline, string? employee, DutyEnum? duty) in new[]
                {
                    ("trigger", trigger.Pipeline, trigger.WorkEmployee, trigger.WorkDuty),
                    ("trigger tool", tool.Pipeline, tool.WorkEmployee, tool.WorkDuty)
                })
                {
                    DispatchWorker work = new DispatchWorker(parts[0].Length == 0 ? null : parts[0], parts[1].Length == 0 ? null : parts[1], parts[2].Length == 0 ? null : Enum.Parse<DutyEnum>(parts[2]));
                    work.Apply(pipeline, employee, duty);
                    AssertEqual(after, work.Pipeline + "/" + work.Employee + "/" + work.Duty, who + ": " + stored + " with " + json);
                }

                StandingOrderDefinition definition = StandingOrderService.Apply(new StandingOrderDefinition
                {
                    Pipeline = parts[0].Length == 0 ? null : parts[0], WorkEmployeeId = parts[1].Length == 0 ? null : parts[1], WorkDuty = parts[2].Length == 0 ? null : Enum.Parse<DutyEnum>(parts[2])
                }, order);
                AssertEqual(after, definition.Pipeline + "/" + definition.WorkEmployeeId + "/" + definition.WorkDuty, "standing order: " + stored + " with " + json);
            }

            AssertThrows<ArgumentException>(() => new DispatchWorker(null, null, null).Apply("ppl_a", null, DutyEnum.Operate));
            AssertThrows<ArgumentException>(() => new DispatchWorker(null, null, null).Apply("ppl_a", "emp_a", null));
            foreach (string wrong in new[] { "\"\"", "\" \"", "\"Nonsense\"" })
            {
                AssertThrows<System.Text.Json.JsonException>(() => JsonHelper.Deserialize<TriggerWriteRequest>("{\"workDuty\":" + wrong + "}"));
                AssertThrows<System.Text.Json.JsonException>(() => JsonHelper.Deserialize<StandingOrderRequest>("{\"workDuty\":" + wrong + "}"));
            }

            return Task.CompletedTask;
        }

        private static async Task ChangedDutyAsync(CancellationToken ct)
        {
            using TriggerTestKit kit = await TriggerTestKit.CreateAsync();
            DispatchRoutingSuite.World w = await DispatchRoutingSuite.World.CreateAsync(kit.Employees);
            Employee devops = await EmployeeAsync(w, BuiltInEmployeeNames.DevOpsEngineer);
            string id = (await kit.CreateAsync(Request(w, "image", r => { r.WorkEmployee = devops.Id; r.WorkDuty = DutyEnum.Operate; }))).Trigger.Id;
            foreach (DutyEnum duty in new[] { DutyEnum.Judge, (DutyEnum)9999 })
                await ThrowsAsync<ArgumentException>(() => kit.Triggers.UpdateAsync(kit.Employees.AdminA, id, new TriggerWriteRequest { WorkDuty = duty }, ct));
            Trigger stored = (await kit.Db.Triggers.ReadByIdAsync(id, ct))!;
            AssertEqual(devops.Id, stored.WorkEmployeeId, "a refused change stores nothing");
            AssertEqual(DutyEnum.Operate, stored.WorkDuty, "a refused change stores nothing");

            Employee mine = new Employee("Mine", "employee.worker") { TenantId = EmployeeFixture.TenantA, UserId = w.Fx.AdminA.UserId, Scope = ScopeEnum.UserSpecific, Duties = new List<DutyEnum> { DutyEnum.Operate } };
            await w.Fx.Db.Employees.CreateAsync(mine);
            AssertEqual(mine.Id, (await kit.Triggers.UpdateAsync(kit.Employees.AdminA, id, new TriggerWriteRequest { WorkEmployee = mine.Id }, ct)).Trigger.WorkEmployeeId, "the refusals are about reach, not about personal employees");
        }

        // The workers a trigger and a standing order both refuse.
        private static async Task RefusalsAsync(DispatchRoutingSuite.World w, Func<string?, DutyEnum?, Task> save)
        {
            await ThrowsAsync<ArgumentException>(() => save("nobody-" + Guid.NewGuid().ToString("N"), null));
            await ThrowsAsync<ArgumentException>(() => save(BuiltInEmployeeNames.DevOpsEngineer, DutyEnum.Judge));
            Employee manager = await w.EmployeeAsync("Only manages", DutyEnum.Manage);
            await ThrowsAsync<ArgumentException>(() => save(manager.Id, null));
            Employee retired = await w.EmployeeAsync("Left", DutyEnum.Operate);
            await w.RetireAsync(retired.Name);
            await ThrowsAsync<ArgumentException>(() => save(retired.Id, null));
            EmployeeWriteResult elsewhere = await w.Fx.Employees.CreateAsync(w.Fx.AdminB, new Employee("Elsewhere", "employee.worker") { Duties = new List<DutyEnum> { DutyEnum.Operate } });
            AssertEqual(EmployeeWriteStatusEnum.Ok, elsewhere.Status, elsewhere.Message);
            await ThrowsAsync<ArgumentException>(() => save(elsewhere.Employee!.Id, null));
            Employee personal = new Employee("Personal", "employee.worker") { TenantId = EmployeeFixture.TenantA, UserId = w.Fx.UserA.UserId, Scope = ScopeEnum.UserSpecific, Duties = new List<DutyEnum> { DutyEnum.Operate } };
            await w.Fx.Db.Employees.CreateAsync(personal);
            await ThrowsAsync<ArgumentException>(() => save(personal.Id, null));
            await w.RetireAsync(BuiltInEmployeeNames.ReleaseEngineer);
            await ThrowsAsync<ArgumentException>(() => save(null, DutyEnum.Release));
        }

        private static TriggerWriteRequest Request(DispatchRoutingSuite.World w, string name, Action<TriggerWriteRequest> change)
        {
            TriggerWriteRequest request = new TriggerWriteRequest
            {
                Name = name, Kind = TriggerKindEnum.Webhook, TargetKind = TriggerTargetKindEnum.Pipeline, VesselId = w.Vessel.Id
            };
            change(request);
            return request;
        }

        private static async Task<TriggerFire> FiredAsync(TriggerTestKit kit, TriggerWriteResult created, CancellationToken ct)
        {
            // The authority is stored directly, so that saving needs no grant.
            Trigger stored = (await kit.Db.Triggers.ReadByIdAsync(created.Trigger.Id, ct))!;
            stored.AuthorityKinds = new List<AuthorityKindEnum> { AuthorityKindEnum.Dispatch, AuthorityKindEnum.ChoosePipeline };
            await kit.Db.Triggers.UpdateAsync(stored, ct);
            await kit.Receiver.ReceiveAsync(stored.Id, kit.Signed(created.SigningSecret!, "{\"image\":\"api\"}"), ct);
            kit.Clock.Advance(TriggerDispatcher.QuietPeriod);
            await kit.Dispatcher.FlushDueAsync(ct);
            return (await kit.Db.TriggerFires.EnumerateRecentAsync(stored.Id, 1, ct)).Single();
        }

        private static async Task<List<Mission>> FireAsync(TriggerTestKit kit, TriggerWriteResult created, CancellationToken ct)
        {
            TriggerFire fire = await FiredAsync(kit, created, ct);
            AssertEqual(TriggerFireResultEnum.Started, fire.Result, created.Trigger.Name + ": " + fire.ResultMessage);
            return await StagesAsync(kit.Db, fire.StartedId!);
        }

        private static Task<StandingOrderDispatchResult> DispatchOrderAsync(DispatchRoutingSuite.World w, Employee head, Action<StandingOrderDefinition> change, CancellationToken ct)
        {
            StandingOrder order = new StandingOrder
            {
                TenantId = EmployeeFixture.TenantA, EmployeeId = head.Id, RequestedByUserId = w.Fx.AdminA.UserId!,
                Definition = new StandingOrderDefinition { Title = _Image, Objective = "Build it with a stand-in and report the digest.", VesselId = w.Vessel.Id, Action = StandingOrderActionEnum.Dispatch }
            };
            change(order.Definition);
            return new StandingOrderDispatcher(w.Fx.Db, new AuthorityService(w.Fx.Db), w.Admiral).DispatchAsync(order, new Wake { TenantId = EmployeeFixture.TenantA, EmployeeId = head.Id }, ct);
        }

        private static async Task<List<Mission>> OrderAsync(DispatchRoutingSuite.World w, Employee head, Action<StandingOrderDefinition> change, CancellationToken ct)
        {
            StandingOrderDispatchResult result = await DispatchOrderAsync(w, head, change, ct);
            AssertNotNull(result.VoyageId, result.Reason);
            return await StagesAsync(w.Fx.Db, result.VoyageId!);
        }

        // What the runner sends for an action without a pipeline.
        private static async Task<List<Mission>> FleetAsync(DispatchRoutingSuite.World w, Action<FleetActionMissionDispatch> change, CancellationToken ct)
        {
            FleetActionMissionDispatch dispatch = new FleetActionMissionDispatch(w.Vessel) { Title = "Fleet action: Tidy", Prompt = "Do what the action says.", PipelineIsDefault = true };
            change(dispatch);
            if (MissionModeContract.IsReadOnly(dispatch.MissionMode))
            {
                Pipeline alone = await w.Fx.Db.Pipelines.ReadByNameAsync(EmployeeFixture.TenantA, "WorkerOnly", ct) ?? await w.PipelineAsync("WorkerOnly", DutyEnum.Build);
                dispatch.PipelineId = alone.Id;
                dispatch.LandingMode = LandingModeEnum.None;
            }

            return await StagesAsync(w.Fx.Db, await new AdmiralFleetActionMissionDispatcher(w.Fx.Db, w.Admiral).DispatchAsync(dispatch, ct));
        }

        private static async Task<List<Mission>> StagesAsync(Armada.Core.Database.DatabaseDriver db, string voyageId)
        {
            List<Mission> stages = await db.Missions.EnumerateByVoyageAsync(voyageId);
            List<Mission> ordered = new List<Mission>();
            Mission? next = stages.Single(m => m.DependsOnMissionId == null);
            while (next != null)
            {
                ordered.Add(next);
                next = stages.SingleOrDefault(m => m.DependsOnMissionId == ordered[ordered.Count - 1].Id);
            }

            AssertEqual(stages.Count, ordered.Count, "one chain of stages");
            return ordered;
        }

        private static string Duties(List<Mission> stages)
        {
            return String.Join(", ", stages.Select(s => s.Duty));
        }

        private static async Task<Employee> EmployeeAsync(DispatchRoutingSuite.World w, string name)
        {
            return (await w.Fx.Db.Employees.ReadByNameAsync(EmployeeFixture.TenantA, name))!;
        }

        private static async Task ThrowsAsync<T>(Func<Task> act) where T : Exception
        {
            try { await act(); }
            catch (T) { return; }
            throw new AssertionException("expected " + typeof(T).Name);
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, body, tags: new List<string> { tag, TestTags.Database });
        }
    }
}
