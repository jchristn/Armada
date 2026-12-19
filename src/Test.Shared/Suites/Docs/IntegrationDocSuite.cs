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
    /// What an integrating developer follows: the documents about agents and secrets name routes that exist, and the Postman
    /// folders for them run top to bottom, each request with what the ones before it found.
    /// </summary>
    public sealed class IntegrationDocSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Docs.Integration";

        private static readonly string[] _Documents = { "A2A_API.md", "AGENT_TASKS.md", "AGENT_CARDS.md", "PEERS.md", "REMOTE_EMPLOYEES.md", "VAULT.md" };

        private static readonly string[] _Folders = { "Vault", "Agent Tasks", "A2A", "Peers and remote employees" };

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Documents and samples for integrating developers", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "documents_name_real_routes", "Every /api/v1 address in the documents about agents and secrets is a route", (CancellationToken ct) => Routes(), new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "postman_folders_run_in_order", "In the Postman folders for secrets and agents, each variable is set before a request uses it", (CancellationToken ct) => Postman(), new List<string> { TestTags.Positive })
            });
        }

        #endregion

        #region Private-Methods

        private static Task Routes()
        {
            string root = DashboardSource.RepoRoot();
            List<Regex> routes = ApiSurfaceFiles.LoadBaseline().Rest
                .Select(r => new Regex("^" + String.Join("/", r.Route.Split('/').Select(s => s.StartsWith('{') ? "[^/]+" : Regex.Escape(s))) + "$")).ToList();
            List<string> unknown = new List<string>();
            foreach (string name in _Documents)
            {
                foreach (Match match in Regex.Matches(File.ReadAllText(Path.Combine(root, "docs", name)), @"/api/v1/[A-Za-z0-9_{}/.-]+"))
                {
                    string address = match.Value.TrimEnd('/', '.');
                    if (!routes.Any(r => r.IsMatch(address))) unknown.Add(name + ": " + address);
                }
            }

            AssertEqual("", String.Join("\n", unknown.Distinct()), "addresses that are no route");
            return Task.CompletedTask;
        }

        private static Task Postman()
        {
            PostmanCollection collection = JsonSerializer.Deserialize<PostmanCollection>(File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), "Armada.postman_collection.json")))!;
            foreach (string name in _Folders)
            {
                // What a person fills in: the address, and one way to sign in.
                HashSet<string> known = collection.Variables.Where(v => !String.IsNullOrEmpty(v.Value)).Select(v => v.Key).ToHashSet(StringComparer.Ordinal);
                known.UnionWith(new[] { "bearerToken", "sessionToken", "elevation" });
                List<string> early = new List<string>();
                Walk(collection.Items.Single(i => i.Name == name), known, early);
                AssertEqual("", String.Join("\n", early), "variables used before they are set, in " + name);
            }

            return Task.CompletedTask;
        }

        private static void Walk(PostmanItem item, HashSet<string> known, List<string> early)
        {
            if (item.Items != null)
            {
                foreach (PostmanItem child in item.Items) Walk(child, known, early);
                return;
            }

            foreach (Match used in Regex.Matches(JsonSerializer.Serialize(item.Request), @"\{\{([A-Za-z]\w*)\}\}"))
                if (!known.Contains(used.Groups[1].Value)) early.Add(item.Name + ": " + used.Groups[1].Value);
            foreach (Match set in Regex.Matches(Regex.Unescape(JsonSerializer.Serialize(item.Events)), @"collectionVariables\.set\(\s*['""](\w+)['""]"))
                known.Add(set.Groups[1].Value);
        }

        #endregion
    }
}
