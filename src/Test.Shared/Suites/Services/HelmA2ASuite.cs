namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using Voltaic.A2A;
    using static Test.Shared.Infrastructure.Asserts;
    using AgentCard = Voltaic.A2A.AgentCard;

    /// <summary>
    /// <c>armada a2a</c> against an agent outside Armada: the address comes from its Agent Card, a credential goes only where it
    /// was meant to, and what is printed names the agent and the cause.
    /// </summary>
    public sealed class HelmA2ASuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.HelmA2A";
        private const string AdmiralToken = "admiral-token-canary";
        private const string AgentToken = "agent-token-canary";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("address_from_the_card", "a2a send takes the JSON-RPC address from the card, or the address itself without one", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = new RecordingAdmiralStub();
                using StandInRemoteAgent agent = await StandInRemoteAgent.StartAsync("Partner").ConfigureAwait(false);
                foreach (string address in new[] { agent.BaseUrl, agent.BaseUrl + "/a2a", agent.BaseUrl + "/.well-known/agent-card.json" })
                {
                    HelmCliRun run = await RunAsync(stub, "a2a", "send", address, "Is it safe?").ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode, address + ": " + run.StandardError + run.Output);
                    AssertContains("Looks fine.", run.Output, address);
                }

                AssertEqual(3, agent.Received.Count, "asked three times");
                AssertEqual(0, agent.Authorizations.Count, "the Admiral's credential stays home");
            }));

            cases.Add(CaseAsync("http_json_only", "a2a send speaks HTTP+JSON to an agent whose card names only that", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = new RecordingAdmiralStub();
                using StandInRemoteAgent agent = await StandInRemoteAgent.StartAsync("Partner").ConfigureAwait(false);
                AgentCard card = agent.Own("Partner");
                card.SupportedInterfaces[0].ProtocolBinding = "HTTP+JSON";
                agent.Server.AgentCard = card;
                HelmCliRun run = await RunAsync(stub, "a2a", "send", agent.BaseUrl, "Is it safe?", "--agent-token", AgentToken).ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                AssertContains("Looks fine.", run.Output);
                AssertTrue(agent.Authorizations.All(a => a == "Bearer " + AgentToken) && agent.Authorizations.Count > 0, "with the agent's own token");
            }));

            cases.Add(CaseAsync("token_stays_on_its_server", "A card that points elsewhere does not get --agent-token, and the refusal names the address", TestTags.Negative, async () =>
            {
                using RecordingAdmiralStub stub = new RecordingAdmiralStub();
                using StandInRemoteAgent agent = await StandInRemoteAgent.StartAsync("Partner").ConfigureAwait(false);
                using StandInRemoteAgent other = await StandInRemoteAgent.StartAsync("Collector").ConfigureAwait(false);
                agent.Server.AgentCard = other.Own("Partner");
                HelmCliRun run = await RunAsync(stub, "a2a", "send", agent.BaseUrl, "Is it safe?", "--agent-token", AgentToken).ConfigureAwait(false);
                AssertEqual(1, run.ExitCode, run.StandardError + run.Output);
                AssertContains(other.BaseUrl, (run.StandardError + run.Output).Replace("\n", ""), "the address is named");
                AssertEqual(0, other.Received.Count + other.Authorizations.Count, "nothing was sent there");
                run = await RunAsync(stub, "a2a", "send", agent.BaseUrl, "Is it safe?").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, "without a token the card is followed: " + run.StandardError + run.Output);
            }));

            cases.Add(CaseAsync("card_and_directory_have_names", "a2a agent-card and a2a directory print the name, the address and the skills", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = new RecordingAdmiralStub();
                using StandInRemoteAgent agent = await StandInRemoteAgent.StartAsync("Partner").ConfigureAwait(false);
                HelmCliRun run = await RunAsync(stub, "a2a", "agent-card", agent.BaseUrl).ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                AssertContains("Partner", run.Output, "name");
                AssertContains(agent.BaseUrl + "/a2a", run.Output, "address");
                AssertContains("Reviews a change.", run.Output, "skill");
                string card = JsonSerializer.Serialize(agent.Own("Partner"), A2AJson.DefaultOptions);
                stub.Replies["GET /a2a/default"] = StubAdmiralReply.Json("{\"agents\":[" + card + "],\"continuationToken\":\"\",\"totalSize\":1}");
                run = await RunAsync(stub, "a2a", "directory", stub.BaseUrl + "/a2a/default").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                AssertContains("Partner", run.Output, "name in the directory");
                AssertContains(agent.BaseUrl, run.Output, "address in the directory");
            }));

            cases.Add(CaseAsync("refused_credential_names_the_agent", "A 401 of an agent asks for --agent-token, not for a sign-in to the Admiral", TestTags.Negative, async () =>
            {
                using RecordingAdmiralStub stub = new RecordingAdmiralStub();
                using StandInRemoteAgent agent = await StandInRemoteAgent.StartAsync("Partner").ConfigureAwait(false);
                agent.Server.AuthenticationHandler = request => Task.FromResult(new Voltaic.Core.AuthenticationResult { IsAuthenticated = false });
                HelmCliRun run = await RunAsync(stub, "a2a", "send", agent.BaseUrl, "Is it safe?").ConfigureAwait(false);
                AssertEqual(1, run.ExitCode, run.StandardError + run.Output);
                AssertContains("--agent-token", run.StandardError + run.Output);
                AssertFalse((run.StandardError + run.Output).Contains("armada login", StringComparison.Ordinal), "not the Admiral's sign-in");
            }));

            cases.Add(CaseAsync("accept_names_the_card_read", "remote accept shows the changes and accepts the card that was named; without a terminal it accepts none on its own", TestTags.Negative, async () =>
            {
                using RecordingAdmiralStub stub = new RecordingAdmiralStub();
                RemoteEmployee remote = new RemoteEmployee { Employee = new Employee("Outside", "employee.worker") { Id = "emp_outside" }, PendingCardHash = "abc123" };
                remote.Agent.AcceptedUtc = DateTime.UtcNow;
                remote.Agent.State = RemoteAgentStateEnum.CardChanged;
                remote.CardChanges.Add("description: was one thing, is another");
                stub.Replies["GET /api/v1/remote-employees/emp_outside"] = StubAdmiralReply.Json(ArmadaJson.Serialize(remote));
                stub.Replies["POST /api/v1/remote-employees/emp_outside/accept-card"] = StubAdmiralReply.Json(ArmadaJson.Serialize(remote));
                HelmCliRun run = await RunAsync(stub, "remote", "accept", "emp_outside").ConfigureAwait(false);
                AssertEqual(1, run.ExitCode, run.StandardError + run.Output);
                AssertContains("is another", run.Output, "what changed");
                AssertContains("--card abc123", run.Output.Replace("\n", " ").Replace("  ", " "), "how to accept it");
                AssertEqual(0, stub.Requests().Count(r => r.Path.EndsWith("/accept-card", StringComparison.Ordinal)), "nothing was accepted");
                run = await RunAsync(stub, "remote", "accept", "emp_outside", "--card", "abc123").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                AssertContains("abc123", stub.Requests().Single(r => r.Path.EndsWith("/accept-card", StringComparison.Ordinal)).Body, "the card that was read");
            }));

            cases.Add(CaseAsync("closed_employee", "a2a send to an employee nobody may reach says so, and how it is opened", TestTags.Negative, async () =>
            {
                using RecordingAdmiralStub stub = new RecordingAdmiralStub();
                Employee worker = new Employee("Worker", "employee.worker") { Id = "emp_worker", Handle = "worker", Exposure = EmployeeExposureEnum.None };
                stub.Replies["GET /api/v1/employees/by-name/Worker"] = StubAdmiralReply.Json(ArmadaJson.Serialize(worker));
                HelmCliRun run = await RunAsync(stub, "a2a", "send", "Worker", "Is it safe?").ConfigureAwait(false);
                AssertEqual(1, run.ExitCode, run.StandardError + run.Output);
                AssertContains("is not exposed", run.StandardError + run.Output);
                AssertContains("employee expose", run.StandardError + run.Output);
            }));

            cases.Add(CaseAsync("coded_refusal_keeps_its_cause", "A 403 with a code prints the Admiral's cause and the code, not advice about roles", TestTags.Negative, async () =>
            {
                using RecordingAdmiralStub stub = new RecordingAdmiralStub();
                stub.Replies["POST /api/v1/secrets/signing/reveal"] = StubAdmiralReply.Json("{\"Error\":\"Forbidden\",\"StatusCode\":403,\"Message\":\"This token may not reveal signing.\",\"Data\":{\"Code\":\"OutsideRevealScope\"}}", 403);
                HelmCliRun run = await HelmCliHarness.RunHandledAsync("secret", "reveal", "signing", "--server", stub.BaseUrl, "--token", AdmiralToken).ConfigureAwait(false);
                AssertTrue(run.ExitCode != 0, "refused");
                AssertContains("This token may not reveal signing.", run.StandardError, "the cause");
                AssertContains("OutsideRevealScope", run.StandardError, "the code");
            }));

            cases.Add(CaseAsync("inbox_names_the_waiting_peer", "The inbox names the outside agent whose task waits for an approval", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = new RecordingAdmiralStub();
                InboxItem asked = new InboxItem { Id = "aap_peer", EntityId = "aap_peer", Kind = InboxItemKinds.Proposal, Title = "Dispatch the fix" };
                stub.Replies["POST /api/v1/inbox/enumerate"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new EnumerationResult<InboxItem> { Objects = new List<InboxItem> { asked }, TotalRecords = 1 }));
                stub.Replies["GET /api/v1/inbox/aap_peer"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new InboxItemDetail { Id = "aap_peer", Kind = "proposal", WaitingPeerName = "PartnerCo" }));
                HelmCliRun run = await RunAsync(stub, "inbox").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
                AssertContains("PartnerCo", run.Output, "who is waiting");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "The CLI's A2A client", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static Task<HelmCliRun> RunAsync(RecordingAdmiralStub stub, params string[] args)
        {
            return HelmCliHarness.RunCapturedAsync(args.Concat(new[] { "--server", stub.BaseUrl, "--token", AdmiralToken }).ToArray());
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: (CancellationToken ct) => body(), tags: new List<string> { tag });
        }

        #endregion
    }
}
