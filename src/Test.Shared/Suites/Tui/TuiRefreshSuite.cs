namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using Armada.Tui.Screens.Configuration;
    using Armada.Tui.Screens.Delivery;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What a refresh or an act does to the screen when the person is typing, or when it fails: typed text stays, and a
    /// failure is said instead of shown as fresh or empty.
    /// </summary>
    public sealed class TuiRefreshSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Refresh";
        private const string Refused = "{\"Error\":\"Broken\",\"Message\":\"database is locked\"}";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                TuiCase.Sync(Suite, "typed_text_stays", "A refresh leaves typed text in a form alone, and discarding goes back to what the server sent", () =>
                {
                    TypedTextStays(TuiReleasesSuite.Server(), "/releases/rel_1", "Title", "edit", "/api/v1/releases/rel_1", screen => ((ReleaseScreen)screen).Editor!.Form.View);
                    TypedTextStays(TuiEnvironmentsSuite.Server(), "/environments/env_1", "Name", "edit", "/api/v1/environments/env_1", screen => ((EnvironmentScreen)screen).Editor!.View);
                    TypedTextStays(TuiProjectProfilesSuite.Server(), "/project-profiles/ppr_1", "Name", "profile", "/api/v1/project-profiles/ppr_1", screen => ((ProjectProfileScreen)screen).Editor.View);
                    TypedTextStays(TuiWorkflowProfilesSuite.Server(), "/workflow-profiles/wfp_1", "Name", "profile", "/api/v1/workflow-profiles/wfp_1", screen => ((WorkflowProfileScreen)screen).Editor.View);
                }),
                TuiCase.Sync(Suite, "inbox_failed_read", "Needs You says that it could not be read, not that you are caught up", () =>
                {
                    StubHttpHandler stub = TuiFixtures.SignedInServer();
                    stub.Json("POST", "/api/v1/inbox/enumerate", Refused, HttpStatusCode.InternalServerError);
                    using TuiTestHost host = TuiCase.SignedIn(80, 24, "/inbox", stub);
                    AssertTrue(host.WaitForText("! Failed to load: "), host.Screen());
Test.Shared.Suites.Tui.ActivitySystem.TuiScreenDump.Write("refresh_" + host.Tui.Shell.Screen!.GetType().Name, host.Screen());
                    TuiCase.NotContains(host.Screen(), "You are all caught up.", "a failed read is not an empty inbox");
                }),
                TuiCase.Sync(Suite, "failed_refresh_is_said", "A list and a record page keep their last data and say that the refresh failed", () =>
                {
                    StubHttpHandler stub = TuiEnvironmentsSuite.Server();
                    using (TuiTestHost host = TuiEntityFixtures.Open(stub, "/delivery?tab=environments", 80, 24))
                    {
                        AssertTrue(host.WaitForText("production"), host.Screen());
                        stub.Json("GET", "/api/v1/environments", Refused, HttpStatusCode.InternalServerError);
                        host.Press("f5");
                        AssertTrue(host.WaitForText("! Failed to load: "), host.Screen());
Test.Shared.Suites.Tui.ActivitySystem.TuiScreenDump.Write("refresh_" + host.Tui.Shell.Screen!.GetType().Name, host.Screen());
                        TuiCase.Contains(host.Screen(), "production", "the rows of the last good read");
                        host.SettleRequests();
                        TuiCase.Contains(host.Screen(), "Total Environments 2", "the figures of the last good read");
                    }

                    stub = TuiEnvironmentsSuite.Server();
                    using (TuiTestHost host = TuiEntityFixtures.Open(stub, "/environments/env_1", 80, 24))
                    {
                        AssertTrue(host.WaitForText("production"), host.Screen());
                        stub.Json("GET", "/api/v1/environments/env_1", Refused, HttpStatusCode.InternalServerError);
                        host.Press("f5");
                        AssertTrue(host.WaitForText("! Failed to load: "), host.Screen());
Test.Shared.Suites.Tui.ActivitySystem.TuiScreenDump.Write("refresh_" + host.Tui.Shell.Screen!.GetType().Name, host.Screen());
                        TuiCase.Contains(host.Screen(), "production", "the record of the last good read");
                    }
                }),
                TuiCase.Sync(Suite, "delete_goes_on", "Retrying a delete of several records goes on after the last one deleted", () =>
                {
                    StubHttpHandler stub = TuiEnvironmentsSuite.Server();
                    bool refuse = true;
                    stub.On("DELETE", "/api/v1/environments/env_1", _ => StubHttpHandler.Response(HttpStatusCode.NoContent, ""));
                    stub.On("DELETE", "/api/v1/environments/env_2", _ => refuse ? StubHttpHandler.Response(HttpStatusCode.InternalServerError, Refused) : StubHttpHandler.Response(HttpStatusCode.NoContent, ""));
                    using TuiTestHost host = TuiEntityFixtures.Open(stub, "/delivery?tab=environments");
                    EnvironmentsScreen screen = TuiEntityFixtures.Screen<EnvironmentsScreen>(host);
                    TuiEntityFixtures.WaitFor(host, () => screen.Grid.Rows.Count == 2, "rows");
                    foreach (string id in new[] { "env_1", "env_2" }) screen.Grid.Marked.Add(id);
                    screen.RequestDelete(screen.Grid.Rows.First(r => r.Id == "env_1"));
                    host.Press("y");
                    AssertTrue(host.WaitForText("database is locked"), host.Screen());
                    refuse = false;
                    host.Press("right");
                    host.Press("enter");
                    TuiEntityFixtures.WaitFor(host, () => stub.CountFor("DELETE", "/api/v1/environments/env_2") == 2 && !host.App.Modals.IsActive, "the rest deleted");
                    AssertEqual(1, stub.CountFor("DELETE", "/api/v1/environments/env_1"), "the first is not deleted again");
                })
            };
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI refresh and failures", cases: cases);
        }

        private static void TypedTextStays(StubHttpHandler stub, string route, string label, string panel, string path, Func<object, FormView> form)
        {
            using TuiTestHost host = TuiEntityFixtures.Open(stub, route + "?tab=" + panel);
            TuiEntityFixtures.WaitFor(host, () => stub.CountFor("GET", path) > 0 && Field(host, label, form)?.Value.Length > 0, route + " loaded");
            host.SettleRequests();
            string before = Field(host, label, form)!.Value;
            int reads = stub.CountFor("GET", path);
            Field(host, label, form)!.Value = "typed by a person";
            host.Press("f5");
            TuiEntityFixtures.WaitFor(host, () => stub.CountFor("GET", path) > reads, route + " read again");
            host.SettleRequests();
            AssertEqual("typed by a person", Field(host, label, form)!.Value, route + " keeps what was typed");
            form(host.Tui.Shell.Screen!).RequestDiscard();
            AssertEqual(before, Field(host, label, form)!.Value, route + " discards when asked");
        }

        private static InputField? Field(TuiTestHost host, string label, Func<object, FormView> form)
        {
            return form(host.Tui.Shell.Screen!).Rows.First(r => r.Label == label).Field as InputField;
        }
    }
}
