namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Server.Ask;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-2.15 over REST on a real server with the scripted captain: a message that arrives while a turn runs is accepted
    /// with <c>202</c> and its place in the queue, where 1.8.0 answered <c>409</c>; the next turn reads every message that
    /// waited, together; the queue is bounded; cancelling a turn keeps the queue; and a turn that cannot start says why
    /// beside the waiting message.
    /// </summary>
    public sealed class OfficeQueueSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.OfficeQueue";
        private const int TurnTimeoutMs = 60000;
        private readonly StubCaptainBehavior _Behavior = new StubCaptainBehavior();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("messages_wait_together", "Messages sent while a turn runs get 202 and a place, and the next turn reads them together", TestTags.Positive, async () =>
            {
                Office office = await OfficeAsync("oqtogether").ConfigureAwait(false);
                using (office)
                {
                    ConversationMessageSendResponse first = await office.SendAsync("first question").ConfigureAwait(false);
                    AssertNotNull(first.TurnId, "the first message starts a turn");
                    AssertNull(first.QueuePosition);
                    await office.WaitForRunningAsync().ConfigureAwait(false);

                    ConversationMessageSendResponse second = await office.SendAsync("second question").ConfigureAwait(false);
                    ConversationMessageSendResponse third = await office.SendAsync("third question").ConfigureAwait(false);
                    AssertNull(second.TurnId, "it waits for the next turn");
                    AssertEqual(1, second.QueuePosition ?? 0, "first in the queue");
                    AssertEqual(2, third.QueuePosition ?? 0, "second in the queue");
                    ConversationDetail detail = await office.DetailAsync().ConfigureAwait(false);
                    AssertEqual(second.MessageId + "," + third.MessageId, String.Join(",", detail.Queue.OrderBy(q => q.Position).Select(q => q.MessageId)), "the conversation lists what waits");

                    office.Release();
                    string prompt = await office.NextPromptAsync(2).ConfigureAwait(false);
                    AssertContains("second question", prompt, "the next turn reads the second message");
                    AssertContains("third question", prompt, "and the third, in the same turn");
                    await office.WaitForIdleAsync().ConfigureAwait(false);
                    AssertEqual(2, office.Prompts.Count, "two turns answered three messages");
                    AssertEqual(0, (await office.DetailAsync().ConfigureAwait(false)).Queue.Count, "nothing waits");
                }
            }));

            cases.Add(CaseAsync("queue_is_bounded", "At most " + OfficeQueue.MaxWaiting + " messages wait in a conversation, then 409", TestTags.Negative, async () =>
            {
                Office office = await OfficeAsync("oqbound").ConfigureAwait(false);
                using (office)
                {
                    await office.SendAsync("hold the turn").ConfigureAwait(false);
                    await office.WaitForRunningAsync().ConfigureAwait(false);
                    for (int i = 1; i <= OfficeQueue.MaxWaiting; i++)
                        AssertEqual(i, (await office.SendAsync("waiting " + i).ConfigureAwait(false)).QueuePosition ?? 0, "place " + i);
                    HttpResponseMessage refused = await office.PostAsync("one too many").ConfigureAwait(false);
                    AssertStatusCode(HttpStatusCode.Conflict, refused);
                    AssertEqual(OfficeQueue.MaxWaiting, (await office.DetailAsync().ConfigureAwait(false)).Queue.Count, "the refused message was not stored");
                    office.Release();
                    await office.WaitForIdleAsync().ConfigureAwait(false);
                }
            }));

            cases.Add(CaseAsync("cancel_keeps_the_queue", "Cancelling the running turn keeps the waiting message, and the next turn answers it", TestTags.Positive, async () =>
            {
                Office office = await OfficeAsync("oqcancel").ConfigureAwait(false);
                using (office)
                {
                    await office.SendAsync("a long question").ConfigureAwait(false);
                    await office.WaitForRunningAsync().ConfigureAwait(false);
                    ConversationMessageSendResponse waiting = await office.SendAsync("a question that waits").ConfigureAwait(false);
                    AssertEqual(1, waiting.QueuePosition ?? 0);
                    AssertStatusCode(HttpStatusCode.OK, await office.Client.PostAsync("/api/v1/conversations/" + office.Conversation.Id + "/cancel", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false));
                    office.Release();
                    string prompt = await office.NextPromptAsync(2).ConfigureAwait(false);
                    AssertContains("a question that waits", prompt, "the cancelled turn left the queue in place");
                    await office.WaitForIdleAsync().ConfigureAwait(false);
                }
            }));

            cases.Add(CaseAsync("wait_reason_beside_the_message", "A turn that cannot start shows why beside the waiting message, and messages queue behind it", TestTags.Negative, async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                StubCaptainRuntime.Install(fx.Server, _Behavior);
                E2ETenantUser user = await E2ETenantUser.CreateAsync(fx.AuthClient, "oqreason").ConfigureAwait(false);
                using HttpClient client = user.CreateClient(fx.BaseUrl);
                Conversation thread = await JsonHelper.DeserializeAsync<Conversation>(await client.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false)).ConfigureAwait(false);
                TurnReadiness readiness = await JsonHelper.DeserializeAsync<TurnReadiness>(await client.GetAsync("/api/v1/executives/" + thread.EmployeeId + "/readiness").ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual(TurnReadinessEnum.NoCaptain, readiness.State, "the person learns it before sending");
                ConversationMessageSendResponse first = await SendAsync(client, thread.Id, "Is anyone there?").ConfigureAwait(false);
                AssertNotNull(first.TurnId, "a turn is created");
                ConversationDetail? detail = null;
                AssertTrue(await AskTestHarness.WaitUntilAsync(async () =>
                {
                    detail = await JsonHelper.DeserializeAsync<ConversationDetail>(await client.GetAsync("/api/v1/conversations/" + thread.Id).ConfigureAwait(false)).ConfigureAwait(false);
                    return detail.ActiveTurn?.WaitReason != null;
                }, 30000).ConfigureAwait(false), "the turn waits with a typed reason");
                AssertEqual(MissionAssignmentBlockerReasonEnum.NoEligibleCaptain, detail!.ActiveTurn!.WaitReason, "the tenant has no captain");
                AssertFalse(String.IsNullOrWhiteSpace(detail.ActiveTurn.WaitDetail), "and says it in words");
                AssertEqual(first.MessageId, detail.Queue.Single().MessageId, "the message shows as waiting");
                ConversationMessageSendResponse second = await SendAsync(client, thread.Id, "Hello?").ConfigureAwait(false);
                AssertEqual(2, second.QueuePosition ?? 0, "a second message waits behind it");
                AssertStatusCode(HttpStatusCode.OK, await client.PostAsync("/api/v1/conversations/" + thread.Id + "/cancel", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false));
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "E2E Office queue", cases: cases);
        }

        #endregion

        #region Private-Methods

        // A user with a captain of their own and a conversation on it. The scripted captain holds every turn until Release.
        private async Task<Office> OfficeAsync(string label)
        {
            E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            StubCaptainBehavior behavior = new StubCaptainBehavior();
            Office office = new Office();
            behavior.OnTurn = office.TurnAsync;
            StubCaptainRuntime.Install(fx.Server, behavior);
            E2ETenantUser user = await E2ETenantUser.CreateAsync(fx.AuthClient, label).ConfigureAwait(false);
            office.Client = user.CreateClient(fx.BaseUrl);
            HttpResponseMessage captainResp = await office.Client.PostAsync("/api/v1/captains", JsonHelper.ToJsonContent(new { Name = "office-" + label, Runtime = "ClaudeCode" })).ConfigureAwait(false);
            captainResp.EnsureSuccessStatusCode();
            Captain captain = await JsonHelper.DeserializeAsync<Captain>(captainResp).ConfigureAwait(false);
            office.Conversation = await JsonHelper.DeserializeAsync<Conversation>(await office.Client.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { CaptainId = captain.Id })).ConfigureAwait(false)).ConfigureAwait(false);
            return office;
        }

        private static async Task<ConversationMessageSendResponse> SendAsync(HttpClient client, string conversationId, string text)
        {
            HttpResponseMessage sent = await client.PostAsync("/api/v1/conversations/" + conversationId + "/messages", JsonHelper.ToJsonContent(new { Content = text })).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.Accepted, sent);
            return await JsonHelper.DeserializeAsync<ConversationMessageSendResponse>(sent).ConfigureAwait(false);
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: (CancellationToken ct) => body(), tags: new List<string> { tag, TestTags.EndToEnd });
        }

        #endregion

        #region Private-Classes

        private sealed class Office : IDisposable
        {
            internal HttpClient Client { get; set; } = null!;

            internal Conversation Conversation { get; set; } = null!;

            internal List<string> Prompts { get; } = new List<string>();

            private readonly object _Lock = new object();
            private readonly TaskCompletionSource<bool> _Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            private readonly SemaphoreSlim _Started = new SemaphoreSlim(0);
            private int _Running = 0;

            internal async Task<string> TurnAsync(StubCaptainTurn turn)
            {
                lock (_Lock) Prompts.Add(turn.Prompt);
                Interlocked.Increment(ref _Running);
                _Started.Release();
                try
                {
                    await _Gate.Task.ConfigureAwait(false);
                    return "Answered.";
                }
                finally
                {
                    Interlocked.Decrement(ref _Running);
                }
            }

            internal void Release()
            {
                _Gate.TrySetResult(true);
            }

            internal async Task WaitForRunningAsync()
            {
                AssertTrue(await _Started.WaitAsync(TurnTimeoutMs).ConfigureAwait(false), "the turn reached the captain");
            }

            // The prompt of the given turn, counted from 1, once the captain has it.
            internal async Task<string> NextPromptAsync(int number)
            {
                AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(Count() >= number), TurnTimeoutMs).ConfigureAwait(false), "turn " + number + " reached the captain");
                lock (_Lock) return Prompts[number - 1];
            }

            internal async Task WaitForIdleAsync()
            {
                AssertTrue(await AskTestHarness.WaitUntilAsync(async () =>
                {
                    if (Volatile.Read(ref _Running) > 0) return false;
                    ConversationDetail detail = await DetailAsync().ConfigureAwait(false);
                    return detail.ActiveTurn == null && detail.Queue.Count == 0;
                }, TurnTimeoutMs).ConfigureAwait(false), "the conversation went quiet");
            }

            internal async Task<ConversationMessageSendResponse> SendAsync(string text)
            {
                return await OfficeQueueSuite.SendAsync(Client, Conversation.Id, text).ConfigureAwait(false);
            }

            internal Task<HttpResponseMessage> PostAsync(string text)
            {
                return Client.PostAsync("/api/v1/conversations/" + Conversation.Id + "/messages", JsonHelper.ToJsonContent(new { Content = text }));
            }

            internal async Task<ConversationDetail> DetailAsync()
            {
                return await JsonHelper.DeserializeAsync<ConversationDetail>(await Client.GetAsync("/api/v1/conversations/" + Conversation.Id).ConfigureAwait(false)).ConfigureAwait(false);
            }

            public void Dispose()
            {
                Release();
                Client?.Dispose();
                _Started.Dispose();
            }

            private int Count()
            {
                lock (_Lock) return Prompts.Count;
            }
        }

        #endregion
    }
}
