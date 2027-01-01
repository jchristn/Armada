namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Configuration;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Employees tab and employee detail (W6.4) against a stubbed server: open, filter, sort, page, row menu, create
    /// form validation and submit, built-in employees not retirable, and the backing prompt editor (save and reset).
    /// </summary>
    public sealed class TuiEmployeesSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Employees";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "list_opens", "Employees tab shows columns and rows sorted by name", () =>
            {
                StubHttpHandler stub = Server();
                using (TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=employees"))
                {
                    EmployeesScreen screen = TuiEntityFixtures.Screen<EmployeesScreen>(host);
                    TuiEntityFixtures.WaitFor(host, () => screen.Grid.Rows.Count == 2, "rows");
                    AssertEqual("Judge", screen.Grid.Rows[0].Name, "name ascending");
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "Prompt Template", "column");
                    TuiCase.Contains(frame, "employee.worker", "template");
                    TuiCase.Contains(frame, "Tenant-wide", "visibility");
                    TuiCase.Contains(frame, "Built-in", "built-in");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "filter", "The name filter narrows the list", () =>
            {
                StubHttpHandler stub = Server();
                using (TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=employees"))
                {
                    EmployeesScreen screen = TuiEntityFixtures.Screen<EmployeesScreen>(host);
                    TuiEntityFixtures.WaitFor(host, () => screen.Grid.Rows.Count == 2, "rows");
                    host.Press("/");
                    host.Type("wor");
                    TuiEntityFixtures.WaitFor(host, () => screen.Grid.Rows.Count == 1 && screen.Grid.Rows[0].Name == "Worker", "filtered");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "sort_and_page", "Sorting and paging over every employee", () =>
            {
                StubHttpHandler stub = TuiEntityFixtures.Server();
                string[] many = Enumerable.Range(1, 30).Select(i => Employee("emp_" + i.ToString("00"), "Employee " + i.ToString("00"), false)).ToArray();
                stub.Json("POST", "/api/v1/employees/enumerate", TuiEntityFixtures.Page(many));
                using (TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=employees"))
                {
                    EmployeesScreen screen = TuiEntityFixtures.Screen<EmployeesScreen>(host);
                    TuiEntityFixtures.WaitFor(host, () => screen.Grid.Rows.Count == 25, "first page");
                    host.Press(">");
                    TuiEntityFixtures.WaitFor(host, () => screen.Grid.PageNumber == 2 && screen.Grid.Rows.Count == 5, "second page");
                    TuiCase.Contains(host.Screen(), "Showing 26-30 of 30", "paging bar");
                    screen.Grid.SortBy("name", true);
                    TuiEntityFixtures.WaitFor(host, () => screen.Grid.Rows.Count > 0 && screen.Grid.Rows[0].Name == "Employee 30", "sorted descending");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "row_menu", "Row menu offers the dashboard actions; built-ins have no Retire", () =>
            {
                StubHttpHandler stub = Server();
                using (TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=employees"))
                {
                    EmployeesScreen screen = TuiEntityFixtures.Screen<EmployeesScreen>(host);
                    TuiEntityFixtures.WaitFor(host, () => screen.Grid.Rows.Count == 2, "rows");
                    host.Press(".");
                    string frame = host.Screen();
                    foreach (string item in new[] { "View Detail", "Edit", "Duplicate", "Edit Backing Prompt", "View JSON", "Retire" }) TuiCase.Contains(frame, item, "menu " + item);
                    host.Press("esc");
                    host.Press("down");
                    host.Press(".");
                    TuiCase.NotContains(host.Screen(), "Retire", "built-in has no retire");
                    host.Press("esc");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "create_validates_and_submits", "Create Employee requires a name and template, then posts", () =>
            {
                StubHttpHandler stub = Server();
                string? posted = null;
                stub.On("POST", "/api/v1/employees", body =>
                {
                    posted = body;
                    return StubHttpHandler.Response(HttpStatusCode.Created, Employee("emp_new", "Reviewer", false));
                });
                using (TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=employees"))
                {
                    EmployeesScreen screen = TuiEntityFixtures.Screen<EmployeesScreen>(host);
                    TuiEntityFixtures.WaitFor(host, () => screen.Grid.Rows.Count == 2, "rows");
                    host.Press("n");
                    TuiEntityFixtures.WaitFor(host, () => host.App.Modals.IsActive && host.Screen().Contains("Create Employee"), "form open");
                    host.Press("ctrl+s");
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "This field is required.", "name required");
                    TuiCase.Contains(frame, "A selection is required.", "template required");
                    AssertTrue(host.App.Modals.IsActive, "dialog stays open");
                    FormDialog dialog = (FormDialog)host.App.Modals.Top!;
                    ((InputField)dialog.Form.Rows.First(r => r.Label == "Name").Field!).Value = "Reviewer";
                    SelectField<string> template = (SelectField<string>)dialog.Form.Rows.First(r => r.Label == "Prompt Template Name").Field!;
                    template.Choose(template.Options.First(o => o.Value == "employee.worker"));
                    RecordListField<Armada.Core.Models.EmployeeCaptainPriority> priorities = (RecordListField<Armada.Core.Models.EmployeeCaptainPriority>)dialog.Form.Rows.First(r => r.Label == "Captain priorities").Field!;
                    priorities.SetItems(new[] { new Armada.Core.Models.EmployeeCaptainPriority { Runtime = Armada.Core.Enums.AgentRuntimeEnum.Mux, Endpoint = "local", Model = "gpt-oss:120b" } });
                    SelectField<string> availability = (SelectField<string>)dialog.Form.Rows.First(r => r.Label == "When a priority is unavailable").Field!;
                    availability.Choose(availability.Options.First(o => o.Value == "WaitForFirstPriority"));
                    host.Press("ctrl+s");
                    TuiEntityFixtures.WaitFor(host, () => posted != null && !host.App.Modals.IsActive, "posted");
                    Armada.Core.Models.Employee sent = JsonHelper.Deserialize<Armada.Core.Models.Employee>(posted!);
                    AssertEqual("Reviewer", sent.Name, "name: " + posted);
                    AssertEqual("employee.worker", sent.PromptTemplateName, "template: " + posted);
                    AssertEqual(1, sent.CaptainPriorities.Count);
                    AssertEqual("local", sent.CaptainPriorities[0].Endpoint);
                    AssertEqual(Armada.Core.Enums.EmployeePriorityAvailabilityEnum.WaitForFirstPriority, sent.PriorityAvailability);
                    AssertEqual("TenantWide", JsonShape.TopLevelProperty(posted!, "Scope")?.ScalarText, "scope sent explicitly (TenantWide is also the model default): " + posted);
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "specific_api_endpoint_picker", "Employee priority picker selects a specific API endpoint", () =>
            {
                StubHttpHandler stub = Server();
                stub.Page("/api/v1/model-endpoints/enumerate", "[{\"Id\":\"mep_one\",\"Name\":\"First API\",\"Kind\":\"Inference\",\"Provider\":\"XAI\"},{\"Id\":\"mep_embed\",\"Name\":\"Embedding only\",\"Kind\":\"Embedding\"}]");
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=employees");
                EmployeesScreen screen = TuiEntityFixtures.Screen<EmployeesScreen>(host);
                TuiEntityFixtures.WaitFor(host, () => screen.Grid.Rows.Count == 2, "rows");
                host.Press("n");
                FormDialog form = TuiConfigTestHelpers.Dialog(host, "Create Employee");
                RecordListField<Armada.Core.Models.EmployeeCaptainPriority> priorities = TuiConfigTestHelpers.Field<RecordListField<Armada.Core.Models.EmployeeCaptainPriority>>(form, "Captain priorities");
                priorities.AddNew();
                TuiEntityFixtures.WaitFor(host, () => host.App.Modals.Top is FormDialog top && top != form, "priority picker");
                FormDialog picker = (FormDialog)host.App.Modals.Top!;
                SelectField<string> runtime = TuiConfigTestHelpers.Field<SelectField<string>>(picker, "Runtime");
                AssertTrue(runtime.Options.Any(o => o.Value == "endpoint:mep_one"));
                AssertFalse(runtime.Options.Any(o => o.Value == "endpoint:mep_embed"));
                runtime.Choose(runtime.Options.First(o => o.Value == "endpoint:mep_one"));
                host.Press("ctrl+s");
                TuiEntityFixtures.WaitFor(host, () => priorities.Items.Count == 1, "priority added");
                AssertEqual(Armada.Core.Enums.AgentRuntimeEnum.ApiEndpoint, priorities.Items[0].Runtime);
                AssertEqual("mep_one", priorities.Items[0].Endpoint);
                host.Press("esc");
            }));

            cases.Add(TuiCase.Sync(Suite, "priorities_matches_now", "UX2: each captain priority row says what it matches now, from the employee priority preview of the unsaved list", () =>
            {
                StubHttpHandler stub = Server();
                stub.Page("/api/v1/model-endpoints/enumerate", "[]");
                string? previewed = null;
                stub.On("POST", "/api/v1/captain-selection/employee-priorities/preview", body =>
                {
                    previewed = body;
                    return StubHttpHandler.Response(HttpStatusCode.OK, "{\"Employee\":\"Reviewer\",\"Priorities\":[{\"Index\":0,\"Priority\":{\"Runtime\":\"ClaudeCode\"},\"Considered\":true,\"MatchCount\":3,\"EligibleCount\":2,\"FreeCount\":1}]}");
                });
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=employees");
                EmployeesScreen screen = TuiEntityFixtures.Screen<EmployeesScreen>(host);
                TuiEntityFixtures.WaitFor(host, () => screen.Grid.Rows.Count == 2, "rows");
                host.Press("n");
                FormDialog form = TuiConfigTestHelpers.Dialog(host, "Create Employee");
                RecordListField<Armada.Core.Models.EmployeeCaptainPriority> priorities = TuiConfigTestHelpers.Field<RecordListField<Armada.Core.Models.EmployeeCaptainPriority>>(form, "Captain priorities");
                priorities.SetItems(new[] { new Armada.Core.Models.EmployeeCaptainPriority { Runtime = Armada.Core.Enums.AgentRuntimeEnum.ClaudeCode }, new Armada.Core.Models.EmployeeCaptainPriority { Runtime = Armada.Core.Enums.AgentRuntimeEnum.ClaudeCode, Model = "opus" } });
                AssertTrue(priorities.MoveCurrent(true), "reorder raises Changed");
                TuiEntityFixtures.WaitFor(host, () => previewed != null && previewed.Contains("opus", StringComparison.Ordinal), "unsaved list previewed");
                TuiEntityFixtures.WaitFor(host, () => host.Screen().Contains("3 captain(s), 1 can run now", StringComparison.Ordinal), "matches now on the row\n" + host.Screen());
            }));

            cases.Add(TuiCase.Sync(Suite, "login_matcher_and_strategy", "A priority matches a captain and a login; the employee form sends the selection strategy (1.6.0)", () =>
            {
                StubHttpHandler stub = Server();
                stub.Page("/api/v1/model-endpoints/enumerate", "[]");
                stub.Json("GET", "/api/v1/captains", StubHttpHandler.PageJson("[{\"Id\":\"cpt_a\",\"Name\":\"claude-1\",\"Runtime\":\"ClaudeCode\"}]"));
                stub.Json("GET", "/api/v1/runtime-logins", StubHttpHandler.PageJson("[{\"Id\":\"rlg_w\",\"Name\":\"work\",\"Runtime\":\"ClaudeCode\",\"AccountEmail\":\"work@example.net\"}]"));
                string? posted = null;
                stub.On("POST", "/api/v1/employees", body =>
                {
                    posted = body;
                    return StubHttpHandler.Response(HttpStatusCode.Created, Employee("emp_new", "Reviewer", false));
                });
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=employees");
                EmployeesScreen screen = TuiEntityFixtures.Screen<EmployeesScreen>(host);
                TuiEntityFixtures.WaitFor(host, () => screen.Grid.Rows.Count == 2, "rows");
                host.Press("n");
                FormDialog form = TuiConfigTestHelpers.Dialog(host, "Create Employee");
                TuiConfigTestHelpers.Input(form, "Name").Value = "Reviewer";
                SelectField<string> template = TuiConfigTestHelpers.Field<SelectField<string>>(form, "Prompt Template Name");
                template.Choose(template.Options.First(o => o.Value == "employee.worker"));
                SelectField<string> strategy = TuiConfigTestHelpers.Field<SelectField<string>>(form, "Selection strategy");
                AssertEqual("", strategy.Value, "server setting by default");
                strategy.Choose(strategy.Options.First(o => o.Value == "MostRemainingAllowance"));
                RecordListField<Armada.Core.Models.EmployeeCaptainPriority> priorities = TuiConfigTestHelpers.Field<RecordListField<Armada.Core.Models.EmployeeCaptainPriority>>(form, "Captain priorities");
                priorities.AddNew();
                TuiEntityFixtures.WaitFor(host, () => host.App.Modals.Top is FormDialog top && top != form, "priority picker");
                FormDialog picker = (FormDialog)host.App.Modals.Top!;
                SelectField<string> captain = TuiConfigTestHelpers.Field<SelectField<string>>(picker, "Captain");
                SelectField<string> login = TuiConfigTestHelpers.Field<SelectField<string>>(picker, "Login");
                captain.Choose(captain.Options.First(o => o.Value == "cpt_a"));
                login.Choose(login.Options.First(o => o.Value == "rlg_w"));
                TuiCase.Contains(String.Join("|", login.Options.Select(o => o.Label)), "work - work@example.net", "login shows its account");
                host.Pump();
                TuiUxCaptureSuite.Save(host, "employee-priority-editor-" + host.Width + "x" + host.Height);
                host.Press("ctrl+s");
                TuiEntityFixtures.WaitFor(host, () => priorities.Items.Count == 1 && ReferenceEquals(host.App.Modals.Top, form), "priority added");
                TuiCase.Contains(host.Screen(), "captain claude-1 / login work", "priority row names the captain and login");
                host.Press("ctrl+s");
                TuiEntityFixtures.WaitFor(host, () => posted != null && !host.App.Modals.IsActive, "posted");
                Armada.Core.Models.Employee sent = JsonHelper.Deserialize<Armada.Core.Models.Employee>(posted!);
                AssertEqual("cpt_a", sent.CaptainPriorities[0].CaptainId, "captain matcher: " + posted);
                AssertEqual("rlg_w", sent.CaptainPriorities[0].LoginId, "login matcher: " + posted);
                AssertEqual(Armada.Core.Enums.CaptainSelectionStrategyEnum.MostRemainingAllowance, sent.SelectionStrategy, "strategy: " + posted);
            }));

            cases.Add(TuiCase.Sync(Suite, "tier_up_ladder_rung_added", "The employee form edits the tier-up ladder with the same rung picker, apart from the priorities (RS-5.6)", () =>
            {
                StubHttpHandler stub = Server();
                stub.Page("/api/v1/model-endpoints/enumerate", "[]");
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=employees");
                EmployeesScreen screen = TuiEntityFixtures.Screen<EmployeesScreen>(host);
                TuiEntityFixtures.WaitFor(host, () => screen.Grid.Rows.Count == 2, "rows");
                host.Press("n");
                FormDialog form = TuiConfigTestHelpers.Dialog(host, "Create Employee");
                RecordListField<Armada.Core.Models.EmployeeCaptainPriority> ladder = TuiConfigTestHelpers.Field<RecordListField<Armada.Core.Models.EmployeeCaptainPriority>>(form, "Tier-up ladder");
                RecordListField<Armada.Core.Models.EmployeeCaptainPriority> priorities = TuiConfigTestHelpers.Field<RecordListField<Armada.Core.Models.EmployeeCaptainPriority>>(form, "Captain priorities");
                ladder.AddNew();
                TuiEntityFixtures.WaitFor(host, () => host.App.Modals.Top is FormDialog top && top != form, "rung picker");
                FormDialog picker = (FormDialog)host.App.Modals.Top!;
                SelectField<string> runtime = TuiConfigTestHelpers.Field<SelectField<string>>(picker, "Runtime");
                runtime.Choose(runtime.Options.First(o => o.Value == "Codex"));
                host.Press("ctrl+s");
                TuiEntityFixtures.WaitFor(host, () => ladder.Items.Count == 1, "rung added");
                AssertEqual(Armada.Core.Enums.AgentRuntimeEnum.Codex, ladder.Items[0].Runtime);
                AssertEqual(0, priorities.Items.Count, "the priorities are a separate list");
                host.Press("esc");
            }));

            cases.Add(TuiCase.Sync(Suite, "detail_builtin_prompt_save_and_reset", "Built-in employee detail: no Retire; Save Prompt and Reset to Default with confirmation", () =>
            {
                StubHttpHandler stub = Server();
                string? saved = null;
                bool reset = false;
                stub.On("PUT", "/api/v1/prompt-templates/employee.worker", body =>
                {
                    saved = body;
                    return StubHttpHandler.Response(HttpStatusCode.OK, Template("employee.worker", "Edited content"));
                });
                stub.On("POST", "/api/v1/prompt-templates/employee.worker/reset", body =>
                {
                    reset = true;
                    return StubHttpHandler.Response(HttpStatusCode.OK, Template("employee.worker", "Default content"));
                });
                using (TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_1"))
                {
                    EmployeeScreen screen = TuiEntityFixtures.Screen<EmployeeScreen>(host);
                    TuiEntityFixtures.WaitFor(host, () => screen.Entity != null && screen.Template != null, "loaded");
                    AssertFalse(screen.VisibleActions().Contains("Retire"), "built-in not retirable");
                    AssertTrue(screen.VisibleActions().Contains("Open Backing Prompt"), "open prompt");
                    TuiCase.Contains(host.Screen(), "None (default routing)", "default captain");
                    host.Press("]");
                    AssertEqual("definition", screen.ActivePanel, "definition panel");
                    TuiCase.Contains(host.Screen(), "Original content", "content shown");
                    screen.PromptContent!.Value = "Edited content";
                    AssertTrue(screen.VisibleActions().Contains("Save Prompt"), "save offered when dirty");
                    screen.RunAction("save-prompt");
                    TuiEntityFixtures.WaitFor(host, () => saved != null, "saved");
                    AssertEqual("Edited content", JsonHelper.Deserialize<Armada.Client.Models.PromptTemplateUpdateRequest>(saved!).Content, "content: " + saved);
                    screen.RunAction("reset-prompt");
                    TuiCase.Contains(host.Screen(), "Your customizations will be lost.", "confirm");
                    host.Press("y");
                    TuiEntityFixtures.WaitFor(host, () => reset && screen.PromptContent.Value == "Default content", "reset");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "server_captains_note", "An employee that answers conversations and names no captain says that the server setting applies; one with a captain, or that only does missions, does not", () =>
            {
                const string note = "No captain is set here, so the server setting";
                string worker = Employee("emp_1", "Worker", true);
                foreach (string json in new[] { worker.Replace("[\"Build\"]", "[\"Manage\"]", StringComparison.Ordinal), worker, worker.Replace("[\"Build\"]", "[\"Manage\"],\"DefaultCaptainId\":\"cpt_1\"", StringComparison.Ordinal) })
                {
                    StubHttpHandler stub = Server();
                    stub.Json("GET", "/api/v1/employees/emp_1", json);
                    using TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_1");
                    EmployeeScreen screen = TuiEntityFixtures.Screen<EmployeeScreen>(host);
                    TuiEntityFixtures.WaitFor(host, () => screen.Entity != null && screen.Template != null, "loaded");
                    AssertEqual(json.Contains("Manage", StringComparison.Ordinal) && !json.Contains("DefaultCaptainId", StringComparison.Ordinal), host.Screen().Contains(note, StringComparison.Ordinal), json);
                }
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI employees", cases: cases);
        }

        internal static StubHttpHandler Server()
        {
            StubHttpHandler stub = TuiEntityFixtures.Server();
            stub.Json("POST", "/api/v1/employees/enumerate", TuiEntityFixtures.Page(Employee("emp_1", "Worker", true), Employee("emp_2", "Judge", false)));
            stub.Json("GET", "/api/v1/employees/emp_1", Employee("emp_1", "Worker", true));
            stub.Json("GET", "/api/v1/prompt-templates", TuiEntityFixtures.Page(Template("employee.worker", "Original content")));
            stub.Json("GET", "/api/v1/prompt-templates/employee.worker", Template("employee.worker", "Original content"));
            return stub;
        }

        private static string Employee(string id, string name, bool builtIn)
        {
            return "{\"Id\":\"" + id + "\",\"Name\":\"" + name + "\",\"Description\":\"" + name + " employee\",\"PromptTemplateName\":\"employee.worker\",\"IsBuiltIn\":" + (builtIn ? "true" : "false")
                + ",\"Status\":\"Active\",\"Duties\":[\"Build\"],\"Scope\":\"TenantWide\",\"TenantId\":\"ten_default\",\"CreatedUtc\":\"2026-10-01T00:00:00Z\",\"LastUpdateUtc\":\"2026-10-02T00:00:00Z\"}";
        }

        private static string Template(string name, string content)
        {
            return "{\"Id\":\"ptm_1\",\"Name\":\"" + name + "\",\"Category\":\"employee\",\"Content\":\"" + content + "\",\"Description\":\"Worker prompt\",\"IsBuiltIn\":true,\"Active\":true,\"Scope\":\"TenantWide\",\"TenantId\":\"ten_default\",\"CreatedUtc\":\"2026-10-01T00:00:00Z\",\"LastUpdateUtc\":\"2026-10-02T00:00:00Z\"}";
        }
    }
}
