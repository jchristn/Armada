namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using System.Text;
    using System.Text.RegularExpressions;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Test.Shared.Suites.Tui;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Every public Armada.Client API method is called by a Client.Contract.* suite (the live-server contract tests in
    /// src/Test.Shared/Suites/Client/ClientContract*.cs) or listed here with where it is covered instead. A new client
    /// method without a contract test fails, and so does a stale list entry.
    /// </summary>
    public sealed class ClientCoverageSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string Suite = "Client.Coverage";

        private const string Destructive = "Destructive to the shared live test server; request and reply shape covered by Client.Destructive (recording stub), the route by Client.RouteSurface, and the screen flow by Tui.Admin.ServerSettings";

        private const string RemoteAgent = "Needs an agent outside Armada to fetch a card from; the live calls run against an in-process stand-in agent in Services.RemoteEmployees and the route by Client.RouteSurface";

        /// <summary>
        /// Client methods not called by a live contract suite, with where they are covered.
        /// </summary>
        private static readonly Dictionary<string, string> _CoveredElsewhere = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Conversations.AnswerQuestionsAsync"] = "Only the running turn of a captain asks, which the shared contract server does not have; live client calls are covered by E2E.ConversationQuestions",
            ["Conversations.DismissQuestionsAsync"] = "Only the running turn of a captain asks, which the shared contract server does not have; live client calls are covered by E2E.ConversationQuestions",
            ["AgentAudit.EnumerateAsync"] = "Its rows come from calls of employees, which the live contract suites do not make; live client reads, filters, scope and export are covered by E2E.Records",
            ["AgentAudit.ExportAsync"] = "Its rows come from calls of employees, which the live contract suites do not make; live client reads, filters, scope and export are covered by E2E.Records",
            ["AgentAudit.GetAsync"] = "Its rows come from calls of employees, which the live contract suites do not make; live client reads, filters, scope and export are covered by E2E.Records",
            ["Manifest.AdoptCompanyStructureAsync"] = "Live client calls against a tenant with the earlier organization, which the shared contract server does not hold, covered by E2E.CompanyStructure",
            ["Manifest.PreviewCompanyStructureAsync"] = "Live client calls against a tenant with the earlier organization, which the shared contract server does not hold, covered by E2E.CompanyStructure",
            ["Manifest.ApplyAsync"] = "Live client calls against a server with employees and applies of their own, which the shared contract server does not hold, covered by E2E.Manifests",
            ["Manifest.EnumerateAppliesAsync"] = "Live client calls against a server with employees and applies of their own, which the shared contract server does not hold, covered by E2E.Manifests",
            ["Manifest.ExportAsync"] = "Live client calls against a server with employees and applies of their own, which the shared contract server does not hold, covered by E2E.Manifests",
            ["Manifest.GetApplyAsync"] = "Live client calls against a server with employees and applies of their own, which the shared contract server does not hold, covered by E2E.Manifests",
            ["Manifest.PreviewAsync"] = "Live client calls against a server with employees and applies of their own, which the shared contract server does not hold, covered by E2E.Manifests",
            ["Manifest.RevertAsync"] = "Live client calls against a server with employees and applies of their own, which the shared contract server does not hold, covered by E2E.Manifests",
            ["Organization.EnumerateAdviceAsync"] = "Live client calls against a server with employees and applies of their own, which the shared contract server does not hold, covered by E2E.Manifests",
            ["Organization.GetAdviceAsync"] = "Live client calls against a server with employees and applies of their own, which the shared contract server does not hold, covered by E2E.Manifests",
            ["Missions.ExplainAssignmentAsync"] = "Live client calls with a tenant of its own, covered by E2E.Routing",
            ["Pipelines.ComposeAsync"] = "Live client calls with a tenant of its own, covered by E2E.Routing",
            ["Pipelines.SuggestAsync"] = "Live client calls with a tenant of its own, covered by E2E.Routing",
            ["Triggers.CreateAsync"] = "Live client calls of a signed-in person with signed deliveries, which the shared contract server's client does not make, covered by E2E.Triggers",
            ["Triggers.DeleteAsync"] = "Live client calls of a signed-in person with signed deliveries, which the shared contract server's client does not make, covered by E2E.Triggers",
            ["Triggers.EnumerateAsync"] = "Live client calls of a signed-in person with signed deliveries, which the shared contract server's client does not make, covered by E2E.Triggers",
            ["Triggers.EnumerateFiresAsync"] = "Live client calls of a signed-in person with signed deliveries, which the shared contract server's client does not make, covered by E2E.Triggers",
            ["Triggers.GetAsync"] = "Live client calls of a signed-in person with signed deliveries, which the shared contract server's client does not make, covered by E2E.Triggers",
            ["Triggers.GetFireAsync"] = "Live client calls of a signed-in person with signed deliveries, which the shared contract server's client does not make, covered by E2E.Triggers",
            ["Triggers.ListAsync"] = "Live client calls of a signed-in person with signed deliveries, which the shared contract server's client does not make, covered by E2E.Triggers",
            ["Triggers.TestAsync"] = "Live client calls of a signed-in person with signed deliveries, which the shared contract server's client does not make, covered by E2E.Triggers",
            ["Triggers.UpdateAsync"] = "Live client calls of a signed-in person with signed deliveries, which the shared contract server's client does not make, covered by E2E.Triggers",
            ["Pipelines.PreviewResolutionAsync"] = "Live client calls against a server with employees and applies of their own, which the shared contract server does not hold, covered by E2E.Manifests",
            ["CaptainSelection.AuthorizeRecoveryAsync"] = "Authenticated SDK administrator recovery mutation, scope, revisions and running-state conflicts covered by E2E.CaptainSelectionApi",
            ["CaptainSelection.GetAsync"] = "Live SDK/Core-client owner, retained history, redaction and read-only preview contracts covered by E2E.CaptainSelectionApi",
            ["CaptainSelection.GetHistoryAsync"] = "Live SDK/Core-client owner, retained history, redaction and read-only preview contracts covered by E2E.CaptainSelectionApi",
            ["CaptainSelection.GetDecisionAsync"] = "Live SDK/Core-client owner, retained history, redaction and read-only preview contracts covered by E2E.CaptainSelectionApi",
            ["CaptainSelection.GetCandidatesAsync"] = "Live SDK/Core-client owner, retained history, redaction and read-only preview contracts covered by E2E.CaptainSelectionApi",
            ["Server.GenerateSyntheticActivityAsync"] = "Live generated activity replay covered by E2E.SyntheticActivity",
            ["RuntimeLogins.OpenTerminalAsync"] = "Opens a real sign-in terminal on the login's host, so the live contract suites do not call it; the route is checked by Client.RouteSurface, its 503, 404 and 409 answers by E2E.RuntimeLogin, and the Harbor capability gate and launcher by Services.RuntimeLoginTerminal with fake launchers",
            ["Workspace.OpenTerminalAsync"] = "Opens a real terminal window on the machine that holds the checkout, so the live contract suites do not call it; the route is checked by Client.RouteSurface and its answers (Harbor, older Harbor, owner, refused roots, Admiral host) by Services.WorkspaceTerminal",
            ["TokenUsage.ImportSyntheticAsync"] = "Live SDK import, replay, scope, summary, and conflict coverage in E2E.TokenUsageSyntheticApi",
            ["A2AManagement.AcceptAgentCardAsync"] = RemoteAgent,
            ["A2AManagement.AddRemoteEmployeeAsync"] = RemoteAgent,
            ["A2AManagement.AnnounceRemoteAgentAsync"] = RemoteAgent,
            ["A2AManagement.HireRemoteEmployeeAsync"] = RemoteAgent,
            ["A2AManagement.RefreshRemoteAgentCardAsync"] = RemoteAgent,
            ["A2AManagement.GetRemoteEmployeeAsync"] = RemoteAgent,
            ["Server.RestartAsync"] = Destructive,
            ["Server.ResetAsync"] = Destructive,
            ["Server.RebuildAsync"] = Destructive,
            ["Server.RollbackAsync"] = Destructive,
            ["Server.RestoreBackupAsync"] = Destructive + "; the live restore path is drilled by E2E.BackupRestoreDrill"
        };

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "every_method_exercised", "Every client method is exercised against the live server or listed as covered elsewhere", () =>
            {
                List<string> methods = ClientRouteMap.ApiMethods().Select(m => m.Name).Distinct().ToList();
                HashSet<string> areas = new HashSet<string>(ClientRouteMap.ApiMethods().Select(m => m.Area.Name), StringComparer.Ordinal);
                string folder = Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "src", "Test.Shared", "Suites", "Client");
                HashSet<string> called = new HashSet<string>(StringComparer.Ordinal);
                foreach (string file in Directory.GetFiles(folder, "ClientContract*.cs"))
                {
                    foreach (Match match in Regex.Matches(File.ReadAllText(file), @"\.(\w+)\.(\w+Async)\("))
                    {
                        if (areas.Contains(match.Groups[1].Value)) called.Add(match.Groups[1].Value + "." + match.Groups[2].Value);
                    }
                }

                StringBuilder problems = new StringBuilder();
                foreach (string method in methods.OrderBy(m => m, StringComparer.Ordinal))
                {
                    bool exercised = called.Contains(method);
                    bool listed = _CoveredElsewhere.ContainsKey(method);
                    if (!exercised && !listed) problems.Append("not exercised by a Client.Contract suite: ").Append(method).Append('\n');
                    if (exercised && listed) problems.Append("stale entry (a contract suite calls it now): ").Append(method).Append('\n');
                }

                foreach (string listed in _CoveredElsewhere.Keys)
                {
                    if (!methods.Contains(listed)) problems.Append("stale entry (no such client method): ").Append(listed).Append('\n');
                }

                if (problems.Length > 0) throw new AssertionException("Client contract coverage:\n" + problems.ToString());
                AssertTrue(methods.Count - _CoveredElsewhere.Count >= 300, "live-exercised methods: " + (methods.Count - _CoveredElsewhere.Count));
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract coverage", cases: cases);
        }

        #endregion
    }
}
