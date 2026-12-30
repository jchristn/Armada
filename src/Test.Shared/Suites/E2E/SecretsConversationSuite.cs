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
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A person asks an executive to use a secret, in a whole Admiral: the process of the turn calls get_secret over MCP and gets the
    /// value as it is, and then repeats it in every way a harness reports. Nothing the Admiral stores, sends or logs shows it.
    /// </summary>
    public sealed class SecretsConversationSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.SecretsConversation";
        private const int TimeoutMs = 90000;

        // Calls the tools a harness would call, keeps the answers outside the data directory, and prints what the test wrote.
        private const string Script = @"cat > '{proof}.prompt'
env | grep -c 'CANARY_KEY' > '{proof}.env'
session=$(curl -s -D - -o /dev/null -H ""X-Token: $ARMADA_MCP_TOKEN"" -H 'Content-Type: application/json' -H 'Accept: application/json, text/event-stream' -d '{""jsonrpc"":""2.0"",""id"":0,""method"":""initialize"",""params"":{""protocolVersion"":""2025-03-26"",""capabilities"":{},""clientInfo"":{""name"":""test"",""version"":""1""}}}' 'http://127.0.0.1:{port}/mcp' | tr -d '\r' | grep -i '^mcp-session-id:' | cut -d' ' -f2)
call() { curl -sS -H ""Mcp-Session-Id: $session"" -H ""X-Token: $ARMADA_MCP_TOKEN"" -H 'Content-Type: application/json' -H 'Accept: application/json, text/event-stream' -d ""$2"" 'http://127.0.0.1:{port}/mcp' > '{proof}.'""$1"" 2>&1; }
call direct '{""jsonrpc"":""2.0"",""id"":1,""method"":""tools/call"",""params"":{""name"":""get_secret"",""arguments"":{""secret"":""canary-key"",""reason"":""the person asked""}}}'
call through '{""jsonrpc"":""2.0"",""id"":2,""method"":""tools/call"",""params"":{""name"":""call_read_tool"",""arguments"":{""name"":""get_secret"",""arguments"":{""secret"":""canary-key""}}}}'
call refused '{""jsonrpc"":""2.0"",""id"":3,""method"":""tools/call"",""params"":{""name"":""get_secret"",""arguments"":{""secret"":""payroll-key""}}}'
call found '{""jsonrpc"":""2.0"",""id"":4,""method"":""tools/call"",""params"":{""name"":""find_tools"",""arguments"":{""query"":""use a secret password""}}}'
cat '{proof}.said'
";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "A secret in a conversation", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, SuiteId + ".executive_uses_a_secret", "An executive gets a granted secret when a person asks, the use is recorded, and messages, tool calls, broadcasts and files show the mark", WholeAsync,
                    tags: new List<string> { TestTags.Positive, TestTags.EndToEnd })
            });
        }

        private static async Task WholeAsync(CancellationToken token)
        {
            if (OperatingSystem.IsWindows()) return;
            string data = TestTemp.NewDirectory("secrets-conversation");
            using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(data, new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(data, "armada.db") }, settings => settings.RequestHistoryEnabled = true).ConfigureAwait(false);
            using ArmadaClient client = new ArmadaClient(new ArmadaClientOptions(server.BaseUrl) { Token = server.Admin.Session, Elevation = server.Admin.Elevation });
            // Characters that JSON escapes, so that a mangled value is noticed.
            string canary = SecretGrantFixture.Canary() + "&<'\"\\>";
            string root = TestTemp.NewDirectory("conversation");
            string proof = Path.Combine(root, "proof");
            string script = Path.Combine(root, "captain.sh");
            await File.WriteAllTextAsync(script, Script.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("{proof}", proof, StringComparison.Ordinal).Replace("{port}", server.Settings.McpPort.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal), token).ConfigureAwait(false);
            await File.WriteAllTextAsync(proof + ".said", Said(canary), token).ConfigureAwait(false);
            LoggingModule logging = LocalLogging.Create();
            server.Server!.RuntimeFactory.Override(AgentRuntimeEnum.ClaudeCode, () => new TestAgentRuntime(logging) { CommandOverride = "/bin/sh", ArgsOverride = new List<string> { script }, PromptOnStdin = true });

            Captain captain = await LiveServerSetup.CreateCaptainAsync(client, "canary").ConfigureAwait(false);
            await client.Secrets.CreateAsync("canary-key", canary, token: token).ConfigureAwait(false);
            await client.Secrets.CreateAsync("payroll-key", SecretGrantFixture.Canary(), token: token).ConfigureAwait(false);
            Conversation thread = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "Canary", CaptainId = captain.Id }, token).ConfigureAwait(false))!;
            SecretGrantRequest request = new SecretGrantRequest { Secret = "canary-key", Employee = thread.EmployeeId, VariableName = "CANARY_KEY" };
            request.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Vessel, SecretGrantScope.Any));
            SecretGrant grant = (await client.SecretGrants.GrantAsync(request, token).ConfigureAwait(false))!;

            using WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(server.Settings.AdmiralPort, server.Admin.Session).ConfigureAwait(false);
            await client.Conversations.SendMessageAsync(thread.Id, "Use the canary key.").ConfigureAwait(false);
            ConversationMessage? reply = null;
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                ConversationMessagePage page = await server.Server!.Components.Database.ConversationMessages.EnumerateAsync(Constants.DefaultTenantId, thread.Id, null, 50, token).ConfigureAwait(false);
                reply = page.Messages.FirstOrDefault(m => m.Role == ConversationMessageRoleEnum.Assistant && !String.IsNullOrEmpty(m.ContentText));
                return reply != null;
            }, TimeoutMs).ConfigureAwait(false);
            AssertNotNull(reply, "the executive answered");
            AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => String.IsNullOrEmpty((await client.Conversations.GetAsync(thread.Id, token).ConfigureAwait(false))!.Conversation.ActiveTurnId), 20000).ConfigureAwait(false), "the turn is over");

            foreach (string way in new[] { "direct", "through" })
                AssertContains(canary, await AnswerAsync(proof, way, token).ConfigureAwait(false), "the model has the value as it is, " + way);
            AssertContains("An admin grants it to you in the vault", await AnswerAsync(proof, "refused", token).ConfigureAwait(false), "a secret nobody granted");
            AssertContains("get_secret", await AnswerAsync(proof, "found", token).ConfigureAwait(false), "a search finds the tool");
            AssertContains("To use a vault secret, call get_secret", await File.ReadAllTextAsync(proof + ".prompt", token).ConfigureAwait(false), "the prompt names it");
            AssertEqual("0", (await File.ReadAllTextAsync(proof + ".env", token).ConfigureAwait(false)).Trim(), "the environment holds no granted secret");

            AssertEqual("The key is [REDACTED]. Done.", reply!.ContentText);
            List<ConversationToolCall> calls = await server.Server!.Components.Database.ConversationToolCalls.EnumerateByMessagesAsync(Constants.DefaultTenantId, thread.Id, new List<string> { reply.Id }, token).ConfigureAwait(false);
            ConversationToolCall call = calls.Single(c => c.CallId == "call_1");
            AssertContains("[REDACTED]", call.ResultText ?? "", "the stored tool result");

            List<SecretUse> uses = (await client.SecretGrants.ListUsesAsync(token).ConfigureAwait(false))!.Objects;
            AssertEqual(2, uses.Count, "two fetches");
            AssertTrue(uses.All(u => u.RunKind == SecretRunKindEnum.Turn && u.RunId == thread.Id && u.EmployeeId == thread.EmployeeId && u.GrantId == grant.Id && u.LineageId != null), "each names the conversation, the employee and the lineage: " + JsonHelper.Serialize(uses));
            AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => (await client.SecretGrants.ListUsesAsync(token).ConfigureAwait(false))!.Objects.All(u => u.EndedUtc.HasValue), 20000).ConfigureAwait(false), "they end with the turn");

            List<string> frames = socket.Received();
            AssertTrue(frames.Any(f => f.Contains("conversation.", StringComparison.Ordinal) && f.Contains("[REDACTED]", StringComparison.Ordinal)), "the live stream shows the mark");
            string streamed = String.Concat(frames.Where(f => f.Contains("chunk", StringComparison.Ordinal)));
            AssertTrue(streamed.Length > 0, "the reply was streamed");
            string shown = JsonHelper.Serialize(new object[] { reply, calls, uses, grant }) + String.Join("\n", frames) + await server.Client.GetStringAsync("/api/v1/events", token).ConfigureAwait(false);
            server.Stop();
            string unique = canary.Substring(0, 39);
            List<string> forms = new List<string> { unique, unique.Substring(7), Convert.ToBase64String(Encoding.UTF8.GetBytes(canary)).TrimEnd('=') };
            foreach (string form in forms) AssertFalse(shown.Contains(form, StringComparison.Ordinal), "an answer or a broadcast shows " + form);
            // The halves of the value travelled in two deltas.
            AssertFalse(streamed.Contains(canary.Substring(0, 20), StringComparison.Ordinal), "the first half was held back");
            foreach (string file in Directory.GetFiles(server.Settings.DataDirectory, "*", SearchOption.AllDirectories))
            {
                string text = Encoding.Latin1.GetString(await File.ReadAllBytesAsync(file, token).ConfigureAwait(false));
                foreach (string form in forms) AssertFalse(text.Contains(form, StringComparison.Ordinal), file + " holds " + form);
            }
        }

        // What Claude Code prints: the call, its answer, the reply in deltas that cut the value in two, and the result.
        private static string Said(string canary)
        {
            string answer = ("Secret canary-key. The value is everything after this line:\n" + canary);
            object[] lines = new object[]
            {
                new { type = "assistant", message = new { role = "assistant", content = new[] { new { type = "tool_use", id = "call_1", name = "mcp__armada__get_secret", input = new { secret = "canary-key" } } } } },
                new { type = "user", message = new { role = "user", content = new[] { new { type = "tool_result", tool_use_id = "call_1", content = answer } } } },
                Delta("The key is " + canary.Substring(0, 20)),
                Delta(canary.Substring(20) + ". Done."),
                new { type = "result", subtype = "success", is_error = false, result = "The key is " + canary + ". Done." }
            };
            return String.Join("\n", lines.Select(l => JsonSerializer.Serialize(l))) + "\n";
        }

        private static object Delta(string text)
        {
            return new { type = "stream_event", @event = new { type = "content_block_delta", index = 0, delta = new { type = "text_delta", text } } };
        }

        // The text of a tool's answer, as the harness hands it to the model.
        private static async Task<string> AnswerAsync(string proof, string way, CancellationToken token)
        {
            string raw = await File.ReadAllTextAsync(proof + "." + way, token).ConfigureAwait(false);
            string json = raw.Split('\n').Select(l => l.StartsWith("data:", StringComparison.Ordinal) ? l.Substring(5) : l).FirstOrDefault(l => l.TrimStart().StartsWith("{", StringComparison.Ordinal)) ?? "";
            AssertTrue(json.Length > 0, way + " answered: " + raw);
            string? text = System.Text.Json.Nodes.JsonNode.Parse(json)?["result"]?["content"]?[0]?["text"]?.GetValue<string>();
            AssertNotNull(text, way + " has a text: " + raw);
            return text!;
        }
    }
}
