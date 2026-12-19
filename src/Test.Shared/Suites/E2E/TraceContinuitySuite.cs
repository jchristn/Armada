namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-9.7 end to end: a person asks an executive for a change, a captain on a Harbor makes it, it lands, and a person releases it
    /// to a registry on loopback. All of it is one trace, nothing of it stays open, and no span or log line holds what was said or
    /// the key of the registry.
    /// </summary>
    public sealed class TraceContinuitySuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.TraceContinuity";
        private const string Said = "Please add the quetzalcoatl page before noon";
        private const string Asked = "Write the axolotl paragraph and say what changed";
        private const int TimeoutMs = 90000;

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "One trace from a message to a package", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "message_harbor_publish", "One trace id runs from a person's message through a Harbor to a publish, with nothing left open and nothing said or secret in it",
                    async token => await MessageToPublishAsync().ConfigureAwait(false), new List<string> { TestTags.Positive })
            });
        }

        private static async Task MessageToPublishAsync()
        {
            ConcurrentQueue<Activity> ended = new ConcurrentQueue<Activity>();
            ConcurrentDictionary<string, string> open = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
            using ActivityListener listener = new ActivityListener
            {
                ShouldListenTo = source => source.Name == ArmadaMetrics.MeterName,
                Sample = (ref ActivityCreationOptions<ActivityContext> options) => ActivitySamplingResult.AllDataAndRecorded,
                ActivityStarted = span => open[span.Id!] = span.OperationName + " " + span.TraceId.ToHexString(),
                ActivityStopped = span => { open.TryRemove(span.Id!, out _); ended.Enqueue(span); }
            };
            ActivitySource.AddActivityListener(listener);
            using ReleaseRig rig = await ReleaseRig.StartAsync().ConfigureAwait(false);
            ConcurrentQueue<string> lines = new ConcurrentQueue<string>();
            ConcurrentDictionary<string, bool> named = new ConcurrentDictionary<string, bool>(StringComparer.Ordinal);
            rig.Server.Server!.Components.Logging.MessageLogged += entry =>
            {
                lines.Enqueue(entry.Message + " " + entry.Exception);
                if (RunLogScope.Current?.MissionId != null) named[RunLogScope.Current.MissionId + " " + RunLogScope.Current.LineageId] = true;
            };
            DatabaseDriver db = rig.Server.Server!.Database;
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            string root = TestTemp.NewDirectory("trace-harbor");
            HarborDockSettings docks = new HarborDockSettings { DocksDirectory = Path.Combine(root, "docks"), ReposDirectory = Path.Combine(root, "repos") };
            docks.Repositories.Add(new HarborRepositoryMapping(rig.Repository.Vessel.Name, rig.Repository.WorkingDirectory));

            Captain office = await LiveServerSetup.CreateCaptainAsync(rig.Admin, "trace-office").ConfigureAwait(false);
            Captain builder = await LiveServerSetup.CreateCaptainAsync(rig.Admin, "trace-builder").ConfigureAwait(false);
            object dispatch = new { title = "Add the page", vesselId = rig.Repository.Vessel.Id, missions = new[] { new { title = "Add the page", description = Asked, requestedCaptainId = builder.Id } } };
            int questions = 0;
            // The Harbor does not name the captain, so the folder tells a mission from a turn.
            List<ScriptedCaptainRun> builds = new List<ScriptedCaptainRun>();
            rig.Captains.Otherwise = run =>
            {
                if (run.WorkingDirectory.Contains(Path.GetFileName(root), StringComparison.Ordinal))
                {
                    lock (builds) builds.Add(run);
                    return new ScriptedCaptainScript().CommitFile("page.txt", "a page").SubmitResult("Added the page.");
                }

                bool first = run.Prompt.Contains(Said, StringComparison.Ordinal) && System.Threading.Interlocked.Increment(ref questions) == 1;
                return first ? new ScriptedCaptainScript().Call("dispatch", dispatch).Say("On it.") : new ScriptedCaptainScript().Say("Noted.");
            };
            Employee executive = (await rig.Admin.Executives.CreateAsync(new ExecutiveCreateRequest
            {
                Name = "VP of Product", Template = "VpOfProduct", StartingPoint = ExecutiveStartingPointEnum.Dispatch,
                Reach = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Fleet, rig.Repository.Fleet.Id) }
            }).ConfigureAwait(false))!;

            Mission built;
            using (InProcessHarbor harbor = await InProcessHarbor.ConnectAsync(rig.Server.Server.HarborConnections, "hbr_trace", Constants.DefaultTenantId, null, rig.Captains.RuntimesOf(logging),
                new List<string> { "git", "ClaudeCode" }, logging, null, null, new HarborDockManager(() => docks, logging)).ConfigureAwait(false))
            {
                Conversation conversation = (await rig.Admin.Conversations.CreateAsync(new ConversationCreateRequest { EmployeeId = executive.Id, CaptainId = office.Id, Title = "Trace" }).ConfigureAwait(false))!;
                await rig.Admin.Conversations.SendMessageAsync(conversation.Id, Said).ConfigureAwait(false);
                Mission? found = null;
                bool landed = await LiveServerSetup.WaitUntilAsync(async () =>
                {
                    found = (await db.Missions.EnumerateAsync().ConfigureAwait(false)).FirstOrDefault(m => m.VesselId == rig.Repository.Vessel.Id);
                    // The executive may dispatch and not land, so the person is asked.
                    foreach (Proposal card in await db.Proposals.EnumerateByConversationAsync(Constants.DefaultTenantId, conversation.Id, ProposalStatusEnum.Pending).ConfigureAwait(false))
                        await rig.Admin.Conversations.ApproveProposalAsync(conversation.Id, card.Id).ConfigureAwait(false);
                    return found?.Status == MissionStatusEnum.Complete;
                }, TimeoutMs).ConfigureAwait(false);
                AssertTrue(landed, "the change landed: " + found?.Status + " " + found?.FailureReason + " " + String.Join("; ", rig.Captains.Errors) + " runs " + String.Join(", ", rig.Captains.Runs.Select(r => r.WorkingDirectory))
                    + " messages " + String.Join(" | ", (await rig.Admin.Conversations.EnumerateMessagesAsync(conversation.Id).ConfigureAwait(false))!.Messages.Select(m => m.Role + " " + m.ContentText)));
                built = found!;
                AssertEqual("hbr_trace", built.AssignedHarborId, "a Harbor ran it");
                string trace = TraceIdOf((await db.Lineages.ReadAsync(built.LineageId!).ConfigureAwait(false))!.TraceParent);
                HarborLaunchRequest launch;
                lock (harbor.Runner.Launches) launch = harbor.Runner.Launches.Single(l => l.MissionId == built.Id);
                AssertEqual(trace, TraceIdOf(launch.Environment.GetValueOrDefault(LineageTrace.TraceParentVariable)), "the Harbor was given the trace with the launch");
                AssertEqual(trace, TraceIdOf(builds.Single().Environment.GetValueOrDefault(LineageTrace.TraceParentVariable)), "the process has TRACEPARENT");
            }

            // The captain pushes to one with the key in its environment, and Armada pushes to the other itself.
            await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
            await rig.RegistryAsync(RegistryKindEnum.Oci, true).ConfigureAwait(false);
            string releaseId = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun release = await rig.RestAsync(releaseId).ConfigureAwait(false);
            AssertEqual(ReleaseRunStateEnum.Completed, release.State, release.Message);

            Lineage asked = (await db.Lineages.ReadAsync(built.LineageId!).ConfigureAwait(false))!;
            Lineage shipped = (await db.Lineages.ReadAsync(release.LineageId!).ConfigureAwait(false))!;
            AssertEqual(LineageRootKindEnum.Person, asked.RootKind, "a person began it");
            AssertNotEqual(asked.Id, shipped.Id, "the release is a lineage of its own");
            string id = TraceIdOf(asked.TraceParent);
            AssertEqual(id, TraceIdOf(shipped.TraceParent), "in the trace of the message");

            // Spans of work that just ended may still be on their way.
            string[] wanted = { LineageTrace.RootSpan, TurnTelemetry.SpanName, LineageTrace.AuthoritySpan, LineageTrace.ToolCallSpan, LineageTrace.DispatchSpan, LineageTrace.StageSpan, LineageTrace.LandingSpan, "publish.stage", "publish.push", "vault.deliver" };
            List<Activity> spans = new List<Activity>();
            await LiveServerSetup.WaitUntilAsync(() =>
            {
                spans = ended.Where(s => s.TraceId.ToHexString() == id).ToList();
                return Task.FromResult(wanted.All(name => spans.Any(s => s.OperationName == name)) && !open.Values.Any(v => v.EndsWith(id, StringComparison.Ordinal)));
            }, 15000).ConfigureAwait(false);
            AssertEqual("", String.Join(", ", wanted.Where(name => !spans.Any(s => s.OperationName == name))), "spans the trace lacks; it has " + String.Join(", ", spans.Select(s => s.OperationName).Distinct()));
            AssertEqual("", String.Join(", ", open.Values.Where(v => v.EndsWith(id, StringComparison.Ordinal))), "nothing of the trace is open");
            AssertTrue(spans.Any(s => s.OperationName == LineageTrace.StageSpan && Equals(s.GetTagItem("armada.mission.id"), built.Id)), "the stage names its mission");

            AssertTrue(named.ContainsKey(built.Id + " " + built.LineageId), "log lines of the mission name it and its lineage: " + String.Join(", ", named.Keys));
            foreach (string secret in new[] { Said, Asked, "quetzalcoatl", "axolotl", ReleaseRig.Canary })
            {
                AssertEqual("", String.Join(", ", ended.Where(s => TextOf(s).Contains(secret, StringComparison.OrdinalIgnoreCase)).Select(s => s.OperationName).Distinct()), "spans that hold '" + secret + "'");
                AssertEqual("", String.Join("\n", lines.Where(l => l.Contains(secret, StringComparison.OrdinalIgnoreCase))), "log lines that hold '" + secret + "'");
            }
        }

        private static string TraceIdOf(string? traceParent)
        {
            ActivityContext? context = LineageTrace.Parse(traceParent);
            AssertTrue(context.HasValue, "a trace context, and not '" + traceParent + "'");
            return context!.Value.TraceId.ToHexString();
        }

        private static string TextOf(Activity span)
        {
            return span.DisplayName + "\n" + span.StatusDescription + "\n" + String.Join("\n", span.TagObjects.Select(t => t.Key + "=" + t.Value))
                + "\n" + String.Join("\n", span.Events.Select(e => e.Name + " " + String.Join(" ", e.Tags.Select(t => t.Key + "=" + t.Value)))) + "\n" + String.Join("\n", span.Baggage.Select(b => b.Key + "=" + b.Value));
        }
    }
}
