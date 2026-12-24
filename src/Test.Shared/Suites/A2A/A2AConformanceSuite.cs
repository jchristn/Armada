namespace Test.Shared.Suites.A2A
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Net.Sockets;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.A2A;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using Voltaic.A2A;
    using static Test.Shared.Infrastructure.Asserts;
    using A2ATask = Voltaic.A2A.AgentTask;
    using AgentCard = Voltaic.A2A.AgentCard;

    /// <summary>
    /// E2E.A2AConformance (AG-4.19): the A2A binding against the in-process Admiral, by method and binding, with Voltaic's
    /// A2AClient and with a second client written here on HttpClient that shares no code with Voltaic. The scripted captain
    /// stands behind the executive; nothing leaves the machine.
    /// </summary>
    public sealed class A2AConformanceSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.A2AConformance";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "A2A conformance: cards, methods, states and errors over both bindings", Cases());
        }

        private List<TestCaseDescriptor> Cases()
        {
            return new List<TestCaseDescriptor>
            {
                Case("card_shape_and_signature", "The card has both bindings, a bearer scheme and a signature the tenant's key set verifies; its ETag holds until a rotation", CardAsync),
                Case("card_access", "Public serves without a credential, Tenant needs one, None, retired and another tenant's address answer 404, a bad credential 401", AccessAsync),
                Case("directory_paged", "GET /a2a/{tenant} lists the exposed cards in pages and needs a credential", DirectoryAsync),
                Case("send_get_list", "SendMessage over JSON-RPC completes with the turn's answer as an artifact; GetTask and ListTasks read it back", SendAsync),
                Case("file_parts", "A file part becomes an artifact the run reads; a file the run attaches to its task comes back in the result; a credential in a file is refused", FilesAsync),
                Case("http_json_second_client", "A client on HttpClient alone reads the card, sends, gets and lists over HTTP+JSON", SecondClientAsync),
                Case("stream_and_subscribe", "SendStreamingMessage streams Submitted to Completed; SubscribeToTask follows a task that is working", StreamAsync),
                Case("repeated_message_id", "The same message id returns the task it made, and no second record", RepeatAsync),
                Case("cancel", "CancelTask cancels a working task and its record; a second cancel is TaskNotCancelable", CancelAsync),
                Case("input_required_resumes", "A proposal the caller may decide sets input-required; approve resumes and completes the task", InputRequiredAsync),
                Case("auth_required", "A proposal only the employee's people decide sets auth-required; the caller cannot approve; a person's decision resumes it", AuthRequiredAsync),
                Case("auth_required_peer", "A peer's task that waits for a person is a Needs You item that names the peer", WaitingPeerAsync),
                Case("errors_carry_codes", "Frozen rejects with armadaCode Frozen; an unknown task is TaskNotFound; a vessel without a fitting duty is rejected with NoFittingDuty", ErrorsAsync),
                Case("push_signed_and_logged", "A webhook gets signed notifications through the address policy, and every attempt is in the delivery log", PushAsync),
                Case("peer_credential", "A peer's credential reaches the employees of its scope in its own tenant only; its task is recorded as the peer's, in a lineage, and its hourly rate holds", PeerAsync),
                Case("stream_begins_with_task", "The first item of a stream is the task, with the caller's message once", A2AWireCases.StreamBeginsWithTaskAsync),
                Case("error_details", "An error's details are an array of google.rpc.ErrorInfo with the A2A reason and armadaCode, over both bindings", A2AWireCases.ErrorDetailsAsync),
                Case("unreadable_requests", "A path, a verb, a body or a method that is no A2A says what would have been read, with a reason and armadaCode", A2AWireCases.UnreadableAsync),
                Case("exposure_is_named", "A change of exposure that names none is refused and changes nothing", ExposureNamedAsync),
                Case("freezes_reject", "A freeze of the employee or its tenant rejects a task at once, with armadaCode Frozen and without the freeze's reason", A2AWireCases.FreezesRejectAsync),
                Case("rejection_read_across_its_save", "A rejection read with a binding taken before its save still carries armadaCode, and is not rebuilt from the record", A2AWireCases.RejectionReadAcrossItsSaveAsync),
                Case("content_types", "Data parts and text files are read; a picture or a file named by address is ContentTypeNotSupported", A2AWireCases.ContentTypesAsync),
                Case("cancel_stops_turn", "Cancelling a task stops the turn that runs for it", A2AWireCases.CancelStopsTurnAsync),
                Case("peer_traffic_locks_nobody_out", "A peer's good credential is no failed sign-in: many of its requests leave the address open, while bad credentials still close it", PeerTrafficLocksNobodyOutAsync)
            };
        }

        private static async Task CardAsync(A2AWorld world)
        {
            using HttpClient http = world.Http(world.Server.AdminToken);
            HttpResponseMessage first = await http.GetAsync(world.AgentUrl + "/.well-known/agent-card.json").ConfigureAwait(false);
            AssertEqual(HttpStatusCode.OK, first.StatusCode, "card");
            string json = await first.Content.ReadAsStringAsync().ConfigureAwait(false);
            AgentCard card = JsonSerializer.Deserialize<AgentCard>(json, A2AJson.DefaultOptions)!;
            AssertEqual(2, card.SupportedInterfaces.Count, "JSON-RPC and HTTP+JSON");
            AssertTrue(card.SupportedInterfaces.All(i => i.Url == world.AgentUrl), "both at the address");
            AssertTrue(card.SecuritySchemes != null && card.SecuritySchemes.ContainsKey("bearer"), "bearer scheme");
            AssertTrue(card.Capabilities.Streaming == true && card.Capabilities.PushNotifications == true && card.Capabilities.ExtendedAgentCard == true, "capabilities");
            AssertTrue(card.Signatures != null && card.Signatures.Count == 1, "signed");
            AssertFalse(String.IsNullOrEmpty(first.Headers.ETag?.Tag), "etag");
            AssertNotNull(first.Headers.CacheControl?.MaxAge, "cache-control");

            string keySet = await (await new HttpClient().GetAsync(world.TenantUrl + "/.well-known/jwks.json").ConfigureAwait(false)).Content.ReadAsStringAsync().ConfigureAwait(false);
            A2ATrustedCardKeys keys = new A2ATrustedCardKeys(A2AJsonWebKeySet.Parse(keySet).Keys.ToArray());
            A2ACardVerificationResult verified = await new A2ACardVerifier(keys).VerifyAsync(json).ConfigureAwait(false);
            AssertTrue(verified.IsValid, "the signature verifies: " + verified.Error);

            HttpRequestMessage again = new HttpRequestMessage(HttpMethod.Get, world.AgentUrl + "/.well-known/agent-card.json");
            again.Headers.IfNoneMatch.Add(first.Headers.ETag!);
            AssertEqual(HttpStatusCode.NotModified, (await http.SendAsync(again).ConfigureAwait(false)).StatusCode, "unchanged card, same ETag");

            await world.Server.Server!.Components.A2A!.Signing.RotateAsync(Constants.DefaultTenantId, Constants.DefaultUserId).ConfigureAwait(false);
            HttpResponseMessage rotated = await http.GetAsync(world.AgentUrl + "/.well-known/agent-card.json").ConfigureAwait(false);
            AssertTrue(rotated.Headers.ETag!.Tag != first.Headers.ETag!.Tag, "a rotation re-signs the card");
            A2AJsonWebKeySet both = A2AJsonWebKeySet.Parse(await new HttpClient().GetStringAsync(world.TenantUrl + "/.well-known/jwks.json").ConfigureAwait(false));
            AssertEqual(2, both.Keys.Count, "the previous key stays in the key set");
            AssertTrue((await new A2ACardVerifier(new A2ATrustedCardKeys(both.Keys.ToArray())).VerifyAsync(json).ConfigureAwait(false)).IsValid, "the old card still verifies");

            AgentCard extended = await world.Rpc(world.Server.AdminToken).GetExtendedAgentCardAsync(new GetExtendedAgentCardRequest()).ConfigureAwait(false);
            AssertEqual(card.Name, extended.Name, "the extended card");
        }

        private static async Task AccessAsync(A2AWorld world)
        {
            string cardUrl = world.AgentUrl + "/.well-known/agent-card.json";
            using HttpClient anonymous = world.Http(null);
            HttpResponseMessage refused = await anonymous.GetAsync(cardUrl).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.Unauthorized, refused.StatusCode, "Tenant needs a credential");
            AssertContains("Bearer", refused.Headers.WwwAuthenticate.ToString(), "challenge");
            AssertEqual(HttpStatusCode.Unauthorized, (await world.Http("arm_not_a_token").GetAsync(cardUrl).ConfigureAwait(false)).StatusCode, "a bad credential");
            AssertEqual(HttpStatusCode.OK, (await world.Http(world.OutsiderToken).GetAsync(cardUrl).ConfigureAwait(false)).StatusCode, "a person of the tenant");

            await world.ExposeAsync(world.Executive, EmployeeExposureEnum.Public).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.OK, (await anonymous.GetAsync(cardUrl).ConfigureAwait(false)).StatusCode, "Public without a credential");
            HttpResponseMessage anonymousSend = await anonymous.PostAsync(world.AgentUrl, new StringContent("{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"SendMessage\",\"params\":{}}", Encoding.UTF8, "application/json")).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.Unauthorized, anonymousSend.StatusCode, "a task always needs a credential");

            AssertEqual(HttpStatusCode.NotFound, (await world.Http(world.Server.AdminToken).GetAsync(world.Server.BaseUrl + "/a2a/ten_elsewhere/" + world.Executive.Handle + "/.well-known/agent-card.json").ConfigureAwait(false)).StatusCode, "another tenant's address");
            await world.ExposeAsync(world.Executive, EmployeeExposureEnum.None).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.NotFound, (await world.Http(world.Server.AdminToken).GetAsync(cardUrl).ConfigureAwait(false)).StatusCode, "None");

            await world.ExposeAsync(world.Executive, EmployeeExposureEnum.Tenant).ConfigureAwait(false);
            Employee stored = (await world.Db.Employees.ReadAsync(world.Executive.Id).ConfigureAwait(false))!;
            stored.Status = EmployeeStatusEnum.Retired;
            await world.Db.Employees.UpdateAsync(stored, null, null).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.NotFound, (await world.Http(world.Server.AdminToken).GetAsync(cardUrl).ConfigureAwait(false)).StatusCode, "retired");
            Task<HttpResponseMessage> AtAsync(string address) => anonymous.GetAsync(world.Server.BaseUrl + "/a2a/" + address + "/.well-known/agent-card.json");
            string closed = await (await AtAsync(Constants.DefaultTenantId + "/" + world.Executive.Handle).ConfigureAwait(false)).Content.ReadAsStringAsync().ConfigureAwait(false);
            foreach (string address in new[] { Constants.DefaultTenantId + "/nobody", "ten_elsewhere/nobody" })
            {
                HttpResponseMessage unknown = await AtAsync(address).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.Unauthorized, unknown.StatusCode, "a stranger learns nothing about " + address);
                AssertEqual(closed, await unknown.Content.ReadAsStringAsync().ConfigureAwait(false), "in the same words");
            }
        }

        private static async Task ExposureNamedAsync(A2AWorld world)
        {
            await world.ExposeAsync(world.Executive, EmployeeExposureEnum.Tenant).ConfigureAwait(false);
            using HttpClient http = world.Http(world.Server.AdminToken);
            foreach (string body in new[] { "{}", "{\"exposed\":\"Public\"}", "{\"exposure\":null}" })
            {
                HttpResponseMessage response = await http.PutAsync(world.Server.BaseUrl + "/api/v1/employees/" + world.Executive.Id + "/exposure", new StringContent(body, Encoding.UTF8, "application/json")).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.BadRequest, response.StatusCode, body);
                AssertEqual(EmployeeExposureEnum.Tenant, (await world.Db.Employees.ReadAsync(world.Executive.Id).ConfigureAwait(false))!.Exposure, "unchanged by " + body);
            }

            string misspelled = await (await http.PutAsync(world.Server.BaseUrl + "/api/v1/employees/" + world.Executive.Id + "/exposure", new StringContent("{\"Exposure\":\"Publik\"}", Encoding.UTF8, "application/json")).ConfigureAwait(false)).Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertContains("None, Tenant or Public", misspelled, "a wrong value is told the right ones");
            AssertContains("InvalidJsonValue", misspelled, "with a code");
        }

        private static async Task DirectoryAsync(A2AWorld world)
        {
            for (int i = 0; i < 2; i++)
            {
                Conversation more = (await world.Client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "more " + i, CaptainId = world.Captain.Id }).ConfigureAwait(false))!;
                Employee other = (await world.Db.Employees.ReadAsync(more.EmployeeId!).ConfigureAwait(false))!;
                if (other.Id != world.Executive.Id) await world.ExposeAsync(other, EmployeeExposureEnum.Tenant).ConfigureAwait(false);
            }

            List<Employee> exposed = (await world.Db.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(Constants.DefaultTenantId)).ConfigureAwait(false)).Where(e => e.Exposure != EmployeeExposureEnum.None).ToList();
            AssertEqual(HttpStatusCode.Unauthorized, (await world.Http(null).GetAsync(world.TenantUrl).ConfigureAwait(false)).StatusCode, "the directory needs a credential");
            using HttpClient http = world.Http(world.Server.AdminToken);
            HashSet<string> names = new HashSet<string>();
            string? next = "";
            int pages = 0;
            while (next != null)
            {
                A2ADirectoryPage page = JsonSerializer.Deserialize<A2ADirectoryPage>(await http.GetStringAsync(world.TenantUrl + "?maxResults=1" + (next.Length > 0 ? "&continuationToken=" + next : "")).ConfigureAwait(false), A2AJson.DefaultOptions)!;
                AssertEqual(exposed.Count, page.TotalSize, "total");
                foreach (AgentCard card in page.Agents) names.Add(card.SupportedInterfaces[0].Url);
                next = page.ContinuationToken.Length == 0 ? null : page.ContinuationToken;
                pages++;
                AssertTrue(pages <= exposed.Count, "pages end");
            }

            AssertEqual(exposed.Count, names.Count, "every exposed card once");
            AssertEqual(HttpStatusCode.BadRequest, (await http.GetAsync(world.TenantUrl + "?maxResults=0").ConfigureAwait(false)).StatusCode, "a bad page size");
        }

        private static async Task SendAsync(A2AWorld world)
        {
            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript().Say("Forty-two."));
            A2AClient client = world.Rpc(world.Server.AdminToken);
            SendMessageResponse sent = await client.SendMessageAsync(A2AWorld.Ask("What is the answer?")).ConfigureAwait(false);
            AssertNotNull(sent.Task, "a task");
            A2ATask task = sent.Task!.Status.State == TaskState.Completed ? sent.Task : await world.WaitForAsync(client, sent.Task.Id, TaskState.Completed).ConfigureAwait(false);
            AssertContains("Forty-two.", task.Artifacts!.Single().Parts[0].Text!, "the answer");
            AssertTrue(task.History!.Any(m => m.Role == Role.User), "the question is in the history");

            Armada.Core.Models.AgentTask record = await world.RecordOfAsync(task.Id).ConfigureAwait(false);
            AssertEqual(AgentTaskStateEnum.Completed, record.State, "the record");
            AssertEqual(AgentTaskCallerKindEnum.Person, record.CallerKind, "a person asked");
            AssertEqual(world.Executive.Id, record.EmployeeId, "of the executive");
            AssertNotNull(record.ConversationId, "in a conversation");
            List<AgentTaskEvent> steps = await world.Db.AgentTasks.EnumerateEventsAsync(record.Id, 100).ConfigureAwait(false);
            AssertContains("Forty-two.", steps.Single(step => step.Kind == AgentTaskEventKindEnum.Artifact).Payload!, "the record's history says which step is the result");
            AssertTrue(steps.Any(step => step.Kind == AgentTaskEventKindEnum.Message && step.Payload!.Contains("ROLE_USER", StringComparison.Ordinal)), "and which is what the caller said");

            ListTasksResponse listed = await client.ListTasksAsync(new ListTasksRequest { PageSize = 10 }).ConfigureAwait(false);
            AssertTrue(listed.Tasks.Any(t => t.Id == task.Id), "listed");
            ListTasksResponse others = await world.Rpc(world.OutsiderToken).ListTasksAsync(new ListTasksRequest { PageSize = 10 }).ConfigureAwait(false);
            AssertFalse(others.Tasks.Any(t => t.Id == task.Id), "another caller does not see it");

            SendMessageResponse followUp = await client.SendMessageAsync(new SendMessageRequest
            {
                Message = new Message { Role = Role.User, MessageId = Guid.NewGuid().ToString("N"), ContextId = task.ContextId, Parts = new List<Part> { Part.FromText("And again?") } }
            }).ConfigureAwait(false);
            A2ATask second = followUp.Task!.Status.State == TaskState.Completed ? followUp.Task : await world.WaitForAsync(client, followUp.Task.Id, TaskState.Completed).ConfigureAwait(false);
            AssertEqual(record.ConversationId, (await world.RecordOfAsync(second.Id).ConfigureAwait(false)).ConversationId, "the same context, the same conversation");
        }

        private static async Task FilesAsync(A2AWorld world)
        {
            string read = String.Empty;
            string attached = String.Empty;
            string foreign = String.Empty;
            Armada.Core.Models.AgentTask other = await world.Db.AgentTasks.CreateAsync(new Armada.Core.Models.AgentTask { TenantId = Constants.DefaultTenantId, EmployeeId = world.Executive.Id, Title = "another" }, "made").ConfigureAwait(false);
            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript().Then(async r =>
            {
                read = (await r.CallAsync("get_artifact", new { artifactId = Id(r.Prompt, "atf_") }).ConfigureAwait(false)).Text;
                foreign = (await r.CallAsync("put_artifact", new { name = "no.txt", text = "no", attachTo = "A2AFilePart", attachToId = other.Id }).ConfigureAwait(false)).Text;
                attached = (await r.CallAsync("put_artifact", new { name = "answer.csv", text = "a,b", attachTo = "A2AFilePart", attachToId = Id(r.Prompt, "tsk_") }).ConfigureAwait(false)).Text;
            }).Say("See the file."));
            A2AClient client = world.Rpc(world.Server.AdminToken);
            SendMessageResponse sent = await client.SendMessageAsync(WithFile("The limit is 50.")).ConfigureAwait(false);
            A2ATask task = sent.Task!.Status.State == TaskState.Completed ? sent.Task : await world.WaitForAsync(client, sent.Task.Id, TaskState.Completed).ConfigureAwait(false);
            AssertContains("The limit is 50.", read, "the run reads the caller's file");
            AssertContains("not the one this run does", foreign, "a run attaches only to its own task");
            AssertContains("atf_", attached);
            List<Part> parts = task.Artifacts!.Single().Parts;
            AssertContains("See the file.", parts[0].Text!);
            Part file = parts.Single(p => p.Raw != null);
            AssertEqual("answer.csv", file.Filename, "the file the run attached, and not the caller's own");
            AssertEqual("a,b", System.Text.Encoding.UTF8.GetString(file.Raw!));
            Armada.Core.Models.AgentTask record = await world.RecordOfAsync(task.Id).ConfigureAwait(false);
            List<Armada.Core.Models.Artifact> stored = await world.Db.Artifacts.EnumerateAttachedAsync(ArtifactAttachmentKindEnum.A2AFilePart, record.Id, 10).ConfigureAwait(false);
            AssertEqual(2, stored.Count);
            AssertEqual(ArtifactOriginEnum.A2A, stored.Single(a => a.Name == "notes.txt").Origin);

            string refused = String.Empty;
            try { await client.SendMessageAsync(WithFile("-----BEGIN RSA PRIVATE KEY-----\nMIIEow\n-----END RSA PRIVATE KEY-----")).ConfigureAwait(false); }
            catch (Exception ex) { refused = ex.Message; }
            AssertContains("notes.txt", refused, "the refusal names the file");
            AssertFalse(refused.Contains("MIIEow", StringComparison.Ordinal), "and never its content");
        }

        private static SendMessageRequest WithFile(string content)
        {
            SendMessageRequest request = A2AWorld.Ask("Read the file.");
            request.Message.Parts.Add(Part.FromRaw(System.Text.Encoding.UTF8.GetBytes(content), "text/plain", "notes.txt"));
            return request;
        }

        private static string Id(string text, string prefix)
        {
            return System.Text.RegularExpressions.Regex.Match(text, prefix + "[A-Za-z0-9_]+").Value;
        }

        private static async Task SecondClientAsync(A2AWorld world)
        {
            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript().Say("Plain answer."));
            using HttpClient http = world.Http(world.Server.AdminToken);
            using JsonDocument card = JsonDocument.Parse(await http.GetStringAsync(world.AgentUrl + "/.well-known/agent-card.json").ConfigureAwait(false));
            string address = "";
            foreach (JsonElement item in card.RootElement.GetProperty("supportedInterfaces").EnumerateArray())
                if (item.GetProperty("protocolBinding").GetString() == "HTTP+JSON") address = item.GetProperty("url").GetString()!;
            AssertEqual(world.AgentUrl, address, "the HTTP+JSON address");

            string body = "{\"message\":{\"role\":\"ROLE_USER\",\"messageId\":\"" + Guid.NewGuid().ToString("N") + "\",\"parts\":[{\"text\":\"Plain question\"}]}}";
            HttpRequestMessage send = new HttpRequestMessage(HttpMethod.Post, address + "/message:send") { Content = new StringContent(body, Encoding.UTF8, "application/json") };
            send.Headers.Add("A2A-Version", "1.0");
            HttpResponseMessage sent = await http.SendAsync(send).ConfigureAwait(false);
            string sentText = await sent.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertEqual(HttpStatusCode.OK, sent.StatusCode, sentText);
            using JsonDocument sentJson = JsonDocument.Parse(sentText);
            string taskId = sentJson.RootElement.GetProperty("task").GetProperty("id").GetString()!;

            string state = "";
            bool done = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                using JsonDocument got = JsonDocument.Parse(await http.GetStringAsync(address + "/tasks/" + taskId).ConfigureAwait(false));
                state = got.RootElement.GetProperty("status").GetProperty("state").GetString()!;
                return state == "TASK_STATE_COMPLETED";
            }, A2AWorld.TimeoutMs).ConfigureAwait(false);
            AssertTrue(done, "completed over HTTP+JSON, is " + state);
            string list = await http.GetStringAsync(address + "/tasks?pageSize=5").ConfigureAwait(false);
            AssertContains(taskId, list, "listed over HTTP+JSON");
            HttpResponseMessage missing = await http.GetAsync(address + "/tasks/nope").ConfigureAwait(false);
            AssertEqual(HttpStatusCode.NotFound, missing.StatusCode, "unknown task");
        }

        private static async Task StreamAsync(A2AWorld world)
        {
            TaskCompletionSource gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            world.Organization.Play(world.Captain.Name, run => run.LaunchNumber == 1 ? new ScriptedCaptainScript().Say("Streamed.") : new ScriptedCaptainScript().WaitFor(gate.Task).Say("Subscribed."));
            A2AClient client = world.Rpc(world.Server.AdminToken);
            List<TaskState> states = new List<TaskState>();
            await foreach (StreamResponse item in client.SendStreamingMessageAsync(A2AWorld.Ask("Stream it")).ConfigureAwait(false))
            {
                if (item.StatusUpdate != null) states.Add(item.StatusUpdate.Status.State);
                if (item.Task != null) states.Add(item.Task.Status.State);
            }

            AssertEqual(TaskState.Completed, states.Last(), "ends completed: " + String.Join(",", states));
            AssertTrue(states.Contains(TaskState.Working), "works first: " + String.Join(",", states));

            SendMessageResponse accepted = await client.SendMessageAsync(A2AWorld.Ask("Subscribe to it", returnImmediately: true)).ConfigureAwait(false);
            string taskId = accepted.Task!.Id;
            await world.WaitForAsync(client, taskId, TaskState.Working).ConfigureAwait(false);
            List<TaskState> followed = new List<TaskState>();
            Task reader = Task.Run(async () =>
            {
                await foreach (StreamResponse item in client.SubscribeToTaskAsync(new SubscribeToTaskRequest { Id = taskId }).ConfigureAwait(false))
                {
                    if (item.StatusUpdate != null) followed.Add(item.StatusUpdate.Status.State);
                    if (item.Task != null) followed.Add(item.Task.Status.State);
                }
            });
            await Task.Delay(300).ConfigureAwait(false);
            gate.SetResult();
            AssertTrue(await Task.WhenAny(reader, Task.Delay(A2AWorld.TimeoutMs)).ConfigureAwait(false) == reader, "the subscription ends");
            await reader.ConfigureAwait(false);
            AssertEqual(TaskState.Completed, followed.Last(), "the subscriber saw the end: " + String.Join(",", followed));
        }

        private static async Task RepeatAsync(A2AWorld world)
        {
            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript().Say("Once."));
            A2AClient client = world.Rpc(world.Server.AdminToken);
            string messageId = Guid.NewGuid().ToString("N");
            A2ATask first = (await client.SendMessageAsync(A2AWorld.Ask("Only once", messageId: messageId)).ConfigureAwait(false)).Task!;
            await world.WaitForAsync(client, first.Id, TaskState.Completed).ConfigureAwait(false);
            A2ATask again = (await client.SendMessageAsync(A2AWorld.Ask("Only once", messageId: messageId)).ConfigureAwait(false)).Task!;
            AssertEqual(first.Id, again.Id, "the same task");
            int records = (await world.Db.A2A.EnumerateBindingsAsync(new A2ATaskBindingQuery { AgentId = Constants.DefaultTenantId + "/" + world.Executive.Handle, ScopeToPrincipal = false, Limit = 50 }).ConfigureAwait(false)).Total;
            AssertEqual(1, records, "one record");
            AssertEqual(1, world.Organization.RunsOf(world.Captain.Name).Count, "one turn");
        }

        private static async Task CancelAsync(A2AWorld world)
        {
            TaskCompletionSource gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript().WaitFor(gate.Task).Say("Too late."));
            A2AClient client = world.Rpc(world.Server.AdminToken);
            A2ATask accepted = (await client.SendMessageAsync(A2AWorld.Ask("Take your time", returnImmediately: true)).ConfigureAwait(false)).Task!;
            await world.WaitForAsync(client, accepted.Id, TaskState.Working).ConfigureAwait(false);
            A2ATask canceled = await client.CancelTaskAsync(new CancelTaskRequest { Id = accepted.Id }).ConfigureAwait(false);
            AssertEqual(TaskState.Canceled, canceled.Status.State, "canceled");
            AssertEqual(AgentTaskStateEnum.Canceled, (await world.RecordOfAsync(accepted.Id).ConfigureAwait(false)).State, "the record too");
            A2AProtocolException? second = await CatchAsync(() => client.CancelTaskAsync(new CancelTaskRequest { Id = accepted.Id })).ConfigureAwait(false);
            AssertEqual(A2AErrorCode.TaskNotCancelable, second?.ErrorCode, "a second cancel");
            A2AProtocolException? stranger = await CatchAsync(() => world.Rpc(world.OutsiderToken).CancelTaskAsync(new CancelTaskRequest { Id = accepted.Id })).ConfigureAwait(false);
            AssertEqual(A2AErrorCode.TaskNotFound, stranger?.ErrorCode, "another caller's task does not exist for it");
            gate.SetResult();
        }

        private static async Task InputRequiredAsync(A2AWorld world)
        {
            Vessel vessel = (await LiveServerSetup.CreateVesselAsync(world.Client, "a2a-input", LandingModeEnum.None).ConfigureAwait(false)).Vessel;
            world.Organization.Play(world.Captain.Name, run => run.LaunchNumber == 1
                ? new ScriptedCaptainScript().Call("dispatch", Dispatch(vessel.Id)).Say("I proposed the work.")
                : new ScriptedCaptainScript().Say("Started after the approval."));
            A2AClient client = world.Rpc(world.Server.AdminToken);
            A2ATask accepted = (await client.SendMessageAsync(A2AWorld.Ask("Start the work", returnImmediately: true)).ConfigureAwait(false)).Task!;
            A2ATask waiting = await world.WaitForAsync(client, accepted.Id, TaskState.InputRequired).ConfigureAwait(false);
            AssertContains("approve or deny", waiting.Status.Message!.Parts[0].Text!, "what to answer");

            A2ATask resumed = (await client.SendMessageAsync(A2AWorld.Ask("approve", taskId: accepted.Id)).ConfigureAwait(false)).Task!;
            A2ATask done = resumed.Status.State == TaskState.Completed ? resumed : await world.WaitForAsync(client, accepted.Id, TaskState.Completed).ConfigureAwait(false);
            AssertContains("Started after the approval.", done.Status.Message!.Parts[0].Text!, "the turn after the decision answered");
            A2ATaskBinding binding = (await world.Db.A2A.ReadBindingAsync(Constants.DefaultTenantId + "/" + world.Executive.Handle, accepted.Id).ConfigureAwait(false))!;
            AssertNull(binding.ProposalId, "no longer waiting");
        }

        private static async Task AuthRequiredAsync(A2AWorld world)
        {
            Vessel vessel = (await LiveServerSetup.CreateVesselAsync(world.Client, "a2a-auth", LandingModeEnum.None).ConfigureAwait(false)).Vessel;
            world.Organization.Play(world.Captain.Name, run => run.LaunchNumber == 1
                ? new ScriptedCaptainScript().Call("dispatch", Dispatch(vessel.Id)).Say("I proposed the work.")
                : new ScriptedCaptainScript().Say("Done once a person decided."));
            A2AClient client = world.Rpc(world.OutsiderToken);
            A2ATask accepted = (await client.SendMessageAsync(A2AWorld.Ask("Start the work", returnImmediately: true)).ConfigureAwait(false)).Task!;
            A2ATask waiting = await world.WaitForAsync(client, accepted.Id, TaskState.AuthRequired).ConfigureAwait(false);
            AssertContains(AgentTaskServiceText(), waiting.Status.Message!.Parts[0].Text!, "says who it waits for");

            A2ATaskBinding binding = (await world.Db.A2A.ReadBindingAsync(Constants.DefaultTenantId + "/" + world.Executive.Handle, accepted.Id).ConfigureAwait(false))!;
            AssertNotNull(binding.ProposalId, "the proposal is recorded");
            Proposal proposal = (await world.Db.Proposals.ReadAsync(Constants.DefaultTenantId, binding.ProposalId!).ConfigureAwait(false))!;
            AssertEqual(ProposalStatusEnum.Pending, proposal.Status, "a Needs You item for the people");

            A2ATask stillWaiting = (await client.SendMessageAsync(A2AWorld.Ask("approve", taskId: accepted.Id)).ConfigureAwait(false)).Task!;
            AssertEqual(TaskState.AuthRequired, stillWaiting.Status.State, "the caller cannot approve");
            AssertEqual(ProposalStatusEnum.Pending, (await world.Db.Proposals.ReadAsync(Constants.DefaultTenantId, proposal.Id).ConfigureAwait(false))!.Status, "still pending");

            Armada.Server.Ask.AskProposalDecision decided = await world.Server.Server!.Components.AskActions.Decisions.ApproveAsync(new AuthContext
            {
                IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, IsAdmin = true, IsTenantAdmin = true, CredentialKind = CredentialKindEnum.Session
            }, null, proposal.Id, "fine").ConfigureAwait(false);
            AssertTrue(decided.StatusCode < 300, "the person approved: " + decided.Message);
            A2ATask done = await world.WaitForAsync(client, accepted.Id, TaskState.Completed).ConfigureAwait(false);
            AssertContains("Done once a person decided.", done.Status.Message!.Parts[0].Text!, "resumed");
        }

        private static async Task WaitingPeerAsync(A2AWorld world)
        {
            Vessel vessel = (await LiveServerSetup.CreateVesselAsync(world.Client, "a2a-peer", LandingModeEnum.None).ConfigureAwait(false)).Vessel;
            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript().Call("dispatch", Dispatch(vessel.Id)).Say("I proposed the work."));
            A2APeerRegistration peer = await world.Server.Server!.Components.Peers.RegisterAsync(new AuthContext
            {
                IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, IsAdmin = true, IsTenantAdmin = true, CredentialKind = CredentialKindEnum.Session
            }, new A2APeerRequest { Name = "Partner Co", Employees = new List<string> { world.Executive.Id } }).ConfigureAwait(false);
            A2AClient client = world.Rpc(peer.Credential);
            A2ATask accepted = (await client.SendMessageAsync(A2AWorld.Ask("Start the work", returnImmediately: true)).ConfigureAwait(false)).Task!;
            await world.WaitForAsync(client, accepted.Id, TaskState.AuthRequired).ConfigureAwait(false);

            A2ATaskBinding binding = (await world.Db.A2A.ReadBindingAsync(Constants.DefaultTenantId + "/" + world.Executive.Handle, accepted.Id).ConfigureAwait(false))!;
            InboxItemDetail? item = await world.Client.Inbox.GetItemAsync(binding.ProposalId!).ConfigureAwait(false);
            AssertEqual("Partner Co", item?.WaitingPeerName, "the person sees who is waiting");
            List<InboxItem> inbox = (await world.Client.Inbox.GetAsync().ConfigureAwait(false))!;
            AssertTrue(inbox.Any(i => i.Id == binding.ProposalId), "the request is in Needs You");
        }

        private static async Task ErrorsAsync(A2AWorld world)
        {
            A2AClient client = world.Rpc(world.Server.AdminToken);
            A2AProtocolException? missing = await CatchAsync(() => client.GetTaskAsync(new GetTaskRequest { Id = "nope" })).ConfigureAwait(false);
            AssertEqual(A2AErrorCode.TaskNotFound, missing?.ErrorCode, "unknown task");

            Vessel vessel = (await LiveServerSetup.CreateVesselAsync(world.Client, "a2a-duty", LandingModeEnum.None).ConfigureAwait(false)).Vessel;
            Employee talker = (await world.Db.Employees.ReadAsync(world.Executive.Id).ConfigureAwait(false))!;
            talker.Duties = new List<DutyEnum> { DutyEnum.Converse };
            await world.Db.Employees.UpdateAsync(talker, null, null).ConfigureAwait(false);
            SendMessageRequest work = A2AWorld.Ask("Change the code");
            work.Message.Metadata = new Dictionary<string, object?> { ["vesselId"] = vessel.Id };
            A2ATask noDuty = (await client.SendMessageAsync(work).ConfigureAwait(false)).Task!;
            AssertEqual(TaskState.Rejected, noDuty.Status.State, "an employee that only converses has no mission duty");
            AssertEqual("NoFittingDuty", CodeOf(noDuty), "with the code");

            Employee stored = (await world.Db.Employees.ReadAsync(world.Executive.Id).ConfigureAwait(false))!;
            stored.Status = EmployeeStatusEnum.Frozen;
            await world.Db.Employees.UpdateAsync(stored, null, null).ConfigureAwait(false);
            using HttpClient http = world.Http(world.Server.AdminToken);
            AssertEqual(HttpStatusCode.OK, (await http.GetAsync(world.AgentUrl + "/.well-known/agent-card.json").ConfigureAwait(false)).StatusCode, "a frozen employee's card is served");
            A2ATask frozen = (await client.SendMessageAsync(A2AWorld.Ask("Anything")).ConfigureAwait(false)).Task!;
            AssertEqual(TaskState.Rejected, frozen.Status.State, "its tasks are rejected");
            AssertEqual("Frozen", CodeOf(frozen), "with the code");
            AssertEqual(AgentTaskStateEnum.Rejected, (await world.RecordOfAsync(frozen.Id).ConfigureAwait(false)).State, "and recorded");
        }

        private static async Task PushAsync(A2AWorld world)
        {
            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript().Say("Pushed."));
            int port = FreePort();
            using HttpListener listener = new HttpListener();
            listener.Prefixes.Add("http://127.0.0.1:" + port + "/hook/");
            listener.Start();
            ConcurrentQueue<string> received = new ConcurrentQueue<string>();
            ConcurrentQueue<string> traces = new ConcurrentQueue<string>();
            const string traceId = "0af7651916cd43dd8448eb211c80319c";
            ConcurrentQueue<string> turns = new ConcurrentQueue<string>();
            using ActivityListener spans = new ActivityListener
            {
                ShouldListenTo = source => source.Name == ArmadaMetrics.MeterName,
                Sample = (ref ActivityCreationOptions<ActivityContext> options) => ActivitySamplingResult.AllData,
                ActivityStopped = span => { if (span.OperationName == TurnTelemetry.SpanName) turns.Enqueue(span.TraceId.ToHexString()); }
            };
            ActivitySource.AddActivityListener(spans);
            int calls = 0;
            CancellationTokenSource stop = new CancellationTokenSource();
            Task serve = Task.Run(async () =>
            {
                while (!stop.IsCancellationRequested)
                {
                    HttpListenerContext context;
                    try { context = await listener.GetContextAsync().ConfigureAwait(false); }
                    catch (Exception) { return; }
                    byte[] body;
                    using (System.IO.MemoryStream copy = new System.IO.MemoryStream())
                    {
                        await context.Request.InputStream.CopyToAsync(copy).ConfigureAwait(false);
                        body = copy.ToArray();
                    }

                    traces.Enqueue(context.Request.Headers["traceparent"] ?? "");
                    string signature = context.Request.Headers[A2APushSender.SignatureHeader] ?? "";
                    string time = signature.Split(',')[0].Substring(2);
                    // Checked the way a receiver would, without Armada's code: hex HMAC-SHA256 of "<t>." + body, keyed with the token.
                    byte[] signed = Encoding.UTF8.GetBytes(time + ".").Concat(body).ToArray();
                    string expected = "t=" + time + ",v1=" + Convert.ToHexString(System.Security.Cryptography.HMACSHA256.HashData(Encoding.UTF8.GetBytes("hook-secret"), signed)).ToLowerInvariant();
                    bool valid = signature == expected;
                    received.Enqueue((valid ? "valid " : "invalid ") + Encoding.UTF8.GetString(body));
                    context.Response.StatusCode = Interlocked.Increment(ref calls) == 1 ? 500 : 200;
                    context.Response.Close();
                }
            });

            A2AClient client = world.Rpc(world.Server.AdminToken);
            HttpClient traced = world.Http(world.Server.AdminToken);
            traced.DefaultRequestHeaders.TryAddWithoutValidation("traceparent", "00-" + traceId + "-b7ad6b7169203331-01");
            SendMessageRequest request = A2AWorld.Ask("Push me", returnImmediately: true);
            request.Configuration!.PushNotificationConfig = new PushNotificationConfig { Url = "http://127.0.0.1:" + port + "/hook/", Token = "hook-secret" };
            A2ATask accepted = (await new A2AClient(world.AgentUrl, traced).SendMessageAsync(request).ConfigureAwait(false)).Task!;
            await world.WaitForAsync(client, accepted.Id, TaskState.Completed).ConfigureAwait(false);
            bool delivered = await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(received.Any(r => r.Contains("TASK_STATE_COMPLETED", StringComparison.Ordinal))), A2AWorld.TimeoutMs).ConfigureAwait(false);
            stop.Cancel();
            listener.Stop();
            AssertTrue(delivered, "the end was pushed: " + String.Join(" | ", received));
            AssertTrue(received.All(r => r.StartsWith("valid ", StringComparison.Ordinal)), "every request is signed");
            AssertTrue(traces.All(t => t.StartsWith("00-" + traceId + "-", StringComparison.Ordinal)), "and carries the trace of the request that made the task: " + String.Join(" ", traces));
            AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(turns.Contains(traceId)), 10000).ConfigureAwait(false), "the turn ran in the caller's trace: " + String.Join(" ", turns));

            TaskPushNotificationConfig read = (await client.ListTaskPushNotificationConfigAsync(new ListTaskPushNotificationConfigRequest { TaskId = accepted.Id }).ConfigureAwait(false)).Configs.Single();
            AssertNull(read.PushNotificationConfig.Token, "the token is never read back");
            string plainRead = await world.Http(world.Server.AdminToken).GetStringAsync(world.AgentUrl + "/tasks/" + accepted.Id + "/pushNotificationConfigs").ConfigureAwait(false);
            AssertContains("127.0.0.1", plainRead, "the webhook is listed over HTTP+JSON");
            AssertFalse(plainRead.Contains("hook-secret", StringComparison.Ordinal), "nor is its token");

            List<A2APushDelivery> log = new List<A2APushDelivery>();
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                log = await world.Db.A2A.EnumerateDeliveriesAsync(Constants.DefaultTenantId + "/" + world.Executive.Handle, accepted.Id, 50).ConfigureAwait(false);
                return log.Any(d => d.Succeeded) && log.Any(d => !d.Succeeded);
            }, A2AWorld.TimeoutMs).ConfigureAwait(false);
            AssertTrue(log.Any(d => !d.Succeeded && d.WillRetry && d.StatusCode == 500), "the refused attempt is logged and retried");
            AssertTrue(log.Any(d => d.Succeeded), "the retry is logged");

            SendMessageRequest blocked = A2AWorld.Ask("Push elsewhere");
            blocked.Configuration!.PushNotificationConfig = new PushNotificationConfig { Url = "http://169.254.169.254/latest/" };
            A2AProtocolException? refused = await CatchAsync(() => client.SendMessageAsync(blocked)).ConfigureAwait(false);
            AssertEqual(A2AErrorCode.InvalidParams, refused?.ErrorCode, "the address policy refuses a metadata address");
        }

        private static string AgentTaskServiceText()
        {
            return Armada.Core.Services.AgentTaskService.AuthRequiredText;
        }

        private static string? CodeOf(A2ATask task)
        {
            A2AErrorData? data = JsonSerializer.Deserialize<A2AErrorData>(JsonSerializer.Serialize(task.Status.Message?.Metadata ?? new Dictionary<string, object?>()));
            if (!String.IsNullOrEmpty(data?.ArmadaCode)) return data.ArmadaCode;
            return null;
        }

        private static object Dispatch(string vesselId)
        {
            return new { title = "scripted", vesselId, missions = new[] { new { title = "one", description = "do one thing" } } };
        }

        private static async Task PeerAsync(A2AWorld world)
        {
            AuthContext admin = AuthContext.Authenticated(Constants.DefaultTenantId, Constants.DefaultUserId, true, true, "Session");
            Armada.Core.Services.Peers.PeerService peers = world.Server.Server!.Components.Peers;
            A2APeerRegistration partner = await peers.RegisterAsync(admin, new A2APeerRequest { Name = "partner", Employees = new List<string> { world.Executive.Id }, TasksPerHour = 1 }).ConfigureAwait(false);
            A2APeerRegistration stranger = await peers.RegisterAsync(admin, new A2APeerRequest { Name = "stranger", Duties = new List<DutyEnum> { DutyEnum.Judge } }).ConfigureAwait(false);
            string cardUrl = world.AgentUrl + "/.well-known/agent-card.json";
            AssertEqual(HttpStatusCode.OK, (await world.Http(partner.Credential).GetAsync(cardUrl).ConfigureAwait(false)).StatusCode, "in scope");
            AssertEqual(HttpStatusCode.NotFound, (await world.Http(stranger.Credential).GetAsync(cardUrl).ConfigureAwait(false)).StatusCode, "out of scope");
            HttpStatusCode elsewhere = (await world.Http(partner.Credential).GetAsync(world.Server.BaseUrl + "/a2a/ten_elsewhere/" + world.Executive.Handle + "/.well-known/agent-card.json").ConfigureAwait(false)).StatusCode;
            AssertTrue(elsewhere == HttpStatusCode.Unauthorized || elsewhere == HttpStatusCode.NotFound, "another tenant: " + elsewhere);

            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript().Say("Hello, peer."));
            A2AClient client = world.Rpc(partner.Credential);
            SendMessageResponse sent = await client.SendMessageAsync(A2AWorld.Ask("Who are you?")).ConfigureAwait(false);
            A2ATask task = sent.Task!.Status.State == TaskState.Completed ? sent.Task : await world.WaitForAsync(client, sent.Task.Id, TaskState.Completed).ConfigureAwait(false);
            Armada.Core.Models.AgentTask record = await world.RecordOfAsync(task.Id).ConfigureAwait(false);
            AssertEqual(AgentTaskCallerKindEnum.Peer, record.CallerKind, "a peer asked");
            AssertFalse(String.IsNullOrEmpty(record.LineageId), "in a lineage");
            AssertEqual(1, await world.Db.A2APeers.CountTasksSinceAsync(partner.Peer.Id, DateTime.UtcNow.AddHours(-1)).ConfigureAwait(false), "the task is the peer's");

            TokenUsageQuery spent = new TokenUsageQuery { TenantId = Constants.DefaultTenantId, CaptainId = world.Captain.Id };
            TokenUsageRecord usage = (await world.Db.TokenUsage.EnumerateAsync(spent).ConfigureAwait(false)).Objects.Single();
            AssertEqual(WorkTriggerKindEnum.RemoteTask, usage.TriggerKind, "what the turn cost is the peer's doing");
            AssertEqual(record.LineageId, usage.LineageId, "in the peer's lineage");
            AssertEqual(world.Executive.Id, usage.EmployeeId, "by the employee it asked");

            A2AProtocolException? slow = await CatchAsync(() => client.SendMessageAsync(A2AWorld.Ask("Again?"))).ConfigureAwait(false);
            AssertNotNull(slow, "the hourly rate is used up");

            await peers.UpdateAsync(admin, partner.Peer.Id, new A2APeerRequest { TasksPerHour = 5 }).ConfigureAwait(false);
            Vessel vessel = (await LiveServerSetup.CreateVesselAsync(world.Client, "a2a-peer", LandingModeEnum.None).ConfigureAwait(false)).Vessel;
            SendMessageRequest work = A2AWorld.Ask("Change the code");
            work.Message.Metadata = new Dictionary<string, object?> { ["vesselId"] = vessel.Id };
            A2ATask refused = (await client.SendMessageAsync(work).ConfigureAwait(false)).Task!;
            AssertEqual(TaskState.Rejected, refused.Status.State, "a peer works on no vessel");
            AssertEqual("Forbidden", CodeOf(refused));
        }

        private static async Task PeerTrafficLocksNobodyOutAsync(A2AWorld world)
        {
            AuthContext admin = AuthContext.Authenticated(Constants.DefaultTenantId, Constants.DefaultUserId, true, true, "Session");
            A2APeerRegistration partner = await world.Server.Server!.Components.Peers.RegisterAsync(admin, new A2APeerRequest { Name = "busy", Employees = new List<string> { world.Executive.Id } }).ConfigureAwait(false);
            // The limiter reads the settings object it was made with, so a small limit keeps the case short.
            world.Server.Server!.Components.Settings.LoginRateLimit.MaxFailuresPerAddress = 5;
            int limit = world.Server.Server!.Components.Settings.LoginRateLimit.MaxFailuresPerAddress;
            string cardUrl = world.AgentUrl + "/.well-known/agent-card.json";
            using HttpClient peer = world.Http(partner.Credential);
            for (int i = 0; i <= limit; i++)
                AssertEqual(HttpStatusCode.OK, (await peer.GetAsync(cardUrl).ConfigureAwait(false)).StatusCode, "the peer reads the card, request " + i);

            using HttpClient person = world.Http(world.Server.AdminToken);
            AssertEqual(HttpStatusCode.OK, (await person.GetAsync(world.Server.BaseUrl + "/api/v1/status").ConfigureAwait(false)).StatusCode, "after the peer's requests a person's token still works from the same address");

            using HttpClient guesser = world.Http("arm_not_a_token");
            for (int i = 0; i <= limit; i++)
                AssertEqual(HttpStatusCode.Unauthorized, (await guesser.GetAsync(cardUrl).ConfigureAwait(false)).StatusCode, "a bad credential, request " + i);
            AssertEqual((HttpStatusCode)429, (await person.GetAsync(world.Server.BaseUrl + "/api/v1/status").ConfigureAwait(false)).StatusCode, "bad credentials at the agent address still lock the address out");
        }

        private static async Task<A2AProtocolException?> CatchAsync<T>(Func<Task<T>> call)
        {
            try
            {
                await call().ConfigureAwait(false);
                return null;
            }
            catch (A2AProtocolException ex)
            {
                return ex;
            }
        }

        private static int FreePort()
        {
            TcpListener probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            int port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            return port;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<A2AWorld, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, async (CancellationToken token) =>
            {
                using A2AWorld world = await A2AWorld.StartAsync("a2a-conformance").ConfigureAwait(false);
                await body(world).ConfigureAwait(false);
            }, tags: new[] { TestTags.Positive });
        }
    }
}
