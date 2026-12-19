namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Armada.Runtimes.Mcp;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A secret that opens nothing goes through a whole Admiral (AG-8.4 to AG-8.7): a real process receives it and prints it in every
    /// form, and then no file, answer or broadcast of the Admiral contains it.
    /// </summary>
    public sealed class SecretsCanarySuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.SecretsCanary";
        private const int TimeoutMs = 120000;

        // Prints the variable whole, in two writes, on standard error, and encoded, then records what it had outside the data directory.
        private const string Script = @"printf '[%s][%s]\n' ""$CANARY_KEY"" ""$(cat ""$CANARY_FILE"" 2>/dev/null)"" >> '{proof}'
[ -n ""$CANARY_FILE"" ] && printf '%s\n' ""$CANARY_FILE"" > '{proof}.path'
if [ -n ""$CANARY_KEY"" ]; then
echo ""plain $CANARY_KEY""
printf '%s' ""$CANARY_KEY"" | cut -c1-20 | tr -d '\n'; sleep 1; printf '%s' ""$CANARY_KEY"" | cut -c21-
echo ""$CANARY_KEY"" 1>&2
printf '%s' ""$CANARY_KEY"" | base64
printf 'json {""key"":""%s""}\n' ""$(printf '%s' ""$CANARY_KEY"" | sed 's,/,\\/,g')""
printf 'url %s\n' ""$(printf '%s' ""$CANARY_KEY"" | sed 's,/,%2F,g;s,+,%2B,g;s,=,%3D,g')""
cat ""$CANARY_FILE""
fi
echo done-marker
echo '[ARMADA:RESULT] COMPLETE'
";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "A secret through a whole Admiral", new List<TestCaseDescriptor>
            {
                Case("mission_turn_and_check", "A mission and a check receive a granted secret, a turn and an overridden check do not, and nothing the Admiral keeps or sends shows it", TestTags.Positive, WholeAsync),
                Case("surfaces", "Grants work over REST, WebSocket and the typed client, an agent's token cannot make one, and no list shows a value", TestTags.Negative, SurfacesAsync)
            });
        }

        private static async Task WholeAsync(InProcessArmadaServer server, ArmadaClient client, CancellationToken token)
        {
            if (OperatingSystem.IsWindows()) return;
            string canary = SecretGrantFixture.Canary();
            string fileLine = SecretGrantFixture.Canary();
            string fileValue = "-----BEGIN TEST KEY-----\n" + fileLine + "\n-----END TEST KEY-----\n";
            string root = TestTemp.NewDirectory("canary");
            string proof = Path.Combine(root, "proof");
            string script = Path.Combine(root, "captain.sh");
            await File.WriteAllTextAsync(script, Script.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("{proof}", proof, StringComparison.Ordinal), token).ConfigureAwait(false);
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            server.Server!.RuntimeFactory.Override(AgentRuntimeEnum.ClaudeCode, () => new TestAgentRuntime(logging) { CommandOverride = "/bin/sh", ArgsOverride = new List<string> { script } });

            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(client, "canary", LandingModeEnum.None).ConfigureAwait(false);
            Captain captain = await LiveServerSetup.CreateCaptainAsync(client, "canary").ConfigureAwait(false);
            Employee worker = (await client.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Canary worker", Duties = new List<DutyEnum> { DutyEnum.Build }, DefaultCaptainId = captain.Id }, token).ConfigureAwait(false))!;
            await client.Secrets.CreateAsync("canary-key", canary, token: token).ConfigureAwait(false);
            await client.Secrets.CreateAsync("canary-file", fileValue, SecretKindEnum.File, token: token).ConfigureAwait(false);
            await client.SecretGrants.GrantAsync(Grant(setup, "canary-key", r => { r.Employee = worker.Id; r.VariableName = "CANARY_KEY"; }), token).ConfigureAwait(false);
            await client.SecretGrants.GrantAsync(Grant(setup, "canary-file", r => { r.Employee = worker.Id; r.VariableName = "CANARY_FILE"; r.DeliveryMode = SecretDeliveryModeEnum.File; }), token).ConfigureAwait(false);
            WorkflowProfile profile = new WorkflowProfile { Name = "canary", BuildCommand = "printf 'check:%s\\n' \"$CHECK_KEY\" >> '" + proof + "'; echo \"built with $CHECK_KEY\"; printf '%s' \"$CHECK_KEY\" | base64" };
            profile.RequiredInputs.Add(new WorkflowInputReference { Provider = WorkflowInputReferenceProviderEnum.VaultSecret, Key = "canary-key" });
            profile = (await client.WorkflowProfiles.CreateAsync(profile, token).ConfigureAwait(false))!;
            await client.SecretGrants.GrantAsync(Grant(setup, "canary-key", r => { r.WorkflowProfileId = profile.Id; r.VariableName = "CHECK_KEY"; }), token).ConfigureAwait(false);

            using WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(server.Settings.AdmiralPort, server.Admin.Session).ConfigureAwait(false);
            StringBuilder answers = new StringBuilder();

            Mission mission = (await client.Missions.CreateAsync(new Mission("Use the key", "Use the key") { VesselId = setup.Vessel.Id, EmployeeId = worker.Id, EmployeeName = worker.Name }, token).ConfigureAwait(false))!;
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                mission = (await client.Missions.GetAsync(mission.Id, token).ConfigureAwait(false))!;
                return mission.CompletedUtc.HasValue || mission.Status == MissionStatusEnum.Complete || mission.Status == MissionStatusEnum.Failed || mission.Status == MissionStatusEnum.WorkProduced;
            }, TimeoutMs).ConfigureAwait(false);
            AssertTrue(File.Exists(proof), "the captain ran: " + mission.Status + " " + mission.FailureReason + " " + mission.AssignmentBlocker?.Summary);
            AssertContains("[" + canary + "][" + fileValue.TrimEnd() + "]", await File.ReadAllTextAsync(proof, token).ConfigureAwait(false), "the process had both");
            string path = (await File.ReadAllTextAsync(proof + ".path", token).ConfigureAwait(false)).Trim();
            AssertFalse(path.StartsWith(setup.WorkingDirectory, StringComparison.Ordinal) || path.StartsWith(server.Settings.DocksDirectory, StringComparison.Ordinal), "the file was outside the workspace: " + path);
            AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(!File.Exists(path)), 20000).ConfigureAwait(false), "the file is gone");
            string log = JsonHelper.Serialize((await client.Missions.GetLogAsync(mission.Id, token: token).ConfigureAwait(false))!);
            AssertContains("[REDACTED]", log, "the log shows the mark");
            AssertContains("done-marker", log, "and the rest");
            answers.Append(log).Append(JsonHelper.Serialize(mission));

            // A turn of the same employee, on the same captain.
            File.Delete(proof);
            Conversation thread = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "Canary", CaptainId = captain.Id }, token).ConfigureAwait(false))!;
            await client.Conversations.SendMessageAsync(thread.Id, "Print the key").ConfigureAwait(false);
            AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(File.Exists(proof)), TimeoutMs).ConfigureAwait(false), "the turn ran");
            AssertEqual("[][]", (await File.ReadAllTextAsync(proof, token).ConfigureAwait(false)).Trim(), "a turn has no secret");
            File.Delete(proof);

            // The check a person starts, the same one with a command of their own, and its retry.
            CheckRun check = (await client.CheckRuns.RunAsync(new CheckRunRequest { VesselId = setup.Vessel.Id, WorkflowProfileId = profile.Id, Type = CheckRunTypeEnum.Build }, token).ConfigureAwait(false))!;
            AssertEqual("check:" + canary, (await File.ReadAllTextAsync(proof, token).ConfigureAwait(false)).Trim(), "the check had it: " + check.Summary);
            AssertContains("built with [REDACTED]", check.Output ?? "", "its output does not show it");
            File.Delete(proof);
            CheckRun overridden = (await client.CheckRuns.RunAsync(new CheckRunRequest { VesselId = setup.Vessel.Id, WorkflowProfileId = profile.Id, Type = CheckRunTypeEnum.Build, CommandOverride = profile.BuildCommand }, token).ConfigureAwait(false))!;
            AssertEqual("check:", (await File.ReadAllTextAsync(proof, token).ConfigureAwait(false)).Trim(), "a command of the caller's has none");
            File.Delete(proof);
            CheckRun retried = (await client.CheckRuns.RetryAsync(check.Id, token).ConfigureAwait(false))!;
            AssertEqual("check:" + canary, (await File.ReadAllTextAsync(proof, token).ConfigureAwait(false)).Trim(), "a retry runs the profile's command");
            answers.Append(JsonHelper.Serialize(new[] { check, overridden, retried }));

            // An agent that repeats the value in a tool call.
            using (McpToolClient mcp = new McpToolClient("http://127.0.0.1:" + server.Settings.McpPort + "/mcp", null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + server.AdminToken }))
            {
                await mcp.InitializeAsync(token).ConfigureAwait(false);
                Armada.Runtimes.Mcp.McpToolCallResult memory = await mcp.CallToolResultAsync("create_memory", JsonHelper.Serialize(new { content = "The key is " + canary, topic = "canary", key = "canary" }), token).ConfigureAwait(false);
                string remembered = McpToolClient.RenderResultText(memory);
                AssertContains("[REDACTED]", remembered, "the memory holds the mark");
                answers.Append(remembered);
            }

            // A comment that repeats the value the mission received, posted by this running Admiral to a GitHub that is not there.
            StubHttpHandler gitHub = (StubHttpHandler)server.Server!.GitHubHttpHandler!;
            gitHub.Json("GET", PublishingFixture.Repo + "/issues/4", "{\"number\":4}");
            gitHub.Json("POST", PublishingFixture.Repo + "/issues/4/comments", "{\"id\":9,\"html_url\":\"https://github.example/4#c9\"}", System.Net.HttpStatusCode.Created);
            Vessel outside = (await client.Vessels.CreateAsync(new Vessel("canary-outward", "https://github.com/Acme/Widgets.git"), token).ConfigureAwait(false))!;
            OutwardPost post = (await client.Releases.PostOutwardAsync(new OutwardPostRequest
            {
                Kind = OutwardPostKindEnum.IssueComment, VesselId = outside.Id, Target = "4",
                Text = "Plain " + canary + ", encoded " + Encode(canary) + ", in a link https://example.invalid/?k=" + Uri.EscapeDataString(canary) + ", from the file " + fileLine + "."
            }, token).ConfigureAwait(false))!;
            AssertEqual("Posted True", post.State + " " + post.Redacted, post.Message);
            string posted = gitHub.Last("POST", PublishingFixture.Repo + "/issues/4/comments").Body;
            AssertContains("Plain [", posted, "the mark is where the value was");
            answers.Append(JsonHelper.Serialize(post));
            foreach (StubRequest sent in gitHub.Log) answers.Append(sent.Path).Append(sent.Body);

            EnumerationResult<SecretUse> uses = (await client.SecretGrants.ListUsesAsync(token).ConfigureAwait(false))!;
            AssertEqual(2, uses.Objects.Count(u => u.RunId == mission.Id && u.EndedUtc.HasValue), "the mission's two, ended");
            AssertEqual(2, uses.Objects.Count(u => u.VariableName == "CHECK_KEY"), "the check and its retry");
            answers.Append(JsonHelper.Serialize(uses)).Append(JsonHelper.Serialize((await client.SecretGrants.ListAsync(token).ConfigureAwait(false))!));
            answers.Append(await server.Client.GetStringAsync("/api/v1/events", token).ConfigureAwait(false));
            List<string> frames = socket.Received();
            AssertTrue(frames.Any(f => f.Contains(mission.Id, StringComparison.Ordinal)), "the socket heard of the mission");

            await Task.Delay(1000, token).ConfigureAwait(false);
            server.Stop();
            List<string> forms = new List<string> { canary, fileLine, Encode(canary), Encode(fileLine), Encode(fileValue), Uri.EscapeDataString(canary), canary.Replace("/", "\\/", StringComparison.Ordinal) };
            forms.Add(JsonSerializer.Serialize(canary).Trim('"'));
            foreach (string form in forms)
            {
                AssertFalse(answers.ToString().Contains(form, StringComparison.Ordinal), "an answer shows " + form);
                AssertFalse(frames.Any(f => f.Contains(form, StringComparison.Ordinal)), "a broadcast shows " + form);
            }

            int searched = 0;
            foreach (string file in Directory.GetFiles(server.Settings.DataDirectory, "*", SearchOption.AllDirectories))
            {
                string text = Encoding.Latin1.GetString(await File.ReadAllBytesAsync(file, token).ConfigureAwait(false));
                searched++;
                foreach (string form in forms) AssertFalse(text.Contains(form, StringComparison.Ordinal), file + " holds " + form);
            }

            AssertTrue(searched > 2, "files were searched");
        }

        private static async Task SurfacesAsync(InProcessArmadaServer server, ArmadaClient client, CancellationToken token)
        {
            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(client, "canary", LandingModeEnum.None).ConfigureAwait(false);
            string canary = SecretGrantFixture.Canary();
            await client.Secrets.CreateAsync("surface-key", canary, token: token).ConfigureAwait(false);
            Employee worker = (await client.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Surface worker", Duties = new List<DutyEnum> { DutyEnum.Build } }, token).ConfigureAwait(false))!;
            SecretGrantRequest request = Grant(setup, "surface-key", r => { r.Employee = worker.Id; r.VariableName = "CANARY_KEY"; });

            SecretGrantPreview preview = (await client.SecretGrants.PreviewAsync(request, token).ConfigureAwait(false))!;
            AssertNull(preview.Refusal);
            AssertNotNull(preview.Containment, "it states how well the value is kept apart");
            using (ArmadaClient agent = new ArmadaClient(new ArmadaClientOptions(server.BaseUrl) { BearerToken = server.AdminToken }))
                await AssertThrowsAsync<ArmadaApiException>(() => agent.SecretGrants.GrantAsync(request, token), "a token makes no grant").ConfigureAwait(false);
            SecretGrant grant = (await client.SecretGrants.GrantAsync(request, token).ConfigureAwait(false))!;
            AssertNotNull(grant.Containment);
            string listed = JsonHelper.Serialize((await client.SecretGrants.ListAsync(token).ConfigureAwait(false))!);
            AssertContains(grant.Id, listed);

            using (McpToolClient mcp = new McpToolClient("http://127.0.0.1:" + server.Settings.McpPort + "/mcp", null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + server.AdminToken }))
            {
                await mcp.InitializeAsync(token).ConfigureAwait(false);
                string args = JsonHelper.Serialize(new { secret = "surface-key", employeeId = worker.Id, variableName = "OTHER_KEY", scopes = new[] { new { kind = "Vessel", value = setup.Vessel.Id } } });
                Armada.Runtimes.Mcp.McpToolCallResult refused = await mcp.CallToolResultAsync("grant_secret", args, token).ConfigureAwait(false);
                AssertTrue(refused.IsError || McpToolClient.RenderResultText(refused).Contains("rror", StringComparison.Ordinal), "a tool makes no first grant: " + McpToolClient.RenderResultText(refused));
                foreach (string entity in new[] { "secret_grants", "secret_uses" })
                {
                    string answer = await mcp.CallToolAsync("enumerate", JsonHelper.Serialize(new { entityType = entity, maxResults = 10 }), token).ConfigureAwait(false);
                    if (entity == "secret_grants") AssertContains(grant.Id, answer, entity);
                    listed += answer;
                }
            }

            using (WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(server.Settings.AdmiralPort, server.Admin.Session).ConfigureAwait(false))
            {
                CommandReplyFrame revoked = await CommandReplyFrame.CallAsync(socket, "revoke_secret_grant", new Dictionary<string, object> { ["id"] = grant.Id, ["elevation"] = server.Admin.Elevation }).ConfigureAwait(false);
                AssertEqual("command.result", revoked.Type, revoked.Error ?? "");
                CommandReplyFrame all = await CommandReplyFrame.CallAsync(socket, "list_secret_grants", new Dictionary<string, object> { ["data"] = new { IncludeRevoked = true }, ["elevation"] = server.Admin.Elevation }).ConfigureAwait(false);
                AssertContains(grant.Id, all.Data?.ToJsonString() ?? "", all.Error ?? "");
                listed += all.Data?.ToJsonString();
            }

            AssertEqual(SecretGrantStateEnum.Revoked, (await client.SecretGrants.GetAsync(grant.Id, token).ConfigureAwait(false))!.State);
            AssertFalse(listed.Contains(canary, StringComparison.Ordinal), "a name and never a value");
        }

        private static SecretGrantRequest Grant(VesselSetup setup, string secret, Action<SecretGrantRequest> change)
        {
            SecretGrantRequest request = new SecretGrantRequest { Secret = secret };
            request.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Vessel, setup.Vessel.Id));
            change(request);
            return request;
        }

        private static string Encode(string value)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(value)).TrimEnd('=');
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<InProcessArmadaServer, ArmadaClient, CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + caseId, displayName, async token =>
            {
                string data = TestTemp.NewDirectory("secrets-canary");
                DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(data, "armada.db") };
                using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(data, database, settings => { settings.RequestHistoryEnabled = true; settings.GitHubToken = PublishingFixture.Canary; }).ConfigureAwait(false);
                using ArmadaClient client = new ArmadaClient(new ArmadaClientOptions(server.BaseUrl) { Token = server.Admin.Session, Elevation = server.Admin.Elevation });
                await body(server, client, token).ConfigureAwait(false);
            }, tags: new List<string> { tag, TestTags.EndToEnd });
        }
    }
}
