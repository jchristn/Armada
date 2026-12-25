namespace Test.Shared.Suites.A2A
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.A2A;
    using Test.Shared.Infrastructure;
    using Voltaic.A2A;
    using static Test.Shared.Infrastructure.Asserts;
    using A2ATask = Voltaic.A2A.AgentTask;

    /// <summary>
    /// Cases of E2E.A2AConformance for what other vendors' clients read and Voltaic's does not look at. Each was a fault the
    /// A2A project's SDK or its compatibility kit found (AG-4.19); scripts/common/a2a-interop runs them.
    /// </summary>
    internal static class A2AWireCases
    {
        internal static async Task StreamBeginsWithTaskAsync(A2AWorld world)
        {
            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript().Say("Streamed."));
            A2AClient client = world.Rpc(world.Server.AdminToken);
            SendMessageRequest request = A2AWorld.Ask("Stream it");
            List<StreamResponse> items = new List<StreamResponse>();
            await foreach (StreamResponse item in client.SendStreamingMessageAsync(request).ConfigureAwait(false)) items.Add(item);
            AssertNotNull(items[0].Task, "the first item is the task");
            AssertEqual(1, items.Count(i => i.Task != null), "once");
            AssertEqual(1, items[0].Task!.History!.Count(m => m.MessageId == request.Message.MessageId), "with the question");
            A2ATask stored = await client.GetTaskAsync(new GetTaskRequest { Id = items[0].Task!.Id }).ConfigureAwait(false);
            AssertEqual(TaskState.Completed, stored.Status.State, "completed");
            AssertEqual(1, stored.History!.Count(m => m.MessageId == request.Message.MessageId), "the question is kept once");
        }

        internal static async Task ErrorDetailsAsync(A2AWorld world)
        {
            using HttpClient http = world.Http(world.Server.AdminToken);
            A2AErrorInfo missing = await RpcErrorAsync(http, world, "GetTask", "{\"id\":\"nope\"}").ConfigureAwait(false);
            AssertEqual("TASK_NOT_FOUND", missing.Reason, "Voltaic's own error names the A2A reason");
            AssertEqual("nope", missing.Metadata["taskId"], "and keeps its detail");
            AssertEqual("NotFound", missing.Metadata["armadaCode"], "with Armada's code");

            // Work is refused for the vessel it names only by an employee that does work on vessels.
            Employee executive = (await world.Db.Employees.ReadAsync(world.Executive.Id).ConfigureAwait(false))!;
            executive.Duties.Add(DutyEnum.Build);
            await world.Db.Employees.UpdateAsync(executive, null, null).ConfigureAwait(false);

            string Work() => "{\"message\":{\"role\":\"ROLE_USER\",\"messageId\":\"" + Guid.NewGuid().ToString("N") + "\",\"parts\":[{\"text\":\"Work\"}],\"metadata\":{\"vesselId\":\"vsl_nowhere\"}}}";
            A2AErrorInfo refused = await RpcErrorAsync(http, world, "SendMessage", Work()).ConfigureAwait(false);
            AssertEqual("INVALID_PARAMS", refused.Reason, "Armada's refusal");
            AssertEqual("InvalidArgument", refused.Metadata["armadaCode"], "with its code");

            foreach (string method in new[] { "SubscribeToTask", "SendStreamingMessage" })
            {
                A2AErrorInfo streamed = await RpcErrorAsync(http, world, method, method == "SubscribeToTask" ? "{\"id\":\"nope\"}" : Work()).ConfigureAwait(false);
                AssertEqual(method == "SubscribeToTask" ? "NotFound" : "InvalidArgument", streamed.Metadata["armadaCode"], method + " refused before it streams answers plain JSON");
            }

            A2AErrorInfo plain = await RestErrorAsync(http, await SendAsync(http, world.AgentUrl + "/message:send", Work()).ConfigureAwait(false)).ConfigureAwait(false);
            AssertEqual("INVALID_PARAMS", plain.Reason, "the same over HTTP+JSON");
            AssertEqual("InvalidArgument", plain.Metadata["armadaCode"], "with the same code");
            A2AErrorInfo gone = await RestErrorAsync(http, await http.GetAsync(world.AgentUrl + "/tasks/nope").ConfigureAwait(false)).ConfigureAwait(false);
            AssertEqual("NotFound", gone.Metadata["armadaCode"], "an unknown task over HTTP+JSON");
        }

        internal static async Task UnreadableAsync(A2AWorld world)
        {
            using HttpClient http = world.Http(world.Server.AdminToken);
            A2AErrorInfo path = await RestErrorAsync(http, await http.PostAsync(world.AgentUrl + "/messages", null).ConfigureAwait(false)).ConfigureAwait(false);
            AssertEqual("METHOD_NOT_FOUND", path.Reason, "an unknown path");
            AssertEqual("NotImplemented", path.Metadata["armadaCode"], "with Armada's code");
            HttpResponseMessage verb = await http.GetAsync(world.AgentUrl).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.MethodNotAllowed, verb.StatusCode, "GET on the address");
            AssertContains("/.well-known/agent-card.json", await verb.Content.ReadAsStringAsync().ConfigureAwait(false), "points at the card");

            async Task<A2AErrorDetails> PostAsync(string body) => JsonSerializer.Deserialize<A2ARpcErrorAnswer>(await (await SendAsync(http, world.AgentUrl, body).ConfigureAwait(false)).Content.ReadAsStringAsync().ConfigureAwait(false))!.Error!;
            A2AErrorDetails old = await PostAsync("{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"message/send\",\"params\":{}}").ConfigureAwait(false);
            AssertContains("SendMessage", old.Message, "the name of A2A 0.3 is told the 1.0 one");
            AssertEqual("NotImplemented", Info(old.Data).Metadata["armadaCode"]);
            A2AErrorDetails rest = await PostAsync("{\"message\":{\"role\":\"ROLE_USER\",\"messageId\":\"one\",\"parts\":[{\"text\":\"Hi\"}]}}").ConfigureAwait(false);
            AssertContains("message:send", rest.Message, "an HTTP+JSON body at the JSON-RPC address is told where it goes");
            AssertEqual("BadRequest", Info(rest.Data).Metadata["armadaCode"]);
            A2AErrorDetails broken = await PostAsync("{").ConfigureAwait(false);
            AssertContains("not JSON", broken.Message);
            AssertEqual("MalformedJson", Info(broken.Data).Metadata["armadaCode"]);
        }

        internal static async Task FreezesRejectAsync(A2AWorld world)
        {
            A2AClient client = world.Rpc(world.Server.AdminToken);
            using HttpClient http = world.Http(world.Server.Admin.Session);
            http.DefaultRequestHeaders.Add(ElevationService.HeaderName, world.Server.Admin.Elevation);
            foreach (string scope in new[] { "\"Employee\",\"scopeId\":\"" + world.Executive.Id + "\"", "\"Tenant\"" })
            {
                HttpResponseMessage placed = await SendAsync(http, world.Server.BaseUrl + "/api/v1/freezes", "{\"scope\":" + scope + ",\"reason\":\"a private reason\"}").ConfigureAwait(false);
                string body = await placed.Content.ReadAsStringAsync().ConfigureAwait(false);
                AssertTrue(placed.IsSuccessStatusCode, body);
                string freezeId = JsonSerializer.Deserialize<FreezeDetail>(body, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!.Freeze.Id;
                A2ATask task = (await client.SendMessageAsync(A2AWorld.Ask("Anything", returnImmediately: true)).ConfigureAwait(false)).Task!;
                if (task.Status.State != TaskState.Rejected) task = await world.WaitForAsync(client, task.Id, TaskState.Rejected).ConfigureAwait(false);
                AssertEqual("Frozen", task.Status.Message!.Metadata!["armadaCode"]?.ToString(), "with the code");
                AssertFalse(task.Status.Message.Parts[0].Text!.Contains("private", StringComparison.Ordinal), "the reason stays inside");
                AssertTrue((await SendAsync(http, world.Server.BaseUrl + "/api/v1/freezes/" + freezeId + "/release", "{\"reason\":\"over\"}").ConfigureAwait(false)).IsSuccessStatusCode, "released");
            }
        }

        internal static async Task RejectionReadAcrossItsSaveAsync(A2AWorld world)
        {
            // A poll read the binding while the handler still followed the task (Submitted), and asked whether anybody
            // follows it only after the Rejected state was saved: it built the status from the record, without the
            // armadaCode, and E2E.A2AConformance freezes_reject met a status message without metadata on macOS CI.
            A2AClient client = world.Rpc(world.Server.AdminToken);
            using HttpClient http = world.Http(world.Server.Admin.Session);
            http.DefaultRequestHeaders.Add(ElevationService.HeaderName, world.Server.Admin.Elevation);
            HttpResponseMessage placed = await SendAsync(http, world.Server.BaseUrl + "/api/v1/freezes", "{\"scope\":\"Employee\",\"scopeId\":\"" + world.Executive.Id + "\",\"reason\":\"a private reason\"}").ConfigureAwait(false);
            AssertTrue(placed.IsSuccessStatusCode, await placed.Content.ReadAsStringAsync().ConfigureAwait(false));
            A2ATask accepted = (await client.SendMessageAsync(A2AWorld.Ask("Anything", returnImmediately: true)).ConfigureAwait(false)).Task!;
            A2ATask rejected = await world.WaitForAsync(client, accepted.Id, TaskState.Rejected).ConfigureAwait(false);
            AssertEqual("Frozen", rejected.Status.Message?.Metadata?["armadaCode"]?.ToString(), "the saved rejection has the code");

            A2AServices services = world.Server.Server!.Components.A2A!.Services;
            A2ATaskBinding saved = (await world.Db.A2A.ReadBindingAsync(Armada.Core.Constants.DefaultTenantId + "/" + world.Executive.Handle, accepted.Id).ConfigureAwait(false))!;
            AssertEqual(AgentTaskStateEnum.Rejected, saved.ProtocolState, "the binding holds the rejection");
            AssertFalse(services.Followers.IsFollowing(saved.TaskId), "nobody follows the ended task");
            A2ATaskBinding readBeforeTheSave = JsonSerializer.Deserialize<A2ATaskBinding>(JsonSerializer.Serialize(saved))!;
            readBeforeTheSave.ProtocolState = AgentTaskStateEnum.Submitted;
            readBeforeTheSave.Metadata = null;

            A2ATask built = await services.Store.BuildAsync(readBeforeTheSave, default).ConfigureAwait(false);
            AssertEqual(TaskState.Rejected, built.Status.State, "rejected");
            AssertEqual("Frozen", built.Status.Message?.Metadata?["armadaCode"]?.ToString(), "with the code of the save, not a status rebuilt from the record");
        }

        internal static async Task ContentTypesAsync(A2AWorld world)
        {
            string prompt = "";
            world.Organization.Play(world.Captain.Name, run =>
            {
                prompt = run.Prompt;
                return new ScriptedCaptainScript().Say("Read.");
            });
            A2AClient client = world.Rpc(world.Server.AdminToken);
            SendMessageRequest mixed = A2AWorld.Ask("Read these");
            mixed.Message.Parts.Add(Part.FromData(new Dictionary<string, object?> { ["invoice"] = "INV-4711" }));
            mixed.Message.Parts.Add(Part.FromRaw(Encoding.UTF8.GetBytes("a note in a file"), "text/plain; charset=utf-8", "note.txt"));
            A2ATask task = (await client.SendMessageAsync(mixed).ConfigureAwait(false)).Task!;
            AssertEqual(TaskState.Completed, task.Status.State, "read");
            AssertContains("INV-4711", prompt, "the employee read the data part");
            AssertContains("a note in a file", prompt, "and the text file");

            foreach (Part part in new[] { Part.FromRaw(new byte[] { 1, 2 }, "image/png"), Part.FromUrl("https://example.com/a.txt", "text/plain") })
            {
                SendMessageRequest request = A2AWorld.Ask("Look at this");
                request.Message.Parts.Add(part);
                A2AProtocolException? refused = null;
                try { await client.SendMessageAsync(request).ConfigureAwait(false); }
                catch (A2AProtocolException ex) { refused = ex; }
                AssertEqual(A2AErrorCode.ContentTypeNotSupported, refused?.ErrorCode, "a part the employee cannot read is refused, not dropped");
            }
        }

        internal static async Task CancelStopsTurnAsync(A2AWorld world)
        {
            TaskCompletionSource never = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            world.Organization.Play(world.Captain.Name, run =>
            {
                started.TrySetResult();
                return new ScriptedCaptainScript().WaitFor(never.Task).Say("Too late.");
            });
            A2AClient client = world.Rpc(world.Server.AdminToken);
            A2ATask accepted = (await client.SendMessageAsync(A2AWorld.Ask("Take your time", returnImmediately: true)).ConfigureAwait(false)).Task!;
            await started.Task.WaitAsync(TimeSpan.FromMilliseconds(A2AWorld.TimeoutMs)).ConfigureAwait(false);
            await client.CancelTaskAsync(new CancelTaskRequest { Id = accepted.Id }).ConfigureAwait(false);
            Armada.Core.Models.AgentTask record = await world.RecordOfAsync(accepted.Id).ConfigureAwait(false);
            EmployeeInboxItem item = (await world.Db.EmployeeInbox.ReadAsync(record.InboxItemId!).ConfigureAwait(false))!;
            Turn? turn = null;
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                turn = await world.Db.Turns.ReadAsync(item.TurnId!).ConfigureAwait(false);
                return turn?.State == TurnStateEnum.Cancelled;
            }, A2AWorld.TimeoutMs).ConfigureAwait(false);
            AssertEqual(TurnStateEnum.Cancelled, turn?.State, "the captain's turn was stopped");
            // The note that handed the task over is settled with the turn, not returned to be answered again.
            EmployeeInboxItem? settled = null;
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                settled = await world.Db.EmployeeInbox.ReadAsync(item.Id).ConfigureAwait(false);
                return settled?.State != InboxItemStateEnum.Delivered;
            }, A2AWorld.TimeoutMs).ConfigureAwait(false);
            AssertEqual(InboxItemStateEnum.Done, settled?.State, "the task's note is settled");
            AssertEqual(InboxItemOutcomeEnum.Cancelled, settled?.Outcome, "as cancelled");
            AssertEqual(AgentTaskStateEnum.Canceled, (await world.RecordOfAsync(accepted.Id).ConfigureAwait(false)).State, "the task stays cancelled");
        }

        private static async Task<A2AErrorInfo> RpcErrorAsync(HttpClient http, A2AWorld world, string method, string parameters)
        {
            HttpResponseMessage response = await SendAsync(http, world.AgentUrl, "{\"jsonrpc\":\"2.0\",\"id\":\"one\",\"method\":\"" + method + "\",\"params\":" + parameters + "}").ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertContains("\"data\":[{\"@type\":\"type.googleapis.com/google.rpc.ErrorInfo\"", body, "details are an array of typed objects");
            AssertContains("\"id\":\"one\"", body, "the request's id");
            AssertStartsWith("application/json", response.Content.Headers.ContentType?.ToString() ?? "", "not a stream");
            return Info(JsonSerializer.Deserialize<A2ARpcErrorAnswer>(body)!.Error!.Data);
        }

        private static async Task<A2AErrorInfo> RestErrorAsync(HttpClient http, HttpResponseMessage response)
        {
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertContains("\"details\":[{\"@type\":\"type.googleapis.com/google.rpc.ErrorInfo\"", body, "details are an array of typed objects");
            A2AErrorDetails error = JsonSerializer.Deserialize<A2AHttpErrorAnswer>(body)!.Error!;
            AssertEqual((int)response.StatusCode, error.Code, "the HTTP status");
            return Info(error.Details);
        }

        private static A2AErrorInfo Info(List<A2AErrorInfo>? details)
        {
            A2AErrorInfo info = details!.Single();
            AssertEqual("a2a-protocol.org", info.Domain, "domain");
            return info;
        }

        private static async Task<HttpResponseMessage> SendAsync(HttpClient http, string url, string json)
        {
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, url) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
            request.Headers.Add("A2A-Version", "1.0");
            return await http.SendAsync(request).ConfigureAwait(false);
        }
    }
}
