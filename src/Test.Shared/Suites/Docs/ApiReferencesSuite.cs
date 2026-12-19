namespace Test.Shared.Suites.Docs
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The API references agree with the surface file, which E2E.ApiContract compares with the running code: each lists everything
    /// there is, and names nothing that is not there.
    /// </summary>
    public sealed class ApiReferencesSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Docs.ApiReferences";

        private static readonly string[] _References = { "REST_API.md", "MCP_API.md", "WEBSOCKET_API.md", "A2A_API.md" };

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "API references", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "lists_are_current", "The lists of every route, tool and event are what the surface file says", (CancellationToken ct) => Lists(), new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "routes_exist", "A method and an address named together in a reference are a route, unless the text says they were removed", (CancellationToken ct) => Routes(), new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "tools_exist", "A heading of the MCP reference that names a tool names one that exists", (CancellationToken ct) => Tools(), new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "a2a_addresses_exist", "Every A2A address of the protocol has its operation in the A2A reference", (CancellationToken ct) => Protocol(), new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "errors_are_current", "ERRORS.md is what the registry of codes says", (CancellationToken ct) => Page(ErrorCodeMarkdown.FileName, ErrorCodeMarkdown.Render()), new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "removed_is_current", "REMOVED_IN_2.0.md is what the removal list says", (CancellationToken ct) => Page(RemovedNamesMarkdown.FileName, RemovedNamesMarkdown.Render()), new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "cli_is_current", "CLI_REFERENCE.md is what the command tree says", (CancellationToken ct) => Page(CliReferenceMarkdown.FileName, CliReferenceMarkdown.Render(Armada.Helm.Program.DescribeCommandModelXml())), new List<string> { TestTags.Positive })
            });
        }

        #endregion

        #region Private-Methods

        private static string Read(string name)
        {
            return File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), "docs", name)).Replace("\r\n", "\n");
        }

        private static Task Lists()
        {
            ApiSurfaceDocument surface = ApiSurfaceFiles.LoadBaseline();
            foreach (string name in ReferenceIndexMarkdown.FileNames)
            {
                string document = Read(name);
                AssertTrue(document == ReferenceIndexMarkdown.Apply(name, document, surface), name + " is stale: run scripts/common/generate-api-surface.sh");
            }

            return Task.CompletedTask;
        }

        private static Task Page(string name, string expected)
        {
            AssertTrue(Read(name) == expected, name + " is stale: run scripts/common/generate-api-surface.sh");
            return Task.CompletedTask;
        }

        private static Task Routes()
        {
            List<KeyValuePair<string, Regex>> routes = ApiSurfaceFiles.LoadBaseline().Rest
                .Select(r => new KeyValuePair<string, Regex>(r.Method, new Regex("^" + String.Join("/", r.Route.Split('/').Select(s => s.StartsWith('{') ? "[^/]+" : "(?:" + Regex.Escape(s) + "|\\{\\w+\\})")) + "$"))).ToList();
            List<string> unknown = new List<string>();
            foreach (string name in _References)
            {
                string section = "";
                foreach (string line in Read(name).Split('\n'))
                {
                    if (line.StartsWith("#", StringComparison.Ordinal)) section = line;
                    if (Regex.IsMatch(section + " " + line, "removed|breaking changes", RegexOptions.IgnoreCase)) continue;
                    foreach (Match match in Regex.Matches(line, @"\b(GET|POST|PUT|DELETE|PATCH)[ `|]+(/api/v1/[A-Za-z0-9_{}/.-]*[A-Za-z0-9_}])"))
                        if (!routes.Any(r => r.Key == match.Groups[1].Value && r.Value.IsMatch(match.Groups[2].Value))) unknown.Add(name + ": " + match.Groups[1].Value + " " + match.Groups[2].Value);
                }
            }

            AssertEqual("", String.Join("\n", unknown.Distinct()), "routes that do not exist");
            return Task.CompletedTask;
        }

        private static Task Tools()
        {
            HashSet<string> tools = ApiSurfaceFiles.LoadBaseline().Mcp.Select(t => t.Name).ToHashSet(StringComparer.Ordinal);
            List<string> unknown = Regex.Matches(Read("MCP_API.md"), @"^#{3,5} ([a-z]+(?:_[a-z0-9]+)+(?:, [a-z]+(?:_[a-z0-9]+)+)*)$", RegexOptions.Multiline)
                .SelectMany(m => m.Groups[1].Value.Split(", ")).Where(t => !tools.Contains(t)).ToList();
            AssertEqual("", String.Join("\n", unknown), "headings that name no tool");
            return Task.CompletedTask;
        }

        private static Task Protocol()
        {
            string document = Read("A2A_API.md");
            List<string> missing = ApiSurfaceFiles.LoadBaseline().Protocol.Where(p => p.Route.Contains("/a2a/", StringComparison.Ordinal))
                .Select(p => p.Route.Split('/').Last(s => !s.StartsWith('{'))).Distinct().Where(s => !document.Contains(s, StringComparison.Ordinal)).ToList();
            AssertEqual("", String.Join("\n", missing), "parts of A2A addresses that the reference does not name");
            return Task.CompletedTask;
        }

        #endregion
    }
}
