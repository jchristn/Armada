namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Configuration;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The pipeline composer (AG-6.18, AG-6.24): objections beside the step while it is built, and the result in Dispatch.
    /// </summary>
    public sealed class TuiPipelineComposeSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.PipelineCompose";
        private const string Compose = "/api/v1/pipelines/compose";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "objection_then_dispatch", "An objection stands beside its step until it is fixed, and the pipeline then runs by its id", () =>
            {
                StubHttpHandler stub = Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/pipelines/compose", 80, 24);
                host.SettleRequests();
                AssertTrue(host.WaitForText("No steps yet."), "empty\n" + TuiUxCaptureSuite.Save(host, "compose-empty-80x24"));
                host.Press("u");
                AssertTrue(TuiPlanningFixtures.Toasted(host, "Add at least one step."), "said why not");
                Add(host, "Engineer", "compose-step-80x24");
                AssertTrue(host.WaitForText("1 thing to fix") || host.WaitForText("Nobody checks this work before it lands."), "objection\n" + host.Screen());
                TuiCase.Contains(TuiUxCaptureSuite.Save(host, "compose-objection-80x24"), "done by somebody else", "the whole objection is readable");
                host.Press("u");
                AssertEqual(0, stub.RequestsFor("POST", Compose).Count(r => r.QueryValue("preview") != "true"), "nothing stored while something is wrong");
                Add(host, "Senior Engineer", null);
                AssertTrue(host.WaitForText("Nothing speaks against this pipeline."), "valid\n" + TuiUxCaptureSuite.Save(host, "compose-valid-80x24"));
                PipelineComposeScreen screen = TuiEntityFixtures.Screen<PipelineComposeScreen>(host);
                host.Press("alt+up");
                AssertEqual("Senior Engineer", screen.Steps[0].EmployeeName, "moved up");
                host.Press("alt+down");
                host.SettleRequests();
                host.Press("u");
                AssertTrue(host.PumpUntil(() => host.Tui.Context.Router.Current?.Path.StartsWith("/dispatch", StringComparison.Ordinal) == true), "dispatch\n" + host.Screen());
                host.SettleRequests();
                DispatchScreen dispatch = TuiEntityFixtures.Screen<DispatchScreen>(host);
                AssertTrue(dispatch.Pipeline.Selected?.Label.Contains("The one you just put together", StringComparison.Ordinal) == true, "chosen: " + dispatch.Pipeline.Selected?.Label);
                AssertTrue(host.PumpUntil(() => dispatch.Vessel.Options.Any(o => o.Value == "vsl_1")), "vessels");
                dispatch.Vessel.SetValue("vsl_1");
                dispatch.Description.Text = "Export the invoices";
                dispatch.Dispatch();
                AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/voyages") == 1 || host.App.Modals.Top != null), "sent\n" + host.Screen());
                if (stub.CountFor("POST", "/api/v1/voyages") == 0) host.Press("enter");
                AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/voyages") == 1), "sent\n" + host.Screen());
                TuiCase.Contains(stub.Last("POST", "/api/v1/voyages").Body, "ppl_composed", "by its id");
            }));

            cases.Add(TuiCase.Sync(Suite, "suggested_then_saved", "A suggestion says how it did before, its steps start the pipeline, and a name keeps it", () =>
            {
                StubHttpHandler stub = Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/pipelines/compose", 80, 24);
                host.SettleRequests();
                host.Press("g");
                TuiOutsideFixtures.Form(host);
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("Describe the work first."), "asked\n" + host.Screen());
                host.Type("Export the invoices").Press("ctrl+s");
                AssertTrue(host.WaitForText("Similar work: 3 of 4 done"), "record\n" + host.Screen());
                TuiUxCaptureSuite.Save(host, "compose-suggest-80x24");
                host.Press("enter");
                AssertTrue(host.WaitForText("Nothing speaks against this pipeline."), "steps\n" + host.Screen());
                PipelineComposeScreen screen = TuiEntityFixtures.Screen<PipelineComposeScreen>(host);
                AssertEqual(2, screen.Steps.Count, "steps");
                AssertFalse(screen.Steps.Any(s => s.Id == "pps_old"), "the steps of the other pipeline keep their ids");
                host.Press("del");
                AssertEqual(1, screen.Steps.Count, "removed");
                AssertTrue(host.WaitForText("Nobody checks this work"), "checked again");
                Add(host, "Senior Engineer", null);
                AssertTrue(host.WaitForText("Nothing speaks against this pipeline."), "valid again");
                host.Press("k");
                FormModal form = TuiOutsideFixtures.Form(host);
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("Enter a name."), "name asked");
                TuiOutsideFixtures.Field<InputField>(form, "Name").Value = "Invoices";
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/pipelines") == 1), "saved");
                Pipeline sent = stub.LastBody<Pipeline>("POST", "/api/v1/pipelines");
                AssertEqual("Invoices", sent.Name, "name");
                AssertEqual("1,2", String.Join(",", sent.Stages.Select(s => s.Order)), "order");
            }));

            cases.Add(TuiCase.Sync(Suite, "german_80", "The composer in German at 80 columns", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(Server(), "/pipelines/compose", 80, 24);
                TuiPlanningFixtures.InGerman(host);
                host.SettleRequests();
                Add(host, "Engineer", "compose-step-de-80x24");
                host.SettleRequests();
                TuiCase.NotContains(TuiUxCaptureSuite.Save(host, "compose-de-80x24"), "Nobody checks", "translated");
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI pipeline composer", cases: cases);
        }

        private static StubHttpHandler Server()
        {
            StubHttpHandler stub = TuiPlanningFixtures.Server();
            stub.On("POST", Compose, body =>
            {
                PipelineComposeRequest request = ArmadaJson.Deserialize<PipelineComposeRequest>(body)!;
                PipelineComposition answer = new PipelineComposition { Valid = request.Stages.Count > 1 };
                if (!answer.Valid) answer.Findings.Add(new PipelineCompositionFinding { Rule = PipelineCompositionRuleEnum.NoVerifierBeforeLanding, StageOrder = 1, Message = "server words" });
                else answer.Pipeline = new Pipeline("Composed 1") { Id = "ppl_composed", Stages = request.Stages };
                return StubHttpHandler.Response(System.Net.HttpStatusCode.OK, ArmadaJson.Serialize(answer));
            });
            PipelineSuggestions suggestions = new PipelineSuggestions { Suggestions = new List<PipelineSuggestion> { new PipelineSuggestion { PipelineId = "ppl_old", PipelineName = "Reviewed", SimilarVoyages = 4, SimilarCompleted = 3 } } };
            stub.Json("POST", "/api/v1/pipelines/suggest", ArmadaJson.Serialize(suggestions));
            Pipeline old = new Pipeline("Reviewed") { Id = "ppl_old", Stages = new List<PipelineStage> { new PipelineStage(1, "Engineer") { Id = "pps_old" }, new PipelineStage(2, "Senior Engineer") } };
            stub.Json("GET", "/api/v1/pipelines/Reviewed", ArmadaJson.Serialize(old));
            stub.Json("GET", "/api/v1/pipelines/Invoices", ArmadaJson.Serialize(old));
            stub.Json("POST", "/api/v1/pipelines", ArmadaJson.Serialize(new Pipeline("Invoices")));
            stub.Page("/api/v1/vessels/enumerate", "[{\"Id\":\"vsl_1\",\"Name\":\"Billing\"}]");
            stub.Json("GET", "/api/v1/vessels", TuiEntityFixtures.Page("{\"Id\":\"vsl_1\",\"Name\":\"Billing\"}"));
            stub.Json("POST", "/api/v1/voyages", ArmadaJson.Serialize(new Voyage("Export") { Id = "vyg_1" }));
            return stub;
        }

        private static void Add(TuiTestHost host, string employee, string? capture)
        {
            host.Press("n");
            FormModal form = TuiOutsideFixtures.Form(host);
            SelectField<string> field = form.Form.Rows.Select(r => r.Field).OfType<SelectField<string>>().First();
            field.Choose(field.Options.First(o => o.Value == employee));
            host.Pump();
            if (capture != null) TuiUxCaptureSuite.Save(host, capture);
            host.Press("ctrl+s");
            host.SettleRequests();
        }
    }
}
