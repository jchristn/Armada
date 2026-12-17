namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Socket;
    using Armada.Core;
    using Armada.Core.ApiSurface;
    using Armada.Helm.Infrastructure;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The contract check of ArmadaClient, ArmadaSocket and the CLI: another major stops the first request with an error
    /// that names the side to update.
    /// </summary>
    public sealed class ClientContractVersionSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string Suite = "Client.ContractVersion";
        private const string Url = "http://127.0.0.1:9";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "majors_are_compared", "Only the major part counts, and the older side is the one to update", () =>
            {
                AssertNull(ContractMismatchNotice.Compare("2.0", "2.7"), "minors differ");
                AssertNull(ContractMismatchNotice.Compare(null, "2.0"), "no client version");
                AssertEqual(ContractMismatchNotice.UpdateClient, ContractMismatchNotice.Compare("1.8", "2.0")!.Update, "older client");
                AssertEqual(ContractMismatchNotice.UpdateAdmiral, ContractMismatchNotice.Compare("2.0", "1.x")!.Update, "older Admiral");
                AssertEqual(ContractMismatchNotice.UpdateClient, ContractMismatchNotice.Compare("new", "2.0")!.Update, "unreadable client version");
            }));

            cases.Add(TuiCase.Async(Suite, "client_stops_at_another_major", "A request to an Admiral of another major is not sent", async () =>
            {
                foreach (string health in new[] { "{\"Version\":\"1.8.0\"}", "{\"Version\":\"3.1.0\",\"ContractVersion\":\"3.0\"}" })
                {
                    StubHttpHandler stub = new StubHttpHandler().Json("GET", ArmadaContractHandler.HealthPath, health);
                    using (ArmadaClient client = new ArmadaClient(new ArmadaClientOptions(Url) { CheckContract = true }, stub))
                    {
                        ArmadaContractMismatchException mismatch = await MismatchAsync(() => client.Server.StopAsync());
                        bool older = health.Contains("1.8.0", StringComparison.Ordinal);
                        AssertContains(older ? "Update the Admiral" : "Update the client", mismatch.Message, "the side to update");
                        AssertEqual(ContractMismatchNotice.MismatchCode, mismatch.Code, "code");
                        AssertEqual(0, stub.CountFor("POST", "/api/v1/server/stop"), "the request was not sent");
                        AssertNotNull(await client.Status.GetHealthAsync(), "health stays readable");

                        // The Admiral is updated while the client runs.
                        stub.Json("GET", ArmadaContractHandler.HealthPath, "{\"Version\":\"2.0.0\",\"ContractVersion\":\"2.0\"}");
                        stub.Json("POST", "/api/v1/server/stop", "{}");
                        await client.Server.StopAsync();
                        int checks = stub.CountFor("GET", ArmadaContractHandler.HealthPath);
                        await client.Server.StopAsync();
                        AssertEqual(checks, stub.CountFor("GET", ArmadaContractHandler.HealthPath), "a match is remembered");
                    }
                }
            }));

            cases.Add(TuiCase.Async(Suite, "client_maps_the_refusal", "The Admiral's refusal raises the same typed error, and a failed check stops nothing", async () =>
            {
                StubHttpHandler stub = new StubHttpHandler();
                stub.Json("POST", "/api/v1/server/stop", "{\"Error\":\"UnprocessableEntity\",\"Message\":\"m\",\"Data\":{\"Code\":\"ContractMismatch\",\"ClientContract\":\"2.0\",\"AdmiralContract\":\"3.0\"}}", HttpStatusCode.UnprocessableEntity);
                using (ArmadaClient client = new ArmadaClient(new ArmadaClientOptions(Url) { CheckContract = true }, stub))
                {
                    ArmadaContractMismatchException mismatch = await MismatchAsync(() => client.Server.StopAsync());
                    AssertEqual("3.0", mismatch.Notice.AdmiralContract, "the Admiral's contract");
                }
            }));

            cases.Add(TuiCase.Async(Suite, "header_goes_to_the_admiral_only", "The header is on requests to the Admiral and on no other", async () =>
            {
                HeaderRecordingHandler recorder = new HeaderRecordingHandler();
                using (HttpClient client = new HttpClient(new ArmadaContractHandler(() => Url, recorder) { CheckAdmiral = false }))
                {
                    await client.GetAsync(Url + "/api/v1/whoami");
                    await client.GetAsync("http://127.0.0.1:99/api/v1/whoami");
                    await client.GetAsync(Url + ArmadaContractHandler.HealthPath);
                }

                AssertEqual(Constants.ContractVersion + ",,", String.Join(",", recorder.Seen), "contract header by request");
            }));

            cases.Add(TuiCase.Async(Suite, "socket_reports_another_major", "ArmadaSocket raises ContractMismatch once, does not connect, and commands throw it", async () =>
            {
                int opened = 0;
                ContractMismatchNotice notice = ContractMismatchNotice.Compare("2.0", "3.0")!;
                ArmadaSocketOptions options = new ArmadaSocketOptions(Url, () => "tok")
                {
                    ContractCheck = token => throw new ArmadaContractMismatchException(notice, null, "GET", "/"),
                    Delay = (ms, token) => Task.Delay(5, token),
                    TransportFactory = () =>
                    {
                        Interlocked.Increment(ref opened);
                        return new FakeSocketTransport(false);
                    }
                };
                using (ArmadaSocket socket = new ArmadaSocket(options))
                {
                    int raised = 0;
                    socket.ContractMismatch += (s, e) => Interlocked.Increment(ref raised);
                    socket.Start();
                    AssertTrue(SpinWait.SpinUntil(() => Volatile.Read(ref opened) >= 3, 5000), "it keeps trying");
                    AssertEqual(1, Volatile.Read(ref raised), "told once");
                    AssertFalse(socket.IsConnected, "not connected");
                    await MismatchAsync(() => socket.CommandAsync<string>("status"));
                    await socket.StopAsync();
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "cli_prints_the_message", "The CLI prints which side to update", () =>
            {
                using (StringWriter error = new StringWriter())
                {
                    ArmadaContractMismatchException mismatch = new ArmadaContractMismatchException(ContractMismatchNotice.Compare("2.0", "1.x")!, null, "GET", "/api/v1/status");
                    AssertEqual(HelmErrorHandler.TargetErrorExitCode, HelmErrorHandler.Handle(mismatch, error), "exit code");
                    AssertContains("Error: This client speaks contract 2.0 and the Admiral speaks contract 1.x. Update the Admiral", error.ToString(), "message");
                }
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Client contract version", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<ArmadaContractMismatchException> MismatchAsync(Func<Task> call)
        {
            try
            {
                await call();
            }
            catch (ArmadaContractMismatchException mismatch)
            {
                return mismatch;
            }

            throw new AssertionException("Expected ArmadaContractMismatchException.");
        }

        #endregion
    }
}
