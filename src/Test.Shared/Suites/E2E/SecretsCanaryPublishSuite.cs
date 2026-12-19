namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Net.Http;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-11.4: a registry key that opens nothing goes through a whole release, with a Publisher that repeats it wherever it
    /// can. Afterwards nothing the Admiral keeps, sends or traces holds it in any form, and the uses recorded are the uses granted.
    /// </summary>
    public sealed class SecretsCanaryPublishSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.SecretsCanaryPublish";
        private static readonly string _Encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(ReleaseRig.Canary));

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "A registry key through a whole release", new List<TestCaseDescriptor>
            {
                Case("publish_run", "A Publisher that prints and encodes its key publishes, and the key is in no file, row, answer, broadcast or span", PrintsAsync),
                Case("publish_tool", "A Publisher that gives its key to a tool is stopped for a person, and the request that waits does not hold the key", GivesToToolAsync)
            });
        }

        private static async Task PrintsAsync(ReleaseRig rig, StringBuilder answers)
        {
            bool held = false;
            rig.BeforePublish = async run =>
            {
                held = run.Environment.Values.Contains(ReleaseRig.Canary);
                run.Say("plain " + ReleaseRig.Canary);
                run.Say("encoded " + _Encoded);
                run.Say("{\"key\":\"" + ReleaseRig.Canary + "\"}");
                run.Say(await ReleaseRig.ShellAsync(run, "echo $NPM_TOKEN").ConfigureAwait(false));
            };
            ReleaseRun ended = await rig.RestAsync(await rig.ReleaseAsync().ConfigureAwait(false)).ConfigureAwait(false);
            AssertTrue(held, "the Publisher had the key: " + ended.Message);
            AssertEqual("Completed", ended.State.ToString(), ended.Stage + " " + ended.Message + " " + String.Join("; ", rig.Asked));
            AssertEqual(1, rig.Host.Count("npm release-rig"), "the key worked");

            string publish = (await rig.Server.Server!.Database.Missions.EnumerateAsync().ConfigureAwait(false)).Last(m => m.Title.StartsWith("Publish", StringComparison.Ordinal)).Id;
            List<SecretUse> uses = (await rig.Admin.SecretGrants.ListUsesAsync().ConfigureAwait(false))!.Objects;
            List<SecretGrant> grants = (await rig.Admin.SecretGrants.ListAsync().ConfigureAwait(false))!.Objects;
            AssertEqual("", String.Join(", ", uses.Where(u => u.RunId != publish || !grants.Any(g => g.Id == u.GrantId && g.SecretId == u.SecretId)).Select(u => u.RunId)), "every use is the Publish stage's, under a grant");
            AssertTrue(uses.Count > 0, "and there is one");
            string log = await rig.Server.Client.GetStringAsync("/api/v1/missions/" + publish + "/log").ConfigureAwait(false);
            AssertContains("[REDACTED]", log, "the log shows the mark");
            answers.Append(log);
        }

        private static async Task GivesToToolAsync(ReleaseRig rig, StringBuilder answers)
        {
            bool first = true;
            rig.Server.Settings.Publishing.SettleMinutes = 0;
            rig.BeforePublish = async run =>
            {
                if (!first) return;
                first = false;
                // The run ends while it waits for the person, so its answer may not reach it. What the person decided does, in the next run.
                ScriptedCaptainCall call = await run.CallAsync("create_memory", new { content = "The key is " + ReleaseRig.Canary + " or " + _Encoded, topic = "canary", key = "canary" }).ConfigureAwait(false);
                answers.Append(call.Text);
                if (!call.Text.Contains("A person has to approve it", StringComparison.Ordinal)) rig.Captains.Errors.Enqueue("a Publisher writes no memory on its own: " + call.Text);
                await Task.Delay(Timeout.Infinite, run.Token).ConfigureAwait(false);
            };
            string releaseId = await rig.ReleaseAsync().ConfigureAwait(false);
            DatabaseDriver database = rig.Server.Server!.Database;
            Mission? waits = null;
            await rig.UntilAsync(releaseId, run =>
            {
                waits = run.PublishMissionId == null ? null : database.Missions.ReadAsync(run.PublishMissionId).GetAwaiter().GetResult();
                return waits?.Status == MissionStatusEnum.WaitingForApproval;
            }).ConfigureAwait(false);
            List<Proposal> waiting = (await database.Proposals.EnumerateAsync(new ProposalQuery { TenantId = rig.Repository.Vessel.TenantId }).ConfigureAwait(false)).Objects;
            Proposal asked = waiting.Single(p => p.ToolName == "create_memory");
            AssertContains("[REDACTED]", asked.ArgumentsText, "the mark is where the key was");
            AssertEqual(0, rig.Host.Count("npm release-rig"), "nothing is pushed while it waits");
            answers.Append(JsonHelper.Serialize(asked));

            await rig.Admin.Inbox.AnswerAsync(asked.Id, new InboxAnswerRequest { Option = "deny", Reason = "Publish without a note." }).ConfigureAwait(false);
            // The stopped run held the key, so it is not started again. The release asks the registry at once and starts another.
            await rig.UntilAsync(releaseId, run => run.PublishMissionId != waits!.Id, 40).ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(releaseId).ConfigureAwait(false);
            AssertEqual("Completed", ended.State.ToString(), ended.Stage + " " + ended.Message + " " + String.Join("; ", rig.Asked));
            AssertEqual(1, rig.Host.Count("npm release-rig"), "published once, after the answer");
            List<Mission> published = (await database.Missions.EnumerateAsync().ConfigureAwait(false)).Where(m => m.Title == waits!.Title && m.Id != waits.Id).ToList();
            AssertContains("Publish without a note.", MissionNotes.EffectiveDescription(published.Single()), "the next Publisher knows what the person said, and does not ask again");
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<ReleaseRig, StringBuilder, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + caseId, displayName, async token =>
            {
                if (OperatingSystem.IsWindows()) return;
                ConcurrentQueue<string> spans = new ConcurrentQueue<string>();
                using ActivityListener listener = new ActivityListener
                {
                    ShouldListenTo = source => source.Name.StartsWith("Armada", StringComparison.Ordinal),
                    Sample = (ref ActivityCreationOptions<ActivityContext> options) => ActivitySamplingResult.AllDataAndRecorded,
                    ActivityStopped = span => spans.Enqueue(TextOf(span))
                };
                ActivitySource.AddActivityListener(listener);
                using ReleaseRig rig = await ReleaseRig.StartAsync().ConfigureAwait(false);
                await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
                using WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(rig.Server.Settings.AdmiralPort, rig.Server.Admin.Session).ConfigureAwait(false);
                StringBuilder answers = new StringBuilder();
                await body(rig, answers).ConfigureAwait(false);
                await NowhereAsync(rig, socket, spans, answers, token).ConfigureAwait(false);
            }, tags: new List<string> { TestTags.Negative, TestTags.EndToEnd });
        }

        // Everything the Admiral keeps is below its data directory: database, logs, prompts, docks, artifacts and black box.
        private static async Task NowhereAsync(ReleaseRig rig, WebSocketTestClient socket, ConcurrentQueue<string> spans, StringBuilder answers, CancellationToken token)
        {
            foreach (string list in new[] { "events", "request-history", "secrets", "secret-uses", "artifacts", "memories", "missions", "messages", "publish-intents", "inbox" })
            {
                using HttpResponseMessage page = await rig.Server.Client.PostAsync("/api/v1/" + list + "/enumerate", JsonHelper.ToJsonContent(new { MaxResults = 100 }), token).ConfigureAwait(false);
                AssertEqual(200, (int)page.StatusCode, list);
                answers.Append(await page.Content.ReadAsStringAsync(token).ConfigureAwait(false));
            }

            await Task.Delay(1000, token).ConfigureAwait(false);
            List<string> frames = socket.Received();
            rig.Server.Stop();
            foreach (string form in new[] { ReleaseRig.Canary, _Encoded.TrimEnd('=') })
            {
                AssertFalse(answers.ToString().Contains(form, StringComparison.Ordinal), "an answer shows " + form);
                AssertFalse(frames.Any(f => f.Contains(form, StringComparison.Ordinal)), "a broadcast shows " + form);
                AssertEqual("", String.Join("\n", spans.Where(s => s.Contains(form, StringComparison.Ordinal))), "spans that show " + form);
                AssertEqual("", String.Join(", ", TestTemp.FilesHolding(rig.DataDirectory, form)), "files that hold " + form);
            }

            AssertTrue(spans.Count > 20 && frames.Count > 5, "spans and broadcasts were searched: " + spans.Count + " and " + frames.Count);
        }

        private static string TextOf(Activity span)
        {
            StringBuilder text = new StringBuilder(span.OperationName).Append(' ').Append(span.DisplayName).Append(' ').Append(span.StatusDescription);
            foreach (KeyValuePair<string, object?> tag in span.TagObjects) text.Append(' ').Append(tag.Key).Append('=').Append(tag.Value);
            foreach (ActivityEvent each in span.Events)
                foreach (KeyValuePair<string, object?> tag in each.Tags) text.Append(' ').Append(tag.Key).Append('=').Append(tag.Value);
            return text.ToString();
        }
    }
}
