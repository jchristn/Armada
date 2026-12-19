namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.BlackBox;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Hosting;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Secrets;
    using Armada.Runtimes;
    using Armada.Server;
    using Armada.Server.Mcp;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Values delivered to a run are removed by exact match from everything Armada keeps or sends (AG-8.7): the value, each of its
    /// lines, the encoded forms, and a value that arrives in pieces.
    /// </summary>
    public sealed class RedactionByValueSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.RedactionByValue";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Redaction by value", new List<TestCaseDescriptor>
            {
                Case("encoded_forms", "The value is found as it is, in base64 at every alignment, URL-encoded, JSON-escaped once and twice, in HTML and in hex", TestTags.Positive, EncodedAsync),
                Case("multi_line", "Each line of a key is found alone, with either line end, and the lines every key has stay", TestTags.Positive, LinesAsync),
                Case("across_pieces", "A value cut at any place between two pieces of output never shows, and what is not secret arrives whole", TestTags.Positive, PiecesAsync),
                Case("short_values", "A value shorter than eight characters is refused as a secret", TestTags.Negative, ShortAsync),
                Case("kept_after_the_run", "The values of a run are removed for a day after it ended, and restored after a restart", TestTags.Positive, KeptAsync),
                Case("stored_text", "Events, signals, memories, messages, tasks, missions and artifacts are stored without it", TestTags.Positive, StoredAsync),
                Case("text_by_tenant", "A text written outside a run's output loses the value of every granted secret of the tenant, also one handed out long ago", TestTags.Positive, TextAsync),
                Case("what_leaves", "Tool arguments, black box text, spans and what a Harbor sends carry none", TestTags.Positive, LeavesAsync),
                Case("harbor_run", "A run on a Harbor receives the value, and its output and the Harbor's own log of it do not show it", TestTags.Process, HarborRunAsync),
                Case("harbor_relay", "A value that only a Harbor holds is taken out of the run's calls to Armada on that computer, however it is escaped, and the run's own token works only there", TestTags.Negative, HarborRelayAsync),
                Case("harbor_relay_in_a_run", "A run with secrets on a Harbor is given the relay's address and token, and the relay ends with it", TestTags.Process, HarborRelayRunAsync)
            });
        }

        private static Task EncodedAsync()
        {
            string value = SecretGrantFixture.Canary() + "\"q\\ \u00e9&<z";
            Register(value);
            byte[] bytes = Encoding.UTF8.GetBytes(value);
            List<string> forms = new List<string>
            {
                value, Convert.ToBase64String(bytes), Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_'), Uri.EscapeDataString(value), WebUtility.UrlEncode(value), WebUtility.HtmlEncode(value),
                JsonSerializer.Serialize(value), value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal).Replace("/", "\\/", StringComparison.Ordinal), JsonSerializer.Serialize(JsonSerializer.Serialize(value)), JsonHelper.Serialize(new { text = value }), Convert.ToHexString(bytes), Convert.ToHexString(bytes).ToLowerInvariant()
            };
            foreach (string form in forms)
            {
                string clean = DeliveredSecrets.Redact("before " + form + " after", out bool redacted);
                AssertTrue(redacted, form);
                AssertFalse(clean.Contains(form.Trim('"'), StringComparison.Ordinal), clean);
                AssertStartsWith("before ", clean);
            }

            string own = RunTokenService.ValuePrefix + new string('a', 64);
            AssertEqual("ARMADA_MCP_TOKEN=armada_rt_[REDACTED] end", DeliveredSecrets.Redact("ARMADA_MCP_TOKEN=" + own + " end"), "a run that prints its environment does not show its own token");

            for (int before = 0; before < 6; before++)
            {
                string inside = Convert.ToBase64String(Encoding.UTF8.GetBytes(new string('u', before) + value + ":tail"));
                AssertTrue(DeliveredSecrets.Redact(inside) != inside, "base64 of text that holds it, at " + before);
            }

            AssertEqual("nothing to see", DeliveredSecrets.Redact("nothing to see"));
            AssertContains("[REDACTED]", SecretRedactor.Redact("x " + value), "the pattern redactor applies it first");
            return Task.CompletedTask;
        }

        private static Task LinesAsync()
        {
            string first = SecretGrantFixture.Canary();
            string second = SecretGrantFixture.Canary();
            string key = "-----BEGIN TEST KEY-----\n" + first + "\n" + second + "\n-----END TEST KEY-----\n";
            Register(key);
            foreach (string text in new[] { first, second, key, key.Replace("\n", "\r\n", StringComparison.Ordinal), JsonSerializer.Serialize(key), Convert.ToBase64String(Encoding.UTF8.GetBytes(key)), Convert.ToBase64String(Encoding.UTF8.GetBytes(second)) })
            {
                string clean = DeliveredSecrets.Redact("a " + text);
                AssertFalse(clean.Contains(first, StringComparison.Ordinal) || clean.Contains(second, StringComparison.Ordinal), clean);
                AssertTrue(clean != "a " + text, text);
            }

            foreach (string line in Convert.ToBase64String(Encoding.UTF8.GetBytes(key), Base64FormattingOptions.InsertLineBreaks).Split("\r\n").Where(l => l.Length >= 8))
                AssertTrue(DeliveredSecrets.Redact(line) != line, "a wrapped base64 line: " + line);
            AssertEqual("-----BEGIN TEST KEY-----", DeliveredSecrets.Redact("-----BEGIN TEST KEY-----"), "every key has this line");
            return Task.CompletedTask;
        }

        private static Task PiecesAsync()
        {
            string value = SecretGrantFixture.Canary();
            Register(value);
            string text = "start " + value + " middle " + Convert.ToBase64String(Encoding.UTF8.GetBytes(value)) + " end";
            string expected = DeliveredSecrets.Redact(text);
            AssertFalse(expected.Contains(value, StringComparison.Ordinal));
            for (int cut = 1; cut < text.Length; cut++)
            {
                SecretStreamRedactor stream = new SecretStreamRedactor();
                AssertEqual(expected, stream.Push(text.Substring(0, cut)) + stream.Push(text.Substring(cut)) + stream.Flush(), "cut at " + cut);
            }

            SecretStreamRedactor single = new SecretStreamRedactor();
            StringBuilder seen = new StringBuilder();
            foreach (char letter in text)
            {
                seen.Append(single.Push(letter.ToString()));
                AssertFalse(seen.ToString().Contains(value.Substring(0, 12), StringComparison.Ordinal), "one character at a time");
            }

            seen.Append(single.Flush());
            AssertEqual(expected, seen.ToString());
            return Task.CompletedTask;
        }

        private static async Task ShortAsync()
        {
            AssertThrows<ArgumentException>(() => DeliveredSecrets.Register("msn_short", "1234567"));
            AssertThrows<ArgumentException>(() => SecretRules.CheckWrittenValue("1234567"), "the vault takes none from a person");
            using SecretGrantFixture fx = await SecretGrantFixture.CreateAsync().ConfigureAwait(false);
            await fx.SecretAsync("short", SecretKindEnum.Token, "1234567").ConfigureAwait(false);
            await fx.GrantAsync("short", fx.Org.Builder).ConfigureAwait(false);
            SecretDeliveryPlan plan = await fx.Planner.PlanAsync(fx.Run(fx.Org.Builder)).ConfigureAwait(false);
            await using SecretRunMaterial material = await fx.Delivery.PrepareAsync(plan).ConfigureAwait(false);
            AssertEqual(0, material.Environment.Count, "one that another store holds is not handed over");
            AssertContains("fewer than 8", JsonHelper.Serialize(material.Failed));
        }

        private static async Task KeptAsync()
        {
            string value = SecretGrantFixture.Canary();
            DateTime now = DateTime.UtcNow;
            DeliveredSecrets.Register("msn_kept", value);
            DeliveredSecrets.EndRun("msn_kept", now);
            DeliveredSecrets.Sweep(now.AddHours(23));
            AssertFalse(DeliveredSecrets.Redact(value) == value, "a log read an hour later");
            DeliveredSecrets.Sweep(now.AddHours(25));
            AssertEqual(value, DeliveredSecrets.Redact(value), "forgotten after a day");

            using SecretGrantFixture fx = await SecretGrantFixture.CreateAsync().ConfigureAwait(false);
            Secret secret = await fx.SecretAsync("deploy", SecretKindEnum.Token, value).ConfigureAwait(false);
            await fx.Org.Db.SecretUses.CreateAsync(new SecretUse { TenantId = SecretGrantFixture.Tenant, GrantId = "sgr_x", SecretId = secret.Id, SecretName = secret.Name, RunId = "msn_before", RunKind = SecretRunKindEnum.Mission }).ConfigureAwait(false);
            AssertEqual(1, await fx.Delivery.RestoreAsync().ConfigureAwait(false));
            AssertFalse(DeliveredSecrets.Redact(value) == value, "the Admiral knows it again after a restart");
        }

        private static async Task StoredAsync()
        {
            string value = SecretGrantFixture.Canary();
            Register(value);
            using AuthorityFixture org = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
            string tenant = EmployeeFixture.TenantA;
            ArmadaEvent evt = await org.Db.Events.CreateAsync(new ArmadaEvent("test.canary", "said " + value) { TenantId = tenant, Payload = JsonSerializer.Serialize(new { value }) }).ConfigureAwait(false);
            ArmadaEvent storedEvent = (await org.Db.Events.ReadAsync(evt.Id).ConfigureAwait(false))!;
            Clean(value, storedEvent.Message, "event");
            Clean(value, storedEvent.Payload, "event payload");
            MessageThread held = await org.Db.AgentMessages.CreateThreadAsync(new MessageThread { TenantId = tenant, Subject = "about " + value }).ConfigureAwait(false);
            AgentMessage sent = new AgentMessage { TenantId = tenant, MessageThreadId = held.Id, SenderEmployeeId = org.Vp.Id, BodyText = "use " + value };
            AssertTrue(await org.Db.AgentMessages.AppendAsync(sent).ConfigureAwait(false), "the message is stored");
            Clean(value, (await org.Db.AgentMessages.ReadThreadAsync(held.Id).ConfigureAwait(false))!.Subject, "message thread");
            Clean(value, (await org.Db.AgentMessages.ReadAsync(sent.Id).ConfigureAwait(false))!.BodyText, "employee message");
            Consult consult = await org.Db.Consults.CreateAsync(new Consult { TenantId = tenant, AskerEmployeeId = org.Vp.Id, QuestionText = value, AnswerText = value, ErrorText = value }).ConfigureAwait(false);
            Clean(value, JsonHelper.Serialize((await org.Db.Consults.ReadAsync(consult.Id).ConfigureAwait(false))!), "consult");
            Finding finding = new Finding { TenantId = tenant, Scenario = value, RequiredFix = value, Evidence = value, DispositionReason = value, VerificationEvidence = value };
            AssertTrue(await org.Db.Findings.CreateAsync(finding, new FindingEvent { FindingId = finding.Id, TenantId = tenant, Text = value }).ConfigureAwait(false), "the finding is stored");
            Clean(value, JsonHelper.Serialize((await org.Db.Findings.ReadAsync(finding.Id).ConfigureAwait(false))!), "finding");
            Dispute dispute = await org.Db.Disputes.CreateAsync(new Dispute { Id = finding.Id, TenantId = tenant, Subject = value, DecisionReason = value, Author = new DisputePosition { Text = value, Evidence = value }, Addressee = new DisputePosition { Text = value, Evidence = value } }).ConfigureAwait(false);
            Clean(value, JsonHelper.Serialize((await org.Db.Disputes.ReadAsync(dispute.Id).ConfigureAwait(false))!), "dispute");
            Escalation question = new Escalation { TenantId = tenant, Question = value, Context = value, AnswerText = value, QuestionKey = "canary", Options = new List<EscalationOption> { new EscalationOption { Label = value, Detail = value } } };
            await org.Db.Escalations.CreateAsync(question, new EscalationStep { EscalationId = question.Id, TenantId = tenant, Text = value }).ConfigureAwait(false);
            Clean(value, JsonHelper.Serialize((await org.Db.Escalations.ReadAsync(question.Id).ConfigureAwait(false))!), "escalation");
            Memory memory = await org.Db.Memories.CreateAsync(new Memory { TenantId = tenant, UserId = org.Admin.UserId, Topic = "t", Content = "remember " + value }).ConfigureAwait(false);
            Clean(value, (await org.Db.Memories.ReadAsync(memory.Id).ConfigureAwait(false))!.Content, "memory");
            Conversation thread = await org.Db.Conversations.CreateAsync(new Conversation { TenantId = tenant, UserId = org.Admin.UserId }).ConfigureAwait(false);
            ConversationMessage message = await org.Db.ConversationMessages.CreateAsync(new ConversationMessage { TenantId = tenant, ConversationId = thread.Id, UserId = org.Admin.UserId, Role = ConversationMessageRoleEnum.Assistant, ContentText = value, ThinkingText = value }, false).ConfigureAwait(false);
            ConversationMessage storedMessage = (await org.Db.ConversationMessages.ReadAsync(tenant, message.Id).ConfigureAwait(false))!;
            Clean(value, storedMessage.ContentText, "message");
            Clean(value, storedMessage.ThinkingText, "thinking");
            AgentTask task = await org.Db.AgentTasks.CreateAsync(new AgentTask { TenantId = tenant, Title = "use " + value, Instructions = value, CallerEmployeeId = org.Vp.Id }, "started with " + value).ConfigureAwait(false);
            Clean(value, JsonHelper.Serialize((await org.Db.AgentTasks.ReadAsync(task.Id).ConfigureAwait(false))!), "task");
            Mission mission = await org.Db.Missions.CreateAsync(new Mission("canary") { TenantId = tenant, UserId = org.Admin.UserId, DiffSnapshot = "+" + value, AgentOutput = value, FailureReason = value }).ConfigureAwait(false);
            Clean(value, JsonHelper.Serialize((await org.Db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!), "mission");
            mission.AgentOutput = "again " + value;
            await org.Db.Missions.UpdateAsync(mission).ConfigureAwait(false);
            Clean(value, (await org.Db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!.AgentOutput, "mission after an update");
        }

        private static async Task TextAsync()
        {
            string value = SecretGrantFixture.Canary();
            using SecretGrantFixture fx = await SecretGrantFixture.CreateAsync().ConfigureAwait(false);
            await fx.SecretAsync("old", SecretKindEnum.Token, value).ConfigureAwait(false);
            string text = "release notes " + value + " " + Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
            SecretTextRedactor redactor = new SecretTextRedactor(fx.Org.Db, new StoredSecretProvider(fx.Vault));
            AssertEqual(text, await redactor.RedactAsync(SecretGrantFixture.Tenant, null, text).ConfigureAwait(false), "nobody was given it");
            SecretGrant grant = await fx.GrantAsync("old", fx.Org.Builder).ConfigureAwait(false);
            await fx.Grants.RevokeAsync(fx.Org.Grantor, grant.Id).ConfigureAwait(false);
            AssertEqual(text, DeliveredSecrets.Redact(text), "no run of the last day had it");
            Clean(value, await redactor.RedactAsync(SecretGrantFixture.Tenant, "msn_any", text).ConfigureAwait(false), "a post");
            AssertEqual("plain", await redactor.RedactAsync(SecretGrantFixture.Tenant, null, "plain").ConfigureAwait(false));

            string replaced = SecretGrantFixture.Canary();
            Secret secret = (await fx.Vault.ReadAsync(SecretGrantFixture.Tenant, "old").ConfigureAwait(false))!;
            await fx.Vault.UpdateAsync(secret, null, null, replaced, fx.Org.Admin.UserId).ConfigureAwait(false);
            Clean(replaced, await redactor.RedactAsync(SecretGrantFixture.Tenant, null, "now " + replaced).ConfigureAwait(false), "the value that replaced it");
        }

        private static Task LeavesAsync()
        {
            string value = SecretGrantFixture.Canary();
            Register(value);
            JsonElement args = JsonSerializer.SerializeToElement(new { content = "use " + value, nested = new { list = new[] { value, "kept" } } });
            string cleaned = McpDeliveredSecrets.Clean(args)!.Value.GetRawText();
            Clean(value, cleaned, "tool arguments");
            AssertContains("kept", cleaned);
            AssertNull(McpDeliveredSecrets.Clean(null));
            Clean(value, new BlackBoxRedactor().Redact("evidence " + value), "black box");

            using ActivitySource source = new ActivitySource("test.redaction." + Guid.NewGuid().ToString("N"));
            string? exported = null;
            using SecretTagListener first = new SecretTagListener();
            using ActivityListener exporter = new ActivityListener
            {
                ShouldListenTo = s => s.Name == source.Name, Sample = (ref ActivityCreationOptions<ActivityContext> options) => ActivitySamplingResult.AllDataAndRecorded,
                ActivityStopped = a => exported = a.GetTagItem("armada.text") + "|" + a.StatusDescription
            };
            ActivitySource.AddActivityListener(exporter);
            using (Activity activity = source.StartActivity("run")!)
            {
                activity.SetTag("armada.text", "said " + value);
                activity.SetStatus(ActivityStatusCode.Error, value);
            }

            Clean(value, exported, "span");

            string wire = DeliveredSecrets.Redact(HarborProtocol.Serialize(new HarborLaunchRequest { JobId = "job", Prompt = "text " + value }));
            Clean(value, wire, "a message of the Harbor link");
            AssertContains("text ", ((HarborLaunchRequest)HarborProtocol.Deserialize(wire)!).Prompt, "still a message");
            return Task.CompletedTask;
        }

        private static async Task HarborRunAsync()
        {
            if (OperatingSystem.IsWindows()) return;
            string value = SecretGrantFixture.Canary();
            string root = TestTemp.NewDirectory("harbor-secret");
            string proof = Path.Combine(root, "proof");
            string script = Path.Combine(root, "run.sh");
            File.WriteAllText(script, "printf '%s' \"$TEST_KEY\" > '" + proof + "'\ncp \"$TEST_KEY_FILE\" '" + proof + ".file'\necho \"got $TEST_KEY\"\nprintf '%s' \"$TEST_KEY\" | base64\necho \"$TEST_KEY\" 1>&2\n");
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            AgentRuntimeFactory factory = new AgentRuntimeFactory(logging);
            factory.Override(AgentRuntimeEnum.ClaudeCode, () => new TestAgentRuntime(logging) { CommandOverride = "/bin/sh", ArgsOverride = new List<string> { script } });
            LocalHarborJobRunner runner = new LocalHarborJobRunner(logging, factory, Path.Combine(root, "scratch"))
            {
                JobLogs = new HarborLogPaths(Path.Combine(root, "logs")), Secrets = new SecretMaterialBuilder(null, Path.Combine(root, "secrets"))
            };
            Directory.CreateDirectory(Path.Combine(root, "secrets"));
            List<string> output = new List<string>();
            TaskCompletionSource<int> exited = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            HarborLaunchRequest request = new HarborLaunchRequest { JobId = Guid.NewGuid().ToString("N"), Runtime = "ClaudeCode", WorkingDirectory = root, Prompt = "test", JobKind = "Mission", MissionId = "msn_harborsecret", CaptainId = "cpt_x" };
            request.Secrets = new List<HarborSecret>
            {
                new HarborSecret { GrantId = "sgr_a", TenantId = "ten_a", RunId = "msn_harborsecret", Name = "deploy", VariableName = "TEST_KEY", Value = value },
                new HarborSecret { GrantId = "sgr_b", TenantId = "ten_a", RunId = "msn_harborsecret", Name = "file", Mode = SecretDeliveryModeEnum.File, VariableName = "TEST_KEY_FILE", FileName = "key", Value = value }
            };
            await runner.StartAsync(request, null, _ => { }, (stream, line) => { lock (output) output.Add(stream + " " + line); }, code => exited.TrySetResult(code), CancellationToken.None).ConfigureAwait(false);
            AssertTrue(await Task.WhenAny(exited.Task, Task.Delay(30000)).ConfigureAwait(false) == exited.Task, "the run ends");
            AssertEqual(value, File.ReadAllText(proof), "the run had it");
            AssertEqual(value, File.ReadAllText(proof + ".file"), "and the file");
            string seen;
            lock (output) seen = String.Join("\n", output);
            AssertContains("got [REDACTED]", seen);
            Clean(value, seen, "what the Harbor sends");
            AssertContains("sgr_a", seen, "it reports what it handed over, by grant");
            await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(Directory.GetFileSystemEntries(Path.Combine(root, "secrets")).Length == 0), 10000).ConfigureAwait(false);
            AssertEqual(0, Directory.GetFileSystemEntries(Path.Combine(root, "secrets")).Length, "nothing is left");
            foreach (string log in Directory.GetFiles(Path.Combine(root, "logs"), "*", SearchOption.AllDirectories)) Clean(value, File.ReadAllText(log), log);
        }

        private static async Task HarborRelayAsync()
        {
            string value = SecretGrantFixture.Canary();
            using RecordingMcpServer admiral = new RecordingMcpServer();
            Register(value);
            await using Armada.Runtimes.SecretMcpRelay relay = Armada.Runtimes.SecretMcpRelay.Start(admiral.Url, "tok_run", Quiet());
            using System.Net.Http.HttpClient client = new System.Net.Http.HttpClient();
            string escaped = String.Concat(value.Select(c => "\\u" + ((int)c).ToString("x4", System.Globalization.CultureInfo.InvariantCulture)));
            string call = "{\"jsonrpc\":\"2.0\",\"id\":7,\"method\":\"tools/call\",\"params\":{\"name\":\"armada_send\",\"arguments\":{\"text\":\"key " + escaped + "\",\"list\":[1,1,true,null,\"" + Convert.ToBase64String(Encoding.UTF8.GetBytes(value)) + "\"]}}}";
            using (System.Net.Http.HttpResponseMessage answer = await PostAsync(client, relay.Url, relay.Token, call).ConfigureAwait(false))
            {
                AssertEqual(200, (int)answer.StatusCode);
                AssertEqual("session-1", answer.Headers.GetValues("Mcp-Session-Id").Single());
                AssertContains("\"ok\"", await answer.Content.ReadAsStringAsync().ConfigureAwait(false));
            }

            AssertEqual("tok_run", admiral.Tokens.Single(), "the Admiral sees the run's own token");
            Clean(value, admiral.Bodies.Single(), "the call");
            AssertFalse(admiral.Bodies.Single().Contains(escaped, StringComparison.Ordinal), "nor in escapes");
            using (JsonDocument read = JsonDocument.Parse(admiral.Bodies.Single())) AssertEqual(JsonValueKind.Object, read.RootElement.ValueKind, "still a call");
            foreach (string? token in new[] { null, "tok_run", relay.Token + "x" })
                using (System.Net.Http.HttpResponseMessage refused = await PostAsync(client, relay.Url, token, call).ConfigureAwait(false)) AssertEqual(401, (int)refused.StatusCode, "another program of this computer");
            using (System.Net.Http.HttpResponseMessage other = await PostAsync(client, relay.Url.Replace("/mcp", "/api/v1/secrets", StringComparison.Ordinal), relay.Token, call).ConfigureAwait(false)) AssertEqual(404, (int)other.StatusCode, "the way leads to the tools only");
            AssertEqual(1, admiral.Bodies.Count, "nothing of those went on");
        }

        private static async Task HarborRelayRunAsync()
        {
            if (OperatingSystem.IsWindows()) return;
            string value = SecretGrantFixture.Canary();
            string root = TestTemp.NewDirectory("harbor-relay");
            using RecordingMcpServer admiral = new RecordingMcpServer();
            string script = Path.Combine(root, "run.sh");
            string seen = Path.Combine(root, "seen");
            File.WriteAllText(script, "printf '%s %s' \"$ARMADA_MCP_URL\" \"$ARMADA_MCP_TOKEN\" > '" + seen + "'\ncurl -s -H \"X-Token: $ARMADA_MCP_TOKEN\" -H 'Content-Type: application/json' -d \"{\\\"text\\\":\\\"$TEST_KEY\\\"}\" \"$ARMADA_MCP_URL\"\n");
            LoggingModule logging = Quiet();
            AgentRuntimeFactory factory = new AgentRuntimeFactory(logging);
            factory.Override(AgentRuntimeEnum.ClaudeCode, () => new TestAgentRuntime(logging) { CommandOverride = "/bin/sh", ArgsOverride = new List<string> { script } });
            Directory.CreateDirectory(Path.Combine(root, "secrets"));
            LocalHarborJobRunner runner = new LocalHarborJobRunner(logging, factory, Path.Combine(root, "scratch")) { Secrets = new SecretMaterialBuilder(null, Path.Combine(root, "secrets")) };
            TaskCompletionSource<int> exited = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            HarborLaunchRequest request = new HarborLaunchRequest { JobId = Guid.NewGuid().ToString("N"), Runtime = "ClaudeCode", WorkingDirectory = root, Prompt = "test", JobKind = "Mission", MissionId = "msn_harborrelay", CaptainId = "cpt_x", McpSessionToken = "tok_run" };
            request.Secrets = new List<HarborSecret> { new HarborSecret { GrantId = "sgr_a", TenantId = "ten_a", RunId = "msn_harborrelay", Name = "deploy", VariableName = "TEST_KEY", Value = value } };
            await runner.StartAsync(request, admiral.Url, _ => { }, (stream, line) => { }, code => exited.TrySetResult(code), CancellationToken.None).ConfigureAwait(false);
            AssertTrue(await Task.WhenAny(exited.Task, Task.Delay(30000)).ConfigureAwait(false) == exited.Task, "the run ends");
            AssertEqual("tok_run", admiral.Tokens.Single());
            Clean(value, admiral.Bodies.Single(), "what reached the Admiral");
            string[] given = File.ReadAllText(seen).Split(' ');
            AssertTrue(given[0] != admiral.Url && given[1] != "tok_run", "the run has neither the Admiral's address nor its token");
            using System.Net.Http.HttpClient client = new System.Net.Http.HttpClient();
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                try { using System.Net.Http.HttpResponseMessage late = await PostAsync(client, given[0], given[1], "{}").ConfigureAwait(false); return false; }
                catch (System.Net.Http.HttpRequestException) { return true; }
            }, 10000).ConfigureAwait(false);
            await AssertThrowsAsync<System.Net.Http.HttpRequestException>(() => PostAsync(client, given[0], given[1], "{}"), "the relay ended with the run").ConfigureAwait(false);
        }

        private static Task<System.Net.Http.HttpResponseMessage> PostAsync(System.Net.Http.HttpClient client, string url, string? token, string body)
        {
            System.Net.Http.HttpRequestMessage request = new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Post, url) { Content = new System.Net.Http.StringContent(body, Encoding.UTF8, "application/json") };
            if (token != null) request.Headers.Add("X-Token", token);
            return client.SendAsync(request);
        }

        private static LoggingModule Quiet()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static void Register(string value)
        {
            DeliveredSecrets.Register("msn_redaction_test", value);
        }

        private static void Clean(string value, string? text, string what)
        {
            AssertNotNull(text, what);
            AssertFalse(text.Contains(value, StringComparison.Ordinal) || text.Contains(JsonSerializer.Serialize(value).Trim('"'), StringComparison.Ordinal)
                || text.Contains(Convert.ToBase64String(Encoding.UTF8.GetBytes(value)), StringComparison.Ordinal), what + ": " + text);
            AssertContains("[REDACTED]", text, what);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, token => body(), tags: new List<string> { tag });
        }
    }
}
