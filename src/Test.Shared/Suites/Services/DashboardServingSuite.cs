namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Server.Dashboard;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What an Admiral answers under /dashboard with and without a React build: the build's files, or a page that says
    /// the dashboard is not built. The i18n catalog and the logos, which no React build carries, are served either way.
    /// </summary>
    public sealed class DashboardServingSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.DashboardServing";
        private const string NotBuiltText = "The dashboard is not built";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the dashboard serving suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("without_a_build_dashboard_says_so", "Without a React build every /dashboard page answers 503 and says how to build it", TestTags.Negative, async ct =>
            {
                await RunAsync(null, async client =>
                {
                    foreach (string path in new string[] { "/dashboard", "/dashboard/", "/dashboard/missions/msn_1", "/dashboard/js/dashboard.js", "/dashboard/views/home.html" })
                    {
                        using (HttpResponseMessage response = await client.GetAsync(path, ct).ConfigureAwait(false))
                        {
                            string body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                            AssertEqual(HttpStatusCode.ServiceUnavailable, response.StatusCode, path);
                            AssertEqual("text/html", response.Content.Headers.ContentType?.MediaType, path);
                            AssertContains(NotBuiltText, body, path);
                            AssertContains("scripts/common/deploy-dashboard.sh", body, path + " names the build script");
                            AssertContains("scripts\\windows\\deploy-dashboard.bat", body, path + " names the Windows build script");
                        }
                    }

                    await AssertSharedFilesAsync(client, ct).ConfigureAwait(false);

                    using (HttpResponseMessage missing = await client.GetAsync("/img/none.png", ct).ConfigureAwait(false))
                        AssertEqual(HttpStatusCode.NotFound, missing.StatusCode, "an unknown image");
                }, ct).ConfigureAwait(false);
            }));

            cases.Add(Case("with_a_build_dashboard_serves_it", "With a React build /dashboard serves its files, its index for other pages, and the shared files", TestTags.Positive, async ct =>
            {
                await RunAsync("<!doctype html><title>React build</title>", async client =>
                {
                    foreach (string path in new string[] { "/dashboard", "/dashboard/missions/msn_1" })
                    {
                        using (HttpResponseMessage response = await client.GetAsync(path, ct).ConfigureAwait(false))
                        {
                            AssertEqual(HttpStatusCode.OK, response.StatusCode, path);
                            AssertContains("React build", await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false), path);
                        }
                    }

                    await AssertSharedFilesAsync(client, ct).ConfigureAwait(false);
                }, ct).ConfigureAwait(false);
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Dashboard Serving",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task RunAsync(string? index, Func<HttpClient, Task> body, CancellationToken token)
        {
            string dataDir = TestTemp.NewDirectory("dashserve");
            string dashboard = Path.Combine(dataDir, "react");
            Directory.CreateDirectory(dashboard);
            if (index != null) await File.WriteAllTextAsync(Path.Combine(dashboard, "index.html"), index, token).ConfigureAwait(false);

            using (IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("dashserve", dataDir, token).ConfigureAwait(false))
            {
                try
                {
                    // An explicit dashboardPath keeps a dashboard deployed on this machine out of the test.
                    using (InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDir, isolated.Settings, settings => settings.DashboardPath = dashboard).ConfigureAwait(false))
                    using (HttpClient client = new HttpClient { BaseAddress = new Uri(server.BaseUrl) })
                    {
                        await body(client).ConfigureAwait(false);
                    }
                }
                finally
                {
                    StaticFileHandler.SetExternalPath(null);
                }
            }
        }

        private static async Task AssertSharedFilesAsync(HttpClient client, CancellationToken token)
        {
            I18nCatalog catalog = ArmadaJson.Deserialize<I18nCatalog>(await client.GetStringAsync("/dashboard/i18n/armada.json", token).ConfigureAwait(false))
                ?? throw new AssertionException("the catalog is empty");
            AssertEqual("en", catalog.DefaultLocale, "the catalog's default locale");

            foreach (string path in new string[] { "/img/logo-dark-grey.png", "/img/logo-light-grey.png", "/dashboard/img/logo.png" })
            {
                using (HttpResponseMessage response = await client.GetAsync(path, token).ConfigureAwait(false))
                {
                    AssertEqual(HttpStatusCode.OK, response.StatusCode, path);
                    AssertEqual("image/png", response.Content.Headers.ContentType?.MediaType, path);
                }
            }
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: body,
                tags: new List<string> { tag });
        }

        #endregion
    }
}
