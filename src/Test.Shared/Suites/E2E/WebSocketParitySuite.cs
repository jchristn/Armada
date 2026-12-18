namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.ApiSurface;
    using Armada.Core.Enums;
    using Armada.Server.WebSocket;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The WebSocket commands cover the REST API (docs/WEBSOCKET_API.md). Both directions are read from the surface file:
    /// every route has a command, an enumerate type or an exception with a reason, and every command calls a route that
    /// exists.
    /// </summary>
    public sealed class WebSocketParitySuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.WebSocketParity";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("every_route_has_a_command_or_a_reason", "Every REST route has a command, an enumerate type or an exception with a reason", () =>
            {
                HashSet<string> reached = ReachedRoutes();
                HashSet<string> excused = new HashSet<string>(WebSocketSurface.RouteExceptions.Select(e => e.Route), StringComparer.Ordinal);
                // A route on the removal list needs no command: it answers with its replacement when it leaves.
                HashSet<string> leaving = new HashSet<string>(RetiredSurface.Entries.Where(e => e.Kind == RetiredSurfaceKindEnum.Route).Select(e => e.Name), StringComparer.Ordinal);
                List<string> missing = new List<string>();
                foreach (ApiRestRoute route in ApiSurfaceFiles.LoadBaseline().Rest)
                {
                    string name = route.Method + " " + route.Route;
                    if (reached.Contains(name) || excused.Contains(name) || leaving.Contains(name)) continue;
                    // The GET form of a list route returns the same rows.
                    if (route.Method == "GET" && reached.Contains("POST " + route.Route + "/enumerate")) continue;
                    missing.Add(name);
                }

                AssertTrue(missing.Count == 0, "routes without a command; add one to WebSocketCommandCatalog: " + String.Join(", ", missing));
            }));

            cases.Add(Case("every_command_has_a_route", "Every command, enumerate type and exception names a route of the surface", () =>
            {
                ApiSurfaceDocument surface = ApiSurfaceFiles.LoadBaseline();
                HashSet<string> routes = new HashSet<string>(surface.Rest.Select(r => r.Method + " " + r.Route).Concat(surface.Protocol.Select(p => p.Method + " " + p.Route)), StringComparer.Ordinal);
                List<string> unknown = ReachedRoutes().Concat(WebSocketSurface.RouteExceptions.Select(e => e.Route)).Where(r => !routes.Contains(r)).ToList();
                AssertTrue(unknown.Count == 0, "not in the surface: " + String.Join(", ", unknown));

                HashSet<string> excused = new HashSet<string>(WebSocketSurface.RouteExceptions.Select(e => e.Route), StringComparer.Ordinal);
                List<string> both = ReachedRoutes().Where(r => excused.Contains(r)).ToList();
                AssertTrue(both.Count == 0, "have a command and an exception: " + String.Join(", ", both));

                List<string> routeless = WebSocketSurface.Commands.Where(c => c.Route == null).Select(c => c.Name).OrderBy(n => n, StringComparer.Ordinal).ToList();
                AssertEqual("backup,enumerate,restore", String.Join(",", routeless), "commands without a route of their own");
                AssertEqual(
                    String.Join(",", WebSocketSurface.CommandActions.OrderBy(c => c, StringComparer.Ordinal)),
                    String.Join(",", surface.WebSocket.Commands),
                    "the surface file lists the declared commands; regenerate it with scripts/common/generate-api-surface.sh");
            }));

            cases.Add(Case("names_are_kept_and_unique", "Every command of 1.8.0 keeps its name, names are unique, and a name shared with MCP is that tool's", () =>
            {
                ApiSurfaceDocument frozen = ApiSurfaceFiles.LoadFrozen();
                List<string> lost = frozen.WebSocket.Commands.Where(c => !WebSocketSurface.IsCommandAction(c) && RetiredSurface.Find(RetiredSurfaceKindEnum.WebSocketCommand, c) == null).ToList();
                AssertTrue(lost.Count == 0, "commands of 1.8.0 that are gone without a notice: " + String.Join(", ", lost));
                List<string> repeated = WebSocketSurface.Commands.GroupBy(c => c.Method + " " + c.Route).Where(g => g.Key != " " && g.Count() > 1).Select(g => g.Key).ToList();
                AssertTrue(repeated.Count == 0, "routes with two commands: " + String.Join(", ", repeated));
                List<string> malformed = WebSocketSurface.CommandActions.Where(a => !Regex.IsMatch(a, "^(blackbox\\.(get|brief|list)|[a-z0-9_]+)$")).ToList();
                AssertTrue(malformed.Count == 0, "names that are not verb_noun: " + String.Join(", ", malformed));
            }));

            cases.Add(Case("enumerate_types_match_mcp", "enumerate takes the entity types MCP's enumerate takes", () =>
            {
                string source = File.ReadAllText(Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "src", "Armada.Server", "Mcp", "Tools", "McpEnumerateTools.cs"));
                List<string> mcp = Regex.Matches(source, "case \"([a-z_-]+)\":").Select(m => m.Groups[1].Value).Distinct(StringComparer.Ordinal).ToList();
                AssertTrue(mcp.Count > 80, "the types were read from the tool: " + mcp.Count);
                // Employees become employees in 2.0.0, with a type of their own name.
                List<string> missing = mcp.Where(t => t != "employee" && t != "employees" && WebSocketSurface.FindEnumerateType(t) == null).ToList();
                AssertTrue(missing.Count == 0, "types MCP has and the socket lacks: " + String.Join(", ", missing));
                List<string> extra = WebSocketSurface.EnumerateTypes.Select(t => t.Name).Where(t => !mcp.Contains(t)).ToList();
                AssertTrue(extra.Count == 0, "types the socket has and MCP lacks: " + String.Join(", ", extra));
            }));

            cases.Add(Case("reference_is_current", "The command reference in docs/WEBSOCKET_API.md is generated from the declarations", () =>
            {
                string document = File.ReadAllText(Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "docs", WebSocketCommandMarkdown.FileName)).Replace("\r\n", "\n");
                AssertTrue(document == WebSocketCommandMarkdown.Apply(document, ApiSurfaceFiles.LoadBaseline().Rest), "run scripts/common/generate-api-surface.sh");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "WebSocket command parity", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static HashSet<string> ReachedRoutes()
        {
            HashSet<string> reached = new HashSet<string>(StringComparer.Ordinal);
            foreach (WebSocketCommandDescriptor command in WebSocketSurface.Commands)
            {
                if (command.Route != null) reached.Add(command.Method + " " + command.Route);
                foreach (WebSocketCommandRoute alternate in command.Alternates) reached.Add(command.Method + " " + alternate.Route);
            }

            foreach (WebSocketEnumerateType type in WebSocketSurface.EnumerateTypes) reached.Add("POST " + type.Route);
            return reached;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) =>
                {
                    body();
                    return Task.CompletedTask;
                },
                tags: new List<string> { TestTags.Positive });
        }

        #endregion
    }
}
