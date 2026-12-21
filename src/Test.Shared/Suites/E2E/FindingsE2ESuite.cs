namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Chat;
    using Armada.Server;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Client;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Findings on a live Admiral (AG-7.1, AG-7.2, AG-7.19 to AG-7.21): a stub Judge rejects a stub Worker, whose rework has to
    /// answer the finding before the Judge checks the answer; and the same finding over REST, the WebSocket and MCP.
    /// </summary>
    public sealed class FindingsE2ESuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.Findings";
        private const int LiveTimeoutMs = 180000;
        private const string TeamChannel = "CFINDINGS";
        private const string CleanChannel = "CCLEAN";
        private const string CleanMarker = "Rename the clean label";
        private const string Passed = "**Review passed:**";
        private readonly StubCaptainBehavior _Behavior = new StubCaptainBehavior();
        private readonly ConcurrentQueue<string> _Launches = new ConcurrentQueue<string>();
        private int _Reworks = 0;

        /// <summary>
        /// Instantiate.
        /// </summary>
        public FindingsE2ESuite()
        {
            _Behavior.OnMission = Script;
        }

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                ClientContract.Case(SuiteId, this, "rework_answers_and_review_verifies", "A rejected change is reworked: a result that answers nothing is asked again, the fix is recorded, the next review verifies it, and a team feed channel shows the finding and its answer under the two employees' names", LiveAsync, fx => StubCaptainRuntime.Install(fx.Server, _Behavior)),
                ClientContract.Case(SuiteId, this, "clean_review_in_the_feed", "A review that passes the work at once with no finding posts one short line under the reviewer's name in the work's team feed thread", CleanAsync, fx => StubCaptainRuntime.Install(fx.Server, _Behavior)),
                ClientContract.Case(SuiteId, this, "rest_and_socket", "A person lists, answers, reopens and verifies a finding over REST and the WebSocket; refusals have their status and another tenant is told nothing", SurfaceAsync),
                new TestCaseDescriptor(SuiteId, "mcp_tools", "The MCP tools list, answer and check findings; filing and amending are for employees' runs", ct => McpAsync(), tags: new List<string> { TestTags.EndToEnd })
            };
            return new TestSuiteDescriptor(SuiteId, "Findings end to end", cases);
        }

        private StubMissionScript Script(StubMissionLaunch launch)
        {
            string text = launch.Prompt ?? "";
            string instructions = Path.Combine(launch.WorkingDirectory, MissionPromptBuilder.GetInstructionsFileName("ClaudeCode"));
            if (File.Exists(instructions)) text += "\n" + File.ReadAllText(instructions);
            string? finding = Regex.Match(text, "- (fnd_[A-Za-z0-9_]+) \\(").Groups[1].Value is string id && id.Length > 0 ? id : null;
            if (text.Contains(CleanMarker, StringComparison.Ordinal))
            {
                if (!text.Contains("You are an Armada judge agent", StringComparison.Ordinal)) return Output("Built it.\n" + StageOutputContract.ResultMarker + " COMPLETE", true);
                StringBuilder clean = new StringBuilder();
                foreach (string lens in JudgeContract.RequiredLenses) clean.Append("## ").Append(lens).Append("\nInspected `stub.txt` and ran `git --version` (exit 0); the change does what was asked.\n");
                clean.Append("## Verdict\n").Append(StageOutputContract.VerdictMarker).Append(" PASS");
                return Output(clean.ToString(), false);
            }

            if (text.Contains("You are an Armada judge agent", StringComparison.Ordinal))
            {
                int round = finding == null ? 1 : 2;
                _Launches.Enqueue("judge " + round + " " + (text.Contains("## Findings you raised earlier", StringComparison.Ordinal) ? "checks " + finding : "reviews"));
                StringBuilder review = new StringBuilder();
                foreach (string lens in JudgeContract.RequiredLenses)
                    review.Append("## ").Append(lens).Append("\nInspected `stub.txt` and ran `git --version` (exit 0); ").Append(round == 1 ? "empty input is accepted.\n" : "the change does what was asked.\n");
                if (round == 1)
                    review.Append("## Affected Case\nFile: stub.txt:1\nScenario: an empty body is posted and accepted; the requirement says it is refused.\n## Findings\n1. [blocking] stub.txt:1 - Scenario: empty input is sent; the requirement says it is refused; expected an error, actual success. Required fix: refuse empty input.\n");
                else
                    review.Append(FindingAnswers.Marker).Append(' ').Append(finding).Append(" VERIFIED empty input is refused now\n");
                review.Append("## Verdict\n").Append(StageOutputContract.VerdictMarker).Append(round == 1 ? " FAIL" : " PASS");
                return Output(review.ToString(), false);
            }

            if (finding == null)
            {
                _Launches.Enqueue("worker");
                return Output("Built it.\n" + StageOutputContract.ResultMarker + " COMPLETE", true);
            }

            int attempt = System.Threading.Interlocked.Increment(ref _Reworks);
            _Launches.Enqueue("rework " + attempt + " " + finding);
            string answer = attempt == 1 ? "" : FindingAnswers.Marker + " " + finding + " FIXED\n";
            return Output("Reworked.\n" + answer + StageOutputContract.ResultMarker + " COMPLETE", true);
        }

        private static StubMissionScript Output(string text, bool commit)
        {
            return new StubMissionScript { Commit = commit, Lines = text.Split('\n').ToList(), FinalMessage = text };
        }

        private async Task LiveAsync(ArmadaClient c, E2EServerFixture fx)
        {
            await LiveServerSetup.CreateCaptainAsync(c, "findings-a").ConfigureAwait(false);
            await LiveServerSetup.CreateCaptainAsync(c, "findings-b").ConfigureAwait(false);
            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(c, "findings", LandingModeEnum.LocalMerge).ConfigureAwait(false);
            Pipeline pipeline = (await c.Pipelines.CreateAsync(new Pipeline
            {
                Name = "Findings" + ClientContract.Suffix(), JudgeStrength = JudgeStrengthPolicyEnum.Off,
                Stages = new List<PipelineStage> { new PipelineStage { EmployeeName = "Worker", Order = 1 }, new PipelineStage { EmployeeName = "Judge", Order = 2 } }
            }).ConfigureAwait(false))!;
            ScriptedChatConnector chat = await TeamFeedAsync(fx).ConfigureAwait(false);
            VoyageCreateRequest create = new VoyageCreateRequest { Title = "Findings", VesselId = setup.Vessel.Id, Pipeline = pipeline.Name };
            create.Missions.Add(new DispatchRequest { VesselId = setup.Vessel.Id, Title = "Refuse empty input", Description = "Refuse empty input." });
            Voyage voyage = (await c.Voyages.CreateAsync(create).ConfigureAwait(false))!;
            Voyage? now = null;
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                now = await c.Voyages.GetAsync(voyage.Id).ConfigureAwait(false);
                return now != null && (now.Status == VoyageStatusEnum.Complete || now.Status == VoyageStatusEnum.Failed || now.Status == VoyageStatusEnum.Cancelled);
            }, LiveTimeoutMs).ConfigureAwait(false);
            List<Mission> missions = (await fx.Server.Database!.Missions.EnumerateByVoyageAsync(voyage.Id).ConfigureAwait(false)).OrderBy(m => m.CreatedUtc).ToList();
            string detail = String.Join("; ", _Launches) + "\n" + String.Join("\n", missions.Select(m => m.Title + " " + m.Status + " " + m.FailureReason + " " + m.AssignmentBlocker?.Summary)) + "\n" + String.Join("; ", _Behavior.Errors);
            AssertEqual(VoyageStatusEnum.Complete, now?.Status, detail);

            List<Finding> findings = (await c.Findings.EnumerateAsync(new FindingEnumerateRequest { VoyageId = voyage.Id }).ConfigureAwait(false))!.Objects;
            AssertEqual(1, findings.Count, detail);
            Finding finding = findings[0];
            AssertEqual(FindingStateEnum.Closed, finding.State, detail);
            AssertEqual(FindingDispositionEnum.Fixed, finding.Disposition);
            AssertEqual(FindingVerificationEnum.Verified, finding.Verification);
            AssertContains("empty input is refused now", finding.VerificationEvidence ?? "");
            AssertNotNull(finding.CommitHash, "the commit of the rework");
            AssertEqual("Code Reviewer", finding.AuthorEmployeeName);
            AssertEqual("Software Engineer", finding.AddresseeEmployeeName);
            Mission rework = missions.Single(m => m.ReworkRound == 1 && m.Duty == DutyEnum.Build);
            AssertEqual(rework.Id, finding.DisposedMissionId);
            AssertEqual(2, _Reworks, "the result without an answer was asked again once: " + detail);
            AssertTrue(_Launches.Any(l => l == "judge 2 checks " + finding.Id), detail);
            FindingDetail history = (await c.Findings.GetAsync(finding.Id).ConfigureAwait(false))!;
            AssertEqual("Filed,Disposed,Verified", String.Join(",", history.Events.Select(e => e.Act)));

            // AG-16.23 step 2: the person who reads the team's channel watches the reviewer and the builder talk.
            string[] said = { "Code Reviewer: **Blocking finding for Software Engineer (stub.txt:1):**", "Software Engineer: **On the finding", "Code Reviewer: **Finding" };
            List<ChatOutgoing> Shown() => chat.Sent.Where(p => p.ChannelId == TeamChannel).ToList();
            await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(said.All(w => Shown().Any(p => (p.AuthorName + ": " + p.Text).StartsWith(w, StringComparison.Ordinal)))), 30000).ConfigureAwait(false);
            List<ChatOutgoing> shown = Shown();
            string feed = String.Join("\n", shown.Select(p => p.AuthorName + ": " + p.Text + " [" + p.ThreadId + "]"));
            foreach (string w in said) AssertTrue(shown.Any(p => (p.AuthorName + ": " + p.Text).StartsWith(w, StringComparison.Ordinal)), "the feed shows \"" + w + "\":\n" + feed);
            AssertEqual("**Work: Refuse empty input**", shown[0].Text, "the first post names the work, not the first thing said about it");
            AssertFalse(shown.Any(p => p.Text.StartsWith(Passed, StringComparison.Ordinal) && p.ThreadId == shown[1].ThreadId), "the closed finding says it already:\n" + feed);
            AssertTrue(shown.Count > 1 && shown.Skip(1).All(p => p.ThreadId != null && p.ThreadId == shown[1].ThreadId), "one thread for the work:\n" + feed);
        }

        private async Task CleanAsync(ArmadaClient c, E2EServerFixture fx)
        {
            await LiveServerSetup.CreateCaptainAsync(c, "clean-a").ConfigureAwait(false);
            await LiveServerSetup.CreateCaptainAsync(c, "clean-b").ConfigureAwait(false);
            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(c, "clean", LandingModeEnum.LocalMerge).ConfigureAwait(false);
            Pipeline pipeline = (await c.Pipelines.CreateAsync(new Pipeline
            {
                Name = "Clean" + ClientContract.Suffix(), JudgeStrength = JudgeStrengthPolicyEnum.Off,
                Stages = new List<PipelineStage> { new PipelineStage { EmployeeName = "Worker", Order = 1 }, new PipelineStage { EmployeeName = "Judge", Order = 2 } }
            }).ConfigureAwait(false))!;
            ScriptedChatConnector chat = await TeamFeedAsync(fx, CleanChannel).ConfigureAwait(false);
            VoyageCreateRequest create = new VoyageCreateRequest { Title = "Clean", VesselId = setup.Vessel.Id, Pipeline = pipeline.Name };
            create.Missions.Add(new DispatchRequest { VesselId = setup.Vessel.Id, Title = CleanMarker, Description = CleanMarker + "." });
            Voyage voyage = (await c.Voyages.CreateAsync(create).ConfigureAwait(false))!;
            Voyage? now = null;
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                now = await c.Voyages.GetAsync(voyage.Id).ConfigureAwait(false);
                return now != null && (now.Status == VoyageStatusEnum.Complete || now.Status == VoyageStatusEnum.Failed || now.Status == VoyageStatusEnum.Cancelled);
            }, LiveTimeoutMs).ConfigureAwait(false);
            AssertEqual(VoyageStatusEnum.Complete, now?.Status, String.Join("; ", _Behavior.Errors));
            AssertEqual(0, (await c.Findings.EnumerateAsync(new FindingEnumerateRequest { VoyageId = voyage.Id }).ConfigureAwait(false))!.Objects.Count, "nothing to fix");

            List<ChatOutgoing> Shown() => chat.Sent.Where(p => p.ChannelId == CleanChannel).ToList();
            await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(Shown().Any(p => p.Text.StartsWith(Passed, StringComparison.Ordinal))), 30000).ConfigureAwait(false);
            List<ChatOutgoing> shown = Shown();
            string feed = String.Join("\n", shown.Select(p => p.AuthorName + ": " + p.Text + " [" + p.ThreadId + "]"));
            AssertEqual(2, shown.Count, feed);
            AssertEqual("**Work: " + CleanMarker + "**", shown[0].Text, feed);
            AssertEqual("Code Reviewer: " + Passed + " nothing to fix in the work of Software Engineer.", shown[1].AuthorName + ": " + shown[1].Text, feed);
            AssertNotNull(shown[1].ThreadId, "in the thread of the work");
        }

        // A TeamFeed channel of the team that holds the Worker and the Judge, on the fixture's scripted service: nothing leaves this machine.
        private static async Task<ScriptedChatConnector> TeamFeedAsync(E2EServerFixture fx, string channel = TeamChannel)
        {
            ChatComponents chat = fx.Server.Components.Chat;
            fx.Chat.Channels[channel] = new ChatChannel { Id = channel, Name = "team", AppIsIn = true };
            AuthContext admin = AuthorityFixture.AsPerson(AuthContext.Authenticated(Constants.DefaultTenantId, Constants.DefaultUserId, true, true, "Session"));
            Employee worker = (await fx.Server.Database!.Employees.ReadByNameAsync(Constants.DefaultTenantId, "Software Engineer").ConfigureAwait(false))!;
            // One workspace holds one connection: a second case links another channel of the same one.
            ChatConnection connection = (await fx.Server.Database.ChatConnections.EnumerateEnabledAsync().ConfigureAwait(false)).FirstOrDefault(cc => cc.Name.StartsWith("findings-feed", StringComparison.Ordinal))
                ?? await chat.Connections.CreateAsync(admin, new ChatConnectionRequest { Name = "findings-feed" + ClientContract.Suffix(), Provider = ChatProviderEnum.Slack, BotToken = "xoxb-scripted-findings", AppToken = "xapp-scripted-findings" }).ConfigureAwait(false);
            await chat.Links.CreateAsync(admin, new ChatLinkRequest { ConnectionId = connection.Id, ChannelId = channel, Kind = ChatLinkKindEnum.TeamFeed, Employee = worker.ParentEmployeeId ?? worker.Id }).ConfigureAwait(false);
            return fx.Chat;
        }

        private static async Task<Finding> SeedAsync(DatabaseDriver db, string tenantId, string userId, FindingSubjectKindEnum kind)
        {
            Finding finding = new Finding { TenantId = tenantId, SubjectKind = kind, Scenario = "Empty input is accepted.", AuthorUserId = userId, AuthorEmployeeName = "Judge", AddresseeUserId = userId };
            await db.Findings.CreateAsync(finding, new FindingEvent { Act = FindingActEnum.Filed, Text = finding.Scenario }).ConfigureAwait(false);
            return finding;
        }

        private static async Task SurfaceAsync(ArmadaClient admin, E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "fnd-a").ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "fnd-b").ConfigureAwait(false);
            using ArmadaClient mine = new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = owner.BearerToken });
            using ArmadaClient other = new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = stranger.BearerToken });
            Finding finding = await SeedAsync(fx.Server.Database!, owner.TenantId, owner.UserId, FindingSubjectKindEnum.Change).ConfigureAwait(false);

            AssertEqual(finding.Id, (await mine.Findings.EnumerateAsync(new FindingEnumerateRequest { Status = "Open" }).ConfigureAwait(false))!.Objects.Single().Id);
            AssertEqual(0, (await other.Findings.EnumerateAsync().ConfigureAwait(false))!.Objects.Count);
            await ExpectAsync(404, () => other.Findings.GetAsync(finding.Id)).ConfigureAwait(false);
            await ExpectAsync(404, () => other.Findings.DisposeAsync(finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed, CommitHash = "1234567" })).ConfigureAwait(false);
            await ExpectAsync(400, () => mine.Findings.DisposeAsync(finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed })).ConfigureAwait(false);
            await ExpectAsync(409, () => mine.Findings.VerifyAsync(finding.Id)).ConfigureAwait(false);
            await ExpectAsync(400, () => mine.Findings.EnumerateAsync(new FindingEnumerateRequest { Status = "Lost" })).ConfigureAwait(false);

            using WebSocketTestClient ws = await WebSocketTestClient.ConnectAsync(fx.RestPort, null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + owner.BearerToken }).ConfigureAwait(false);
            // The hub adds a socket just after the handshake, so a change made before its first reply may miss it.
            AssertContains("Open", await CommandAsync(ws, "get_finding", finding.Id, null).ConfigureAwait(false));
            AssertEqual(FindingStateEnum.Answered, (await mine.Findings.DisposeAsync(finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed, CommitHash = "1234567" }).ConfigureAwait(false))!.State);
            AssertNotNull(await ws.WaitForAsync(m => m.Contains(FindingChange.EventType, StringComparison.Ordinal) && m.Contains(finding.Id, StringComparison.Ordinal)).ConfigureAwait(false), "the change is broadcast to its tenant");
            AssertContains("Reopened", await CommandAsync(ws, "reopen_finding", finding.Id, new { Evidence = "Whitespace still passes." }).ConfigureAwait(false));
            AssertContains("Answered", await CommandAsync(ws, "dispose_finding", finding.Id, new { Disposition = "Rejected", Reason = "AC-2 allows it." }).ConfigureAwait(false));
            AssertContains("Closed", await CommandAsync(ws, "verify_finding", finding.Id, new { Evidence = "Agreed." }).ConfigureAwait(false));
            string read = await CommandAsync(ws, "get_finding", finding.Id, null).ConfigureAwait(false);
            AssertContains("AC-2 allows it.", read);
            AssertEqual(5, (await mine.Findings.GetAsync(finding.Id).ConfigureAwait(false))!.Events.Count);
        }

        private static async Task<string> CommandAsync(WebSocketTestClient ws, string action, string id, object? data)
        {
            int before = ws.Received().Count;
            await ws.SendAsync(new { Route = "command", action = action, id = id, data = data }).ConfigureAwait(false);
            string reply = await ws.WaitForAfterAsync(before, m => m.Contains("\"" + action + "\"", StringComparison.Ordinal) && m.Contains("command.", StringComparison.Ordinal)).ConfigureAwait(false) ?? throw new AssertionException("no reply to " + action);
            AssertFalse(reply.Contains("command.error", StringComparison.Ordinal), reply);
            return reply;
        }

        private static async Task McpAsync()
        {
            using SecurityTestServer fx = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
            await fx.StartAsync().ConfigureAwait(false);
            using HttpClient rest = fx.CreateRestClient(true);
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(rest, "fnd-mcp").ConfigureAwait(false);
            using HttpClient mcp = fx.CreateMcpClient(false);
            mcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", owner.BearerToken);
            Finding finding = await SeedAsync(fx.Server.Database!, owner.TenantId, owner.UserId, FindingSubjectKindEnum.Specification).ConfigureAwait(false);
            AssertContains(finding.Id, await CallAsync(mcp, "enumerate", new { entityType = "findings", status = "Open" }).ConfigureAwait(false));
            AssertContains("reason", await CallAsync(mcp, "dispose_finding", new { findingId = finding.Id, disposition = "Rejected" }).ConfigureAwait(false));
            AssertContains("Answered", await CallAsync(mcp, "dispose_finding", new { findingId = finding.Id, disposition = "Rejected", reason = "It says so in AC-2." }).ConfigureAwait(false));
            AssertContains("Disputed", await CallAsync(mcp, "verify_finding", new { findingId = finding.Id, result = "Reopened", evidence = "AC-2 is about names." }).ConfigureAwait(false));
            AssertContains("NotFound", await CallAsync(mcp, "verify_finding", new { findingId = "fnd_missing", result = "Verified" }).ConfigureAwait(false));
            AssertContains("employee", await CallAsync(mcp, "file_finding", new { subjectKind = "Report", scenario = "x" }).ConfigureAwait(false));
            AssertContains("RunsOnly", await CallAsync(mcp, PlanAmendmentService.ToolName, new { findingId = finding.Id, reason = "x", changes = new[] { new { slice = 1, title = "x" } } }).ConfigureAwait(false));
        }

        private static async Task<string> CallAsync(HttpClient mcp, string tool, object arguments)
        {
            return (await McpTestCalls.CallToolAsync(mcp, tool, arguments).ConfigureAwait(false)).Replace("\\u0022", "\"").Replace("\\\"", "\"");
        }

        private static async Task ExpectAsync(int status, Func<Task> call)
        {
            try
            {
                await call().ConfigureAwait(false);
            }
            catch (ArmadaApiException ex)
            {
                AssertEqual(status, ex.StatusCode, ex.Method + " " + ex.Path + ": " + ex.Message);
                return;
            }

            throw new AssertionException("expected HTTP " + status);
        }
    }
}
