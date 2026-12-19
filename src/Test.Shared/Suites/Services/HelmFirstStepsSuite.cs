namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What an operator meets when following the upgrade and manifest quickstarts of GETTING_STARTED.md (AG-12.4).
    /// </summary>
    public sealed class HelmFirstStepsSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.HelmFirstSteps";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("stops_an_old_admiral", "The new CLI stops a 1.x Admiral with the key of its settings file, and never sends that key to a later one", async () =>
            {
                string settings = Path.Combine(TestTemp.NewDirectory("old_admiral"), "settings.json");
                File.WriteAllText(settings, "{\"ApiKey\":\"ak_old\"}");
                foreach (string version in new[] { "1.7.0", "2.0.0" })
                {
                    using RecordingAdmiralStub stub = new RecordingAdmiralStub();
                    stub.Replies["GET /api/v1/status/health"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new HealthResponse { Version = version }));
                    stub.Replies["POST /api/v1/server/stop"] = StubAdmiralReply.Json("{}");
                    using HttpClient client = new HttpClient();
                    bool old = version.StartsWith("1.", StringComparison.Ordinal);
                    AssertEqual(old, await OldAdmiral.StopAsync(client, stub.BaseUrl, settings).ConfigureAwait(false), version);
                    AssertEqual(old ? 1 : 0, stub.Requests().Count(r => r.Method == "POST"), version + " was asked to stop");
                    AssertFalse(await OldAdmiral.StopAsync(client, stub.BaseUrl, settings + ".missing").ConfigureAwait(false), version + " without a key");
                }
            }));

            cases.Add(CaseAsync("names_the_first_sign_in", "The CLI says where the first sign-in is, and which command takes it", () =>
            {
                string directory = TestTemp.NewDirectory("first_sign_in");
                AssertNull(FirstSignInNotice.Read(directory), "nothing to use");
                string file = Path.Combine(directory, "first-sign-in.txt");
                File.WriteAllText(file, "Sign in as admin@armada\nPassword: x");
                string password = FirstSignInNotice.Read(directory)!;
                AssertContains(file, password);
                AssertTrue(password.EndsWith("armada login", StringComparison.Ordinal), password);
                File.WriteAllText(file, "One-time sign-in code: x");
                AssertContains("armada login --code", FirstSignInNotice.Read(directory)!);
                return Task.CompletedTask;
            }));

            cases.Add(CaseAsync("no_undo_for_nothing", "An apply that changed nothing offers no undo", async () =>
            {
                string file = Path.Combine(TestTemp.NewDirectory("manifest_undo"), "team.yaml");
                File.WriteAllText(file, "apiVersion: armada.organization/v1\nkind: Organization\nemployees: []\n");
                foreach (bool changed in new[] { false, true })
                {
                    using RecordingAdmiralStub stub = new RecordingAdmiralStub();
                    ManifestApply apply = new ManifestApply { Id = "mfa_1" };
                    if (changed) apply.Steps.Add(new ManifestStep { EmployeeName = "Worker" });
                    stub.Replies["POST /api/v1/organization/manifest/apply"] = StubAdmiralReply.Json(ArmadaJson.Serialize(apply), 201);
                    HelmCliRun run = await HelmCliHarness.RunHandledAsync("org", "apply", file, "--server", stub.BaseUrl, "--token", "first-steps").ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                    AssertEqual(changed, run.Output.Contains("armada org revert mfa_1", StringComparison.Ordinal), run.Output);
                }
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Helm first steps", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: (CancellationToken ct) => body(), tags: new List<string> { TestTags.Positive });
        }

        #endregion
    }
}
