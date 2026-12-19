namespace Test.Shared.Suites.Docs
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Test.Shared.Infrastructure.Postman;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Every REST route is reachable the ways a program reaches Armada: a function in the TypeScript and the Python client, and a
    /// request in the Postman collection, or a listed reason. Client.RouteSurface checks the .NET client, E2E.WebSocketParity the
    /// WebSocket commands, and Docs.ApiReferences the entry in the REST reference.
    /// </summary>
    public sealed class RouteCoverageSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Docs.RouteCoverage";

        private static readonly Dictionary<string, string> _NotInTypeScript = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["POST /api/v1/account/elevate"] = "Sent by the client itself with what askPassword answers",
            ["POST /api/v1/triggers/{id}/webhook"] = "Called by outside systems with a signed body, not with a session",
            ["POST /api/v1/chat/connections/{id}/teams"] = "Called by Microsoft Teams with a token it signed, not with a session",
            ["GET /openapi.json"] = "A document for tools that read OpenAPI; callAdmiral would rename its fields",
            ["GET /swagger"] = "A web page"
        };

        private static readonly Dictionary<string, string> _NotInPython = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["GET /openapi.json"] = "The document the client is generated from",
            ["GET /swagger"] = "A web page"
        };

        private static readonly Dictionary<string, string> _NotInPostman = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["POST /api/v1/triggers/{id}/webhook"] = "Needs a signature over the body; docs/TRIGGERS.md shows how to send one",
            ["POST /api/v1/chat/connections/{id}/teams"] = "Needs a token that Microsoft signed"
        };

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Routes in the clients and samples", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "typescript", "Every route has a function in the TypeScript client or a listed reason", (CancellationToken ct) => TypeScript(), new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "python", "Every route has a module in the Python client or a listed reason", (CancellationToken ct) => Python(), new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "postman", "Every route has a Postman request or a listed reason, and every request is a route", (CancellationToken ct) => Postman(), new List<string> { TestTags.Positive })
            });
        }

        #endregion

        #region Private-Methods

        private static Task TypeScript()
        {
            string operators = Path.Combine(Path.GetDirectoryName(DashboardSource.ClientPath())!, "operator.ts");
            Check("the TypeScript client", DashboardSource.ApiCalls().Concat(DashboardSource.ApiCalls(operators)).Select(c => c.Method + " " + c.Path), _NotInTypeScript);
            return Task.CompletedTask;
        }

        private static Task Python()
        {
            string folder = Path.Combine(DashboardSource.RepoRoot(), "sdk", "python", "armada_client", "api");
            IEnumerable<string> requests = Directory.GetFiles(folder, "*.py", SearchOption.AllDirectories)
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), "\"method\": \"(\\w+)\",\\s*\"url\": \"([^\"]+)\""))
                .Select(m => m.Groups[1].Value.ToUpperInvariant() + " " + Regex.Replace(m.Groups[2].Value, "\\{\\w+\\}", "x"));
            Check("the Python client", requests, _NotInPython);
            return Task.CompletedTask;
        }

        private static Task Postman()
        {
            PostmanCollection collection = JsonSerializer.Deserialize<PostmanCollection>(File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), "Armada.postman_collection.json")))!;
            List<string> requests = collection.Items.SelectMany(Requests).Where(r => !Regex.IsMatch(r, @"^\w+ (/a2a/|/\.well-known/)")).ToList();
            List<string> routes = Routes();
            AssertEqual("", String.Join("\n", requests.Where(r => ClientRouteMap.Match(r, routes) == null).Distinct()), "Postman requests that are no route");
            Check("the Postman collection", requests, _NotInPostman);
            return Task.CompletedTask;
        }

        private static IEnumerable<string> Requests(PostmanItem item)
        {
            if (item.Items != null) return item.Items.SelectMany(Requests);
            PostmanRequest request = JsonSerializer.Deserialize<PostmanRequest>(JsonSerializer.Serialize(item.Request))!;
            string path = Regex.Replace(request.Url.Raw.Split('?')[0], @"^\{\{\w+\}\}", "");
            return new[] { request.Method + " " + String.Join("/", path.Split('/').Select(s => s.Contains("{{", StringComparison.Ordinal) ? "x" : s)) };
        }

        private static List<string> Routes()
        {
            return ApiSurfaceFiles.LoadBaseline().Rest.Select(r => r.Method + " " + r.Route).ToList();
        }

        private static void Check(string where, IEnumerable<string> requests, Dictionary<string, string> listed)
        {
            List<string> routes = Routes();
            HashSet<string> reached = requests.Select(r => ClientRouteMap.Match(r, routes)).Where(r => r != null).Select(r => r!).ToHashSet(StringComparer.Ordinal);
            List<string> problems = routes.Where(r => !reached.Contains(r) && !listed.ContainsKey(r) && !(Twin(r) is string twin && reached.Contains(twin)))
                .Select(r => "not in " + where + ": " + r).ToList();
            problems.AddRange(listed.Keys.Where(r => reached.Contains(r) || !routes.Contains(r)).Select(r => "listed without need: " + r));
            AssertEqual("", String.Join("\n", problems), "routes against " + where);
        }

        // GET of a collection and POST .../enumerate read the same list; a client offers one of them.
        private static string? Twin(string route)
        {
            if (route.StartsWith("GET ", StringComparison.Ordinal)) return "POST " + route.Substring(4) + "/enumerate";
            return route.StartsWith("POST ", StringComparison.Ordinal) && route.EndsWith("/enumerate", StringComparison.Ordinal) ? "GET " + route.Substring(5, route.Length - 5 - "/enumerate".Length) : null;
        }

        #endregion
    }
}
