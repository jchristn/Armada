namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using System.Text.RegularExpressions;
    using Armada.Client;
    using Armada.Core;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Holds every surface to "Names on every surface" in AGENTS_PLAN.md (AG-1.35). Each iteration adds its rows here when
    /// its surface lands, and a name that has to change is changed in the plan first.
    /// </summary>
    public sealed class NameTableSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.NameTable";

        private static readonly List<NameTableRow> _Rows = new List<NameTableRow>
        {
            new NameTableRow("Employee")
            {
                Word = "employee",
                Routes = new List<string>
                {
                    "POST /api/v1/employees", "POST /api/v1/employees/enumerate", "GET /api/v1/employees/{id}", "GET /api/v1/employees/by-name/{name}",
                    "PUT /api/v1/employees/{id}", "DELETE /api/v1/employees/{id}", "GET /api/v1/employees/{id}/duties",
                    "POST /api/v1/captain-selection/employee-priorities/preview", "GET /api/v1/project-profiles/{id}/employee-preview/{employee}"
                },
                Tools = new List<string> { "create_employee", "get_employee", "update_employee", "retire_employee", "preview_employee_priorities" },
                SocketCommands = new List<string> { "get_employee_by_name", "get_employee_duties", "preview_employee_prompt" },
                EntityTypes = new List<string> { "employees" },
                Commands = new List<string> { "employee list", "employee show", "employee priorities", "employee ladder", "employee stage-time" },
                Client = "EmployeesClient",
                Events = new List<string> { "employee.changed" },
                IdPrefix = "emp_"
            },
            new NameTableRow("Revision")
            {
                Word = "employee",
                Routes = new List<string> { "POST /api/v1/employees/{id}/revisions/enumerate", "GET /api/v1/employees/{id}/revisions/{number}", "POST /api/v1/employees/{id}/revisions/{number}/rollback" },
                Tools = new List<string> { "rollback_employee" },
                SocketCommands = new List<string> { "get_employee_revision" },
                EntityTypes = new List<string> { "employee_revisions" },
                Commands = new List<string> { "employee revisions", "employee rollback" },
                Client = "EmployeesClient",
                Events = new List<string> { "employee.changed" },
                IdPrefix = "erv_"
            },
            new NameTableRow("Organization tree")
            {
                Word = "organization",
                Routes = new List<string> { "GET /api/v1/organization/tree", "GET /api/v1/organization/tree/{id}" },
                Tools = new List<string> { "get_organization_tree" },
                Commands = new List<string> { "org tree" },
                Client = "OrganizationClient"
            },
            new NameTableRow("Upgrade report") { IdPrefix = "upr_" }
        };

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("every_name_exists", "Each name of the table is on its surface", TestTags.Positive, EveryNameExists),
                Case("no_other_names", "A route, tool, command or event about a concept of the table is in the table", TestTags.Negative, NoOtherNames),
                Case("shapes", "Routes are kebab case, tools snake case, commands kebab case and events dotted lower case", TestTags.Positive, Shapes),
                Case("id_prefixes", "Each id prefix of the table is declared once", TestTags.Positive, live => IdPrefixes())
            };
            return new TestSuiteDescriptor(SuiteId, "Names on every surface", cases);
        }

        private static void EveryNameExists(ApiSurfaceDocument live)
        {
            List<string> missing = new List<string>();
            string entityTypes = live.Mcp.Single(t => t.Name == "enumerate").Description ?? String.Empty;
            foreach (NameTableRow row in _Rows)
            {
                missing.AddRange(row.Routes.Where(r => !live.Rest.Any(l => l.Method + " " + l.Route == r)).Select(r => row.Concept + ": route " + r));
                missing.AddRange(row.Tools.Where(t => !live.Mcp.Any(l => l.Name == t)).Select(t => row.Concept + ": tool " + t));
                missing.AddRange(row.Tools.Concat(row.SocketCommands).Where(t => !live.WebSocket.Commands.Contains(t)).Select(t => row.Concept + ": WebSocket command " + t));
                missing.AddRange(row.EntityTypes.Where(t => Regex.Matches(entityTypes, @"(?<![a-z_])" + t + @"(?![a-z_])").Count != 1).Select(t => row.Concept + ": enumerate names " + t + " exactly once"));
                missing.AddRange(row.Commands.Where(c => !live.Cli.Any(l => l.Command == c)).Select(c => row.Concept + ": command armada " + c));
                missing.AddRange(row.Events.Where(e => !live.WebSocket.Events.Any(l => l.Type == e)).Select(e => row.Concept + ": event " + e));
                if (row.Client.Length > 0 && !typeof(ArmadaClient).Assembly.GetExportedTypes().Any(t => t.Name == row.Client)) missing.Add(row.Concept + ": client " + row.Client);
            }

            AssertTrue(missing.Count == 0, "not on the surface:\n" + String.Join("\n", missing));
        }

        private static void NoOtherNames(ApiSurfaceDocument live)
        {
            List<string> extra = new List<string>();
            foreach (string word in _Rows.Select(r => r.Word).Where(w => w.Length > 0).Distinct())
            {
                List<NameTableRow> rows = _Rows.Where(r => r.Word == word).ToList();
                extra.AddRange(live.Rest.Select(r => r.Method + " " + r.Route).Where(r => r.Contains(word, StringComparison.Ordinal) && !rows.Any(x => x.Routes.Contains(r))));
                extra.AddRange(live.Mcp.Select(t => t.Name).Where(t => t.Contains(word, StringComparison.Ordinal) && !rows.Any(x => x.Tools.Contains(t))));
                extra.AddRange(live.WebSocket.Commands.Where(c => c.Contains(word, StringComparison.Ordinal) && !rows.Any(x => x.Tools.Contains(c) || x.SocketCommands.Contains(c))).Select(c => "WebSocket " + c));
                extra.AddRange(live.WebSocket.Events.Select(e => e.Type).Where(e => e.Contains(word, StringComparison.Ordinal) && !rows.Any(x => x.Events.Contains(e))));
            }

            foreach (string group in _Rows.SelectMany(r => r.Commands).Select(c => c.Split(' ')[0]).Distinct())
            {
                extra.AddRange(live.Cli.Select(c => c.Command).Where(c => c.StartsWith(group + " ", StringComparison.Ordinal) && !_Rows.Any(r => r.Commands.Contains(c))).Select(c => "armada " + c));
            }

            AssertTrue(extra.Count == 0, "not in the name table; add the name to AGENTS_PLAN.md first:\n" + String.Join("\n", extra));
        }

        private static void Shapes(ApiSurfaceDocument live)
        {
            List<string> wrong = new List<string>();
            foreach (NameTableRow row in _Rows)
            {
                wrong.AddRange(row.Routes.Where(r => !Regex.IsMatch(r, @"^[A-Z]+ /api/v1(/([a-z0-9]+(-[a-z0-9]+)*|\{[a-zA-Z]+\}))+$")));
                wrong.AddRange(row.Tools.Concat(row.SocketCommands).Concat(row.EntityTypes).Where(t => !Regex.IsMatch(t, "^[a-z0-9]+(_[a-z0-9]+)*$")));
                wrong.AddRange(row.Commands.Where(c => !Regex.IsMatch(c, "^[a-z0-9]+(-[a-z0-9]+)*( [a-z0-9]+(-[a-z0-9]+)*)*$")));
                wrong.AddRange(row.Events.Where(e => !Regex.IsMatch(e, @"^[a-z_]+(\.[a-z_]+)+$")));
            }

            AssertTrue(wrong.Count == 0, "wrong shape:\n" + String.Join("\n", wrong));
        }

        private static void IdPrefixes()
        {
            List<string> declared = typeof(Constants).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.FieldType == typeof(string) && f.Name.EndsWith("IdPrefix", StringComparison.Ordinal))
                .Select(f => (string)f.GetValue(null)!).ToList();
            foreach (NameTableRow row in _Rows.Where(r => r.IdPrefix.Length > 0))
            {
                AssertEqual(1, declared.Count(p => p == row.IdPrefix), row.Concept + " " + row.IdPrefix);
            }
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Action<ApiSurfaceDocument> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                body(ApiSurfaceBuilder.Build(fx.Server));
            }, tags: new List<string> { TestTags.EndToEnd, tag });
        }
    }
}
