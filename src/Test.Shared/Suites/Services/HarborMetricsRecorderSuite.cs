namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What the Admiral records for the Harbor metrics as the link reports it (HarborMetricsRecorder through
    /// HarborConnectionManager): the job lifecycle (launch, start, first output, exit, stop, refused launch, lost on
    /// reconnect), heartbeat acknowledgements and per-minute samples, link transitions with the reconnect grace, the
    /// startup reconciliation, and a real HarborLinkClient measuring round trips and counting reconnects across sessions.
    /// </summary>
    public sealed class HarborMetricsRecorderSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.HarborMetricsRecorder";
        private static readonly DateTime _Start = new DateTime(2026, 10, 8, 12, 0, 10, DateTimeKind.Utc);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("protocol_roundtrip", "Heartbeat link-health fields and heartbeatAck survive the wire format", TestTags.Positive, () =>
            {
                HarborHeartbeat heartbeat = new HarborHeartbeat { LiveJobIds = new List<string> { "j1" }, Sequence = 9, LastRoundTripMs = 42, ReconnectCount = 3, LastReconnectUtc = _Start };
                HarborHeartbeat? back = HarborProtocol.Deserialize(HarborProtocol.Serialize(heartbeat)) as HarborHeartbeat;
                AssertNotNull(back, "heartbeat");
                AssertEqual((long?)9, back!.Sequence);
                AssertEqual((long?)42, back.LastRoundTripMs);
                AssertEqual((int?)3, back.ReconnectCount);
                AssertEqual((DateTime?)_Start, back.LastReconnectUtc?.ToUniversalTime());

                HarborHeartbeatAck? ack = HarborProtocol.Deserialize(HarborProtocol.Serialize(new HarborHeartbeatAck { Sequence = 9 })) as HarborHeartbeatAck;
                AssertNotNull(ack, "ack");
                AssertEqual(9L, ack!.Sequence);

                HarborHeartbeat? legacy = HarborProtocol.Deserialize("{\"type\":\"heartbeat\",\"liveJobIds\":[]}") as HarborHeartbeat;
                AssertNotNull(legacy, "a heartbeat without the new fields");
                AssertNull(legacy!.Sequence, "no sequence from an older Harbor");
                return Task.CompletedTask;
            }));

            cases.Add(CaseAsync("job_lifecycle", "A launch is recorded and updated through start, first output, and exit; a stop and a refused launch are told apart", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ManualUtcClock clock = new ManualUtcClock(_Start);
                HarborConnectionManager manager = CreateManager(testDb.Driver, clock, out HarborMetricsRecorder _);
                await manager.OnHandshakeAsync(Handshake("hbr_life"), "ten_life", "usr_life", NoopSend).ConfigureAwait(false);

                await manager.LaunchAsync("hbr_life", Launch("job_ok", HarborJobKindEnum.Mission, "ClaudeCode"), new RecordingHarborJobListener()).ConfigureAwait(false);
                HarborJobRecord? launched = await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_ok").ConfigureAwait(false);
                AssertNotNull(launched, "recorded at launch");
                AssertEqual(HarborJobOutcomeEnum.Running, launched!.Outcome);
                AssertEqual("ten_life", launched.TenantId, "the link's tenant");
                AssertEqual(HarborJobKindEnum.Mission, launched.Kind);
                AssertEqual("msn_job_ok", launched.MissionId);

                clock.Advance(TimeSpan.FromSeconds(2));
                await manager.OnMessageAsync("hbr_life", new HarborStarted { JobId = "job_ok", ProcessId = 10 }).ConfigureAwait(false);
                clock.Advance(TimeSpan.FromSeconds(3));
                await manager.OnMessageAsync("hbr_life", new HarborOutput { JobId = "job_ok", Data = "hi" }).ConfigureAwait(false);
                clock.Advance(TimeSpan.FromSeconds(1));
                await manager.OnMessageAsync("hbr_life", new HarborOutput { JobId = "job_ok", Data = "more" }).ConfigureAwait(false);
                clock.Advance(TimeSpan.FromSeconds(10));
                await manager.OnMessageAsync("hbr_life", new HarborExited { JobId = "job_ok", ExitCode = 0, DurationMs = 15500, TimeToFirstTokenMs = 4900 }).ConfigureAwait(false);

                HarborJobRecord done = (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_ok").ConfigureAwait(false))!;
                AssertEqual(HarborJobOutcomeEnum.Succeeded, done.Outcome);
                AssertEqual((DateTime?)_Start.AddSeconds(2), done.StartedUtc, "started");
                AssertEqual((DateTime?)_Start.AddSeconds(5), done.FirstOutputUtc, "first output kept, later output ignored");
                AssertEqual((DateTime?)_Start.AddSeconds(16), done.EndedUtc, "ended");
                AssertEqual((long?)4900, done.TimeToFirstOutputMs, "the Harbor's measure wins");
                AssertEqual((long?)15500, done.DurationMs);
                AssertEqual((int?)0, done.ExitCode);

                await manager.LaunchAsync("hbr_life", Launch("job_stop", HarborJobKindEnum.AskTurn, "Codex"), new RecordingHarborJobListener()).ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_life", new HarborStarted { JobId = "job_stop", ProcessId = 11 }).ConfigureAwait(false);
                clock.Advance(TimeSpan.FromSeconds(4));
                await manager.KillJobAsync("hbr_life", "job_stop", 100).ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_life", new HarborExited { JobId = "job_stop", ExitCode = 137 }).ConfigureAwait(false);
                HarborJobRecord stopped = (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_stop").ConfigureAwait(false))!;
                AssertEqual(HarborJobOutcomeEnum.Stopped, stopped.Outcome, "a stop on request is not a failure");
                AssertTrue(stopped.StopRequested, "stop flag");
                AssertEqual((long?)4000, stopped.DurationMs, "duration from the Admiral's clock when the Harbor reports none");
                AssertNull(stopped.TimeToFirstOutputMs, "no output");

                await manager.LaunchAsync("hbr_life", Launch("job_refused", HarborJobKindEnum.AskTurn, "Gemini"), new RecordingHarborJobListener()).ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_life", new HarborError { JobId = "job_refused", Message = "no gemini here" }).ConfigureAwait(false);
                HarborJobRecord refused = (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_refused").ConfigureAwait(false))!;
                AssertEqual(HarborJobOutcomeEnum.Failed, refused.Outcome, "a refused launch fails");
                AssertNotNull(refused.EndedUtc, "and ends");

                await manager.LaunchAsync("hbr_life", Launch("job_bad", HarborJobKindEnum.Mission, "ClaudeCode"), new RecordingHarborJobListener()).ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_life", new HarborExited { JobId = "job_bad", ExitCode = 2 }).ConfigureAwait(false);
                AssertEqual(HarborJobOutcomeEnum.Failed, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_bad").ConfigureAwait(false))!.Outcome, "non-zero exit fails");
            }));

            cases.Add(CaseAsync("stop_intent_is_durable_before_delivery", "A lost stop persists intent before send and a fresh recorder recognizes the eventual exit", TestTags.Reliability, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ManualUtcClock clock = new ManualUtcClock(_Start);
                HarborConnectionManager manager = CreateManager(db.Driver, clock, out _);
                bool sawDurableIntent = false;
                await manager.OnHandshakeAsync(Handshake("hbr_stop_durable"), null, null, async (message, token) =>
                {
                    if (message is HarborKillRequest)
                    {
                        HarborJobRecord record = (await db.Driver.HarborJobs.ReadByJobIdAsync("job_stop_durable").ConfigureAwait(false))!;
                        sawDurableIntent = record.StopRequested && !record.EndedUtc.HasValue;
                    }
                }).ConfigureAwait(false);
                await manager.LaunchAsync("hbr_stop_durable", Launch("job_stop_durable", HarborJobKindEnum.Mission, "Codex"), new RecordingHarborJobListener()).ConfigureAwait(false);
                bool timedOut = false;
                try { await manager.StopJobAndConfirmAsync("hbr_stop_durable", "job_stop_durable", TimeSpan.FromSeconds(1)).ConfigureAwait(false); }
                catch (TimeoutException) { timedOut = true; }
                AssertTrue(timedOut);
                AssertTrue(sawDurableIntent, "Stop intent must survive an Admiral restart immediately after transport send.");
                HarborConnectionManager restarted = CreateManager(db.Driver, clock, out _);
                await restarted.OnMessageAsync("hbr_stop_durable", new HarborExited { JobId = "job_stop_durable", ExitCode = 137 }).ConfigureAwait(false);
                HarborJobRecord ended = (await db.Driver.HarborJobs.ReadByJobIdAsync("job_stop_durable").ConfigureAwait(false))!;
                AssertTrue(ended.StopRequested);
                AssertEqual(HarborJobOutcomeEnum.Stopped, ended.Outcome);
            }));

            cases.Add(CaseAsync("durable_job_owner_controls_lifecycle_after_restart", "A cache-miss lifecycle event must match durable Harbor ownership before changing metrics", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ManualUtcClock clock = new ManualUtcClock(_Start);
                HarborConnectionManager manager = CreateManager(testDb.Driver, clock, out HarborMetricsRecorder recorder);
                await manager.OnHandshakeAsync(Handshake("hbr_durable_owner"), null, null, NoopSend).ConfigureAwait(false);
                await manager.OnHandshakeAsync(Handshake("hbr_durable_other"), null, null, NoopSend).ConfigureAwait(false);
                // The row survives a server restart; no in-memory listener/owner has been restored yet.
                await recorder.JobRecords.StoreLaunchAsync("hbr_durable_owner", null, Launch("job_durable_owner", HarborJobKindEnum.Mission, "ClaudeCode")).ConfigureAwait(false);
                AssertEqual(0, manager.OwnedJobIds("hbr_durable_owner").Count);
                await manager.OnMessageAsync("hbr_durable_other", new HarborStarted { JobId = "job_durable_owner", ProcessId = 111 }).ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_durable_other", new HarborOutput { JobId = "job_durable_owner", Stream = HarborOutputStreamEnum.Stdout, Data = "foreign" }).ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_durable_other", new HarborError { JobId = "job_durable_owner", Message = "foreign" }).ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_durable_other", new HarborExited { JobId = "job_durable_owner", ExitCode = 0 }).ConfigureAwait(false);
                HarborJobRecord untouched = (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_durable_owner").ConfigureAwait(false))!;
                AssertNull(untouched.StartedUtc);
                AssertNull(untouched.EndedUtc);
                AssertEqual(HarborJobOutcomeEnum.Running, untouched.Outcome);
                await manager.OnMessageAsync("hbr_durable_owner", new HarborStarted { JobId = "job_durable_owner", ProcessId = 111 }).ConfigureAwait(false);
                clock.Advance(TimeSpan.FromSeconds(2));
                await manager.OnMessageAsync("hbr_durable_owner", new HarborExited { JobId = "job_durable_owner", ExitCode = 0 }).ConfigureAwait(false);
                HarborJobRecord ended = (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_durable_owner").ConfigureAwait(false))!;
                AssertNotNull(ended.StartedUtc);
                AssertNotNull(ended.EndedUtc);
                AssertEqual(HarborJobOutcomeEnum.Succeeded, ended.Outcome);
                AssertNull(ended.TimeToFirstOutputMs, "Foreign output must not contaminate durable timing metrics.");
            }));

            cases.Add(CaseAsync("held_jobs", "A Harbor is told which of its jobs a freeze holds, and that they are free again after the release", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                LoggingModule logging = LocalLogging.Create();
                HarborConnectionManager manager = CreateManager(testDb.Driver, new ManualUtcClock(_Start), out HarborMetricsRecorder _);
                manager.HeldJobs = new HarborHeldJobs(testDb.Driver, logging);
                ConcurrentQueue<HarborMessage> sent = new ConcurrentQueue<HarborMessage>();
                await manager.OnHandshakeAsync(Handshake("hbr_held"), null, null, (message, token) => { sent.Enqueue(message); return Task.CompletedTask; }).ConfigureAwait(false);
                Lineage frozen = await testDb.Driver.Lineages.CreateAsync(new Lineage { TenantId = Armada.Core.Constants.DefaultTenantId }).ConfigureAwait(false);
                Lineage open = await testDb.Driver.Lineages.CreateAsync(new Lineage { TenantId = Armada.Core.Constants.DefaultTenantId }).ConfigureAwait(false);
                await manager.LaunchAsync("hbr_held", new HarborLaunchRequest { JobId = "job_frozen", Runtime = "Codex", JobKind = "Consult", LineageId = frozen.Id }, new RecordingHarborJobListener()).ConfigureAwait(false);
                await manager.LaunchAsync("hbr_held", new HarborLaunchRequest { JobId = "job_open", Runtime = "Codex", LineageId = open.Id }, new RecordingHarborJobListener()).ConfigureAwait(false);
                FreezeRegistry freezes = new FreezeRegistry(testDb.Driver, logging);
                Freeze freeze = await freezes.PlaceAsync(new Freeze { TenantId = Armada.Core.Constants.DefaultTenantId, Scope = FreezeScopeEnum.Lineage, ScopeId = frozen.Id, Reason = "Look at this first" }).ConfigureAwait(false);

                List<string> live = new List<string> { "job_frozen", "job_open" };
                await manager.OnMessageAsync("hbr_held", new HarborHeartbeat { Sequence = 1, LiveJobIds = live }).ConfigureAwait(false);
                AssertNull(sent.OfType<HarborHeartbeatAck>().Last().HeldJobIds, "the first acknowledgement does not wait for the lookup");
                await manager.OnMessageAsync("hbr_held", new HarborHeartbeat { Sequence = 2, LiveJobIds = live }).ConfigureAwait(false);
                HarborHeartbeatAck ack = (HarborHeartbeatAck)HarborProtocol.Deserialize(HarborProtocol.Serialize(sent.OfType<HarborHeartbeatAck>().Last()))!;
                AssertEqual("job_frozen", ack.HeldJobIds?.Single(), "only the job of the frozen lineage");

                HarborJobState state = new HarborJobState();
                state.AddLiveJob(HarborJobInfo.FromLaunch(new HarborLaunchRequest { JobId = "job_frozen", JobKind = "Consult", Display = new HarborLaunchDisplay { AskQuestion = "Which port?" } }, _Start));
                state.AddLiveJob(HarborJobInfo.FromLaunch(new HarborLaunchRequest { JobId = "job_open" }, _Start));
                state.SetHeld(ack.HeldJobIds!);
                HarborRunningJobView held = HarborRunningJobView.From(state.LiveJobs().Single(j => j.JobId == "job_frozen"), _Start, null);
                AssertEqual("Consult: \"Which port?\"", held.Title);
                AssertContains("freeze", held.Held);
                AssertNull(HarborRunningJobView.From(state.LiveJobs().Single(j => j.JobId == "job_open"), _Start, null).Held);

                await freezes.ReleaseAsync(freeze, null, null, "fine").ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_held", new HarborHeartbeat { Sequence = 3, LiveJobIds = live }).ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_held", new HarborHeartbeat { Sequence = 4, LiveJobIds = live }).ConfigureAwait(false);
                ack = sent.OfType<HarborHeartbeatAck>().Last();
                AssertEqual(0, ack.HeldJobIds?.Count, "released");
                state.SetHeld(ack.HeldJobIds!);
                AssertFalse(state.LiveJobs().Any(j => j.Held));
                AssertEqual((bool?)false, ack.AllWorkHeld, "a frozen lineage is not everything");

                await freezes.PlaceAsync(new Freeze { TenantId = Armada.Core.Constants.DefaultTenantId, Scope = FreezeScopeEnum.Tenant, Reason = "Stop" }).ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_held", new HarborHeartbeat { Sequence = 5 }).ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_held", new HarborHeartbeat { Sequence = 6 }).ConfigureAwait(false);
                AssertEqual((bool?)true, sent.OfType<HarborHeartbeatAck>().Last().AllWorkHeld, "also while nothing runs");
                AssertEqual(frozen.Id, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_frozen").ConfigureAwait(false))!.LineageId, "the record names the work of the launch");
            }));

            cases.Add(CaseAsync("heartbeat_ack_and_samples", "A sequenced heartbeat is acknowledged; heartbeats become one sample per minute", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ManualUtcClock clock = new ManualUtcClock(_Start);
                HarborConnectionManager manager = CreateManager(testDb.Driver, clock, out HarborMetricsRecorder recorder);
                ConcurrentQueue<HarborMessage> sent = new ConcurrentQueue<HarborMessage>();
                await manager.OnHandshakeAsync(Handshake("hbr_hb"), null, null, (message, token) => { sent.Enqueue(message); return Task.CompletedTask; }).ConfigureAwait(false);

                await manager.OnMessageAsync("hbr_hb", new HarborHeartbeat { Sequence = 5, LastRoundTripMs = 40, ReconnectCount = 1, LastReconnectUtc = _Start.AddMinutes(-3) }).ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_hb", new HarborHeartbeat()).ConfigureAwait(false);
                List<HarborHeartbeatAck> acks = sent.OfType<HarborHeartbeatAck>().ToList();
                AssertEqual(1, acks.Count, "only the sequenced heartbeat is acknowledged");
                AssertEqual(5L, acks[0].Sequence);
                AssertEqual(0, (await testDb.Driver.HarborLinkSamples.EnumerateAsync("hbr_hb", _Start.AddHours(-1), _Start.AddHours(1)).ConfigureAwait(false)).Count, "the minute is still open");

                clock.Advance(TimeSpan.FromMinutes(1));
                await manager.OnMessageAsync("hbr_hb", new HarborHeartbeat { Sequence = 6, LastRoundTripMs = 60 }).ConfigureAwait(false);
                List<HarborLinkSample> samples = await testDb.Driver.HarborLinkSamples.EnumerateAsync("hbr_hb", _Start.AddHours(-1), _Start.AddHours(1)).ConfigureAwait(false);
                AssertEqual(1, samples.Count, "the first minute is written when the next begins");
                AssertEqual(new DateTime(2026, 10, 8, 12, 0, 0, DateTimeKind.Utc), samples[0].BucketStartUtc);
                AssertEqual(2, samples[0].HeartbeatCount);
                AssertEqual(1, samples[0].RoundTripCount);
                AssertEqual(40L, samples[0].RoundTripTotalMs);
                AssertEqual((long?)40, samples[0].RoundTripMaxMs);
                AssertEqual((int?)1, samples[0].ReconnectCount);

                clock.Advance(TimeSpan.FromMinutes(1));
                await recorder.SweepAsync().ConfigureAwait(false);
                HarborLinkSample? latest = await testDb.Driver.HarborLinkSamples.ReadLatestAsync("hbr_hb").ConfigureAwait(false);
                AssertEqual(new DateTime(2026, 10, 8, 12, 1, 0, DateTimeKind.Utc), latest!.BucketStartUtc, "the sweep writes an idle minute");
                AssertEqual(60L, latest.RoundTripTotalMs);
            }));

            cases.Add(CaseAsync("link_events_and_grace", "Connect, close, and a close past the reconnect grace are recorded as link events", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ManualUtcClock clock = new ManualUtcClock(_Start);
                HarborConnectionManager manager = CreateManager(testDb.Driver, clock, out HarborMetricsRecorder recorder);
                await manager.OnHandshakeAsync(Handshake("hbr_link"), null, null, NoopSend).ConfigureAwait(false);
                clock.Advance(TimeSpan.FromMinutes(5));
                await manager.OnDisconnectedAsync("hbr_link").ConfigureAwait(false);

                clock.Advance(TimeSpan.FromSeconds(30));
                await recorder.SweepAsync().ConfigureAwait(false);
                List<HarborLinkEvent> events = await Events(testDb.Driver, "hbr_link").ConfigureAwait(false);
                AssertEqual(2, events.Count, "no disconnect inside the grace");
                AssertEqual(HarborLinkEventTypeEnum.Connected, events[0].EventType);
                AssertEqual(HarborLinkEventTypeEnum.Reconnecting, events[1].EventType);
                AssertEqual(_Start.AddMinutes(5), events[1].OccurredUtc);

                clock.Advance(TimeSpan.FromSeconds(30));
                await recorder.SweepAsync().ConfigureAwait(false);
                await recorder.SweepAsync().ConfigureAwait(false);
                events = await Events(testDb.Driver, "hbr_link").ConfigureAwait(false);
                AssertEqual(3, events.Count, "one disconnect after the grace");
                AssertEqual(HarborLinkEventTypeEnum.Disconnected, events[2].EventType);
                AssertEqual(_Start.AddMinutes(5).AddSeconds(45), events[2].OccurredUtc, "at the end of the grace");

                await manager.OnHandshakeAsync(Handshake("hbr_link"), null, null, NoopSend).ConfigureAwait(false);
                await manager.OnDisconnectedAsync("hbr_link").ConfigureAwait(false);
                await manager.OnHandshakeAsync(Handshake("hbr_link"), null, null, NoopSend).ConfigureAwait(false);
                clock.Advance(TimeSpan.FromMinutes(5));
                await recorder.SweepAsync().ConfigureAwait(false);
                events = await Events(testDb.Driver, "hbr_link").ConfigureAwait(false);
                AssertEqual(HarborLinkEventTypeEnum.Connected, events[events.Count - 1].EventType, "a quick reconnect cancels the pending disconnect");
                AssertEqual(1, events.Count(e => e.EventType == HarborLinkEventTypeEnum.Disconnected), "still one disconnect");
            }));

            cases.Add(CaseAsync("lost_jobs_on_reconnect", "Jobs from an earlier link missing from the first heartbeat after a reconnect are lost; a later exit wins", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ManualUtcClock clock = new ManualUtcClock(_Start);
                HarborConnectionManager manager = CreateManager(testDb.Driver, clock, out HarborMetricsRecorder _);
                await manager.OnHandshakeAsync(Handshake("hbr_lost"), null, null, NoopSend).ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_lost", new HarborHeartbeat()).ConfigureAwait(false);
                await manager.LaunchAsync("hbr_lost", Launch("job_gone", HarborJobKindEnum.Mission, "ClaudeCode"), new RecordingHarborJobListener()).ConfigureAwait(false);
                await manager.LaunchAsync("hbr_lost", Launch("job_alive", HarborJobKindEnum.Mission, "ClaudeCode"), new RecordingHarborJobListener()).ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_lost", new HarborHeartbeat { LiveJobIds = new List<string>() }).ConfigureAwait(false);
                AssertEqual(HarborJobOutcomeEnum.Running, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_gone").ConfigureAwait(false))!.Outcome, "later heartbeats on the same link settle nothing");

                clock.Advance(TimeSpan.FromSeconds(20));
                await manager.OnDisconnectedAsync("hbr_lost").ConfigureAwait(false);
                clock.Advance(TimeSpan.FromSeconds(5));
                await manager.OnHandshakeAsync(Handshake("hbr_lost"), null, null, NoopSend).ConfigureAwait(false);
                await manager.LaunchAsync("hbr_lost", Launch("job_new", HarborJobKindEnum.AskTurn, "ClaudeCode"), new RecordingHarborJobListener()).ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_lost", new HarborHeartbeat { LiveJobIds = new List<string> { "job_alive" } }).ConfigureAwait(false);

                AssertEqual(HarborJobOutcomeEnum.Lost, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_gone").ConfigureAwait(false))!.Outcome, "missing after the reconnect");
                AssertEqual(HarborJobOutcomeEnum.Running, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_alive").ConfigureAwait(false))!.Outcome, "still running on the Harbor");
                AssertEqual(HarborJobOutcomeEnum.Running, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_new").ConfigureAwait(false))!.Outcome, "launched on this link");

                await manager.OnMessageAsync("hbr_lost", new HarborExited { JobId = "job_gone", ExitCode = 0 }).ConfigureAwait(false);
                AssertEqual(HarborJobOutcomeEnum.Succeeded, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_gone").ConfigureAwait(false))!.Outcome, "a late exit wins");
            }));

            cases.Add(CaseAsync("startup_reconcile", "At startup an open link is closed at its last heartbeat and a pending reconnect at the end of its grace", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                await db.Harbors.CreateAsync(new Harbor { Id = "hbr_open", Name = "Open", LastSeenUtc = _Start.AddMinutes(7) }).ConfigureAwait(false);
                await db.HarborLinkEvents.CreateAsync(new HarborLinkEvent { HarborId = "hbr_open", EventType = HarborLinkEventTypeEnum.Connected, OccurredUtc = _Start }).ConfigureAwait(false);
                await db.HarborLinkEvents.CreateAsync(new HarborLinkEvent { HarborId = "hbr_closing", EventType = HarborLinkEventTypeEnum.Reconnecting, OccurredUtc = _Start }).ConfigureAwait(false);
                await db.HarborLinkEvents.CreateAsync(new HarborLinkEvent { HarborId = "hbr_down", EventType = HarborLinkEventTypeEnum.Disconnected, OccurredUtc = _Start }).ConfigureAwait(false);

                HarborMetricsRecorder recorder = new HarborMetricsRecorder(db, Quiet(), new HarborServerSettings(), () => _Start.AddHours(1));
                AssertEqual(2, await recorder.ReconcileOnStartupAsync().ConfigureAwait(false), "two links left open");

                HarborLinkEvent? open = await db.HarborLinkEvents.ReadLatestBeforeAsync("hbr_open", DateTime.MaxValue).ConfigureAwait(false);
                AssertEqual(HarborLinkEventTypeEnum.Disconnected, open!.EventType);
                AssertEqual(_Start.AddMinutes(7), open.OccurredUtc, "at the last heartbeat");
                HarborLinkEvent? closing = await db.HarborLinkEvents.ReadLatestBeforeAsync("hbr_closing", DateTime.MaxValue).ConfigureAwait(false);
                AssertEqual(_Start.AddSeconds(45), closing!.OccurredUtc, "at the end of the grace");
                AssertEqual(0, await recorder.ReconcileOnStartupAsync().ConfigureAwait(false), "idempotent");
            }));

            cases.Add(CaseAsync("link_client_rtt_and_reconnects", "A HarborLinkClient times acknowledged heartbeats and reports reconnects across sessions", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborService harbors = new HarborService(testDb.Driver, Quiet());
                HarborConnectionManager manager = new HarborConnectionManager(harbors, Quiet(), null);
                HarborMetricsRecorder recorder = new HarborMetricsRecorder(testDb.Driver, Quiet(), new HarborServerSettings());
                manager.Metrics = recorder;
                HarborLinkStatistics statistics = new HarborLinkStatistics();

                HarborLinkClient first = NewClient(statistics);
                using (CancellationTokenSource firstSession = new CancellationTokenSource())
                {
                    Task run = first.RunSessionAsync(new LoopbackHarborTransport(manager, "hbr_rtt", null, null), firstSession.Token);
                    bool measured = await AskTestHarness.WaitUntilAsync(() => Task.FromResult(first.LastRoundTripMs.HasValue), 10000).ConfigureAwait(false);
                    AssertTrue(measured, "the first session measures a round trip");
                    AssertTrue(first.LastRoundTripMs!.Value >= 0, "non-negative");
                    AssertEqual(0, statistics.ReconnectCount, "the first session is not a reconnect");
                    firstSession.Cancel();
                    try { await run.ConfigureAwait(false); } catch (OperationCanceledException) { }
                }

                // The loopback transport reports the close when the session ends; a repeated close is not another drop.
                await manager.OnDisconnectedAsync("hbr_rtt").ConfigureAwait(false);

                HarborLinkClient second = NewClient(statistics);
                using (CancellationTokenSource secondSession = new CancellationTokenSource())
                {
                    Task run = second.RunSessionAsync(new LoopbackHarborTransport(manager, "hbr_rtt", null, null), secondSession.Token);
                    bool reported = await AskTestHarness.WaitUntilAsync(async () =>
                    {
                        await recorder.FlushAsync().ConfigureAwait(false);
                        List<HarborLinkSample> samples = await testDb.Driver.HarborLinkSamples.EnumerateAsync("hbr_rtt", DateTime.UtcNow.AddHours(-1), DateTime.UtcNow.AddHours(1)).ConfigureAwait(false);
                        return samples.Any(s => s.ReconnectCount == 1 && s.LastReconnectUtc.HasValue && s.RoundTripCount > 0);
                    }, 10000).ConfigureAwait(false);
                    AssertTrue(reported, "the second session's heartbeats report one reconnect and a round trip");
                    AssertEqual(1, statistics.ReconnectCount);
                    AssertEqual(2, statistics.AcceptedSessions);
                    secondSession.Cancel();
                    try { await run.ConfigureAwait(false); } catch (OperationCanceledException) { }
                }

                List<HarborLinkEvent> events = await Events(testDb.Driver, "hbr_rtt").ConfigureAwait(false);
                AssertEqual("Connected,Reconnecting,Connected,Reconnecting", String.Join(",", events.Select(e => e.EventType.ToString())), "one event per transition");
            }));

            cases.Add(CaseAsync("launch_row_failure_sends_nothing", "A launch whose job row the database refuses is not sent: nothing is tracked, and the failure proves that no agent started", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborConnectionManager manager = CreateManager(testDb.Driver, new ManualUtcClock(_Start), out HarborMetricsRecorder _);
                ConcurrentQueue<HarborMessage> sent = new ConcurrentQueue<HarborMessage>();
                await manager.OnHandshakeAsync(Handshake("hbr_refuse"), null, null, (message, token) => { sent.Enqueue(message); return Task.CompletedTask; }).ConfigureAwait(false);

                await using HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, "INSERT").ConfigureAwait(false);
                Exception? refused = null;
                try { await manager.LaunchAsync("hbr_refuse", Launch("job_refused", HarborJobKindEnum.Mission, "ClaudeCode"), new RecordingHarborJobListener()).ConfigureAwait(false); }
                catch (Exception e) { refused = e; }
                AssertEqual(0, sent.Count, "no launch message reached the Harbor");
                AssertNotNull(refused, "the caller learns that the launch was not sent");
                AssertTrue(LaunchEvidence.ProvesNotStarted(refused!), "nothing was sent, so nothing started");
                AssertContains("harbor job refused", refused!.Message, "the reason is the database's");
                AssertFalse(manager.IsJobTracked("job_refused"), "no listener stays");
                AssertEqual(0, manager.OwnedJobIds("hbr_refuse").Count, "no owner stays");

                await fault.LiftAsync().ConfigureAwait(false);
                await manager.LaunchAsync("hbr_refuse", Launch("job_refused", HarborJobKindEnum.Mission, "ClaudeCode"), new RecordingHarborJobListener()).ConfigureAwait(false);
                AssertEqual(1, sent.OfType<HarborLaunchRequest>().Count(), "one launch in all: the recorder does see a launch that is sent");
                AssertNull((await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_refused").ConfigureAwait(false))!.EndedUtc);
            }));

            cases.Add(CaseAsync("stop_is_sent_when_its_intent_cannot_be_stored", "A stop reaches the Harbor although the database refuses the intent, and the exit still counts as stopped", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborConnectionManager manager = CreateManager(testDb.Driver, new ManualUtcClock(_Start), out HarborMetricsRecorder _);
                ConcurrentQueue<HarborMessage> sent = new ConcurrentQueue<HarborMessage>();
                await manager.OnHandshakeAsync(Handshake("hbr_stop"), null, null, (message, token) => { sent.Enqueue(message); return Task.CompletedTask; }).ConfigureAwait(false);
                await manager.LaunchAsync("hbr_stop", Launch("job_stop", HarborJobKindEnum.Mission, "ClaudeCode"), new RecordingHarborJobListener()).ConfigureAwait(false);

                await using HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, "UPDATE").ConfigureAwait(false);
                await manager.KillJobAsync("hbr_stop", "job_stop", 1000).ConfigureAwait(false);
                AssertEqual("job_stop", sent.OfType<HarborKillRequest>().Single().JobId, "the stop was sent once");

                await fault.LiftAsync().ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_stop", new HarborExited { JobId = "job_stop", ExitCode = 137 }).ConfigureAwait(false);
                HarborJobRecord row = (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_stop").ConfigureAwait(false))!;
                AssertEqual(HarborJobOutcomeEnum.Stopped, row.Outcome, "the intent noted in memory was kept for the exit");
            }));

            cases.Add(CaseAsync("tracked_job_without_a_row_gets_one_at_its_exit", "The exit of a tracked job that has no row is stored with a new row", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborConnectionManager manager = CreateManager(testDb.Driver, new ManualUtcClock(_Start), out HarborMetricsRecorder _);
                await manager.OnHandshakeAsync(Handshake("hbr_rowless"), "ten_rowless", null, NoopSend).ConfigureAwait(false);
                RecordingHarborJobListener listener = new RecordingHarborJobListener();
                await manager.LaunchAsync("hbr_rowless", Launch("job_rowless", HarborJobKindEnum.Mission, "ClaudeCode"), listener).ConfigureAwait(false);
                AssertEqual(1, await testDb.Driver.HarborJobs.DeleteByHarborAsync("hbr_rowless").ConfigureAwait(false));

                await manager.OnMessageAsync("hbr_rowless", new HarborExited { JobId = "job_rowless", ExitCode = 4, DurationMs = 5000 }).ConfigureAwait(false);
                HarborJobRecord? row = await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_rowless").ConfigureAwait(false);
                AssertNotNull(row, "a row was stored");
                AssertEqual("hbr_rowless", row!.HarborId);
                AssertEqual("ten_rowless", row.TenantId);
                AssertEqual((int?)4, row.ExitCode);
                AssertEqual(_Start, row.EndedUtc!.Value.ToUniversalTime());
                AssertEqual(_Start.AddSeconds(-5), row.LaunchedUtc.ToUniversalTime());
                AssertEqual((int?)4, listener.ExitCode);

                await manager.OnMessageAsync("hbr_rowless", new HarborExited { JobId = "job_never_known", ExitCode = 0 }).ConfigureAwait(false);
                AssertNull(await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_never_known").ConfigureAwait(false), "a job that is neither tracked nor stored gets none");
            }));

            cases.Add(CaseAsync("exit_write_is_repeated_and_bounded", "An exit is written again after a refused try; the tries end at three, or at the deadline", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborJobRecordService records = new HarborJobRecordService(testDb.Driver, Quiet()) { ExitRetryDelay = TimeSpan.FromSeconds(1) };
                await records.StoreLaunchAsync("hbr_tries", null, Launch("job_tries", HarborJobKindEnum.Mission, "ClaudeCode")).ConfigureAwait(false);

                await using (HarborJobTableFault brief = await HarborJobTableFault.StartAsync(testDb, "UPDATE").ConfigureAwait(false))
                {
                    Task store = records.StoreExitAsync("hbr_tries", null, new HarborExited { JobId = "job_tries", ExitCode = 0 });
                    await Task.Delay(300).ConfigureAwait(false);
                    AssertFalse(store.IsCompleted, "the first try was refused and another follows");
                    await brief.LiftAsync().ConfigureAwait(false);
                    await store.ConfigureAwait(false);
                }

                AssertEqual((int?)0, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_tries").ConfigureAwait(false))!.ExitCode);

                await using HarborJobTableFault lasting = await HarborJobTableFault.StartAsync(testDb, "UPDATE").ConfigureAwait(false);
                records.ExitRetryDelay = TimeSpan.FromMilliseconds(1);
                Exception? refused = null;
                try { await records.StoreExitAsync("hbr_tries", null, new HarborExited { JobId = "job_tries", ExitCode = 9 }).ConfigureAwait(false); }
                catch (Exception e) { refused = e; }
                AssertContains("harbor job refused", refused?.Message ?? "", "the last error reaches the caller");

                records.ExitRetryDelay = TimeSpan.FromMinutes(1);
                records.ExitDeadline = TimeSpan.FromMilliseconds(500);
                await AssertThrowsAsync<TimeoutException>(() => records.StoreExitAsync("hbr_tries", null, new HarborExited { JobId = "job_tries", ExitCode = 9 })).ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("exit_write_makes_exactly_three_tries", "A lasting refusal is tried three times, or once for a caller that repeats the write itself, and the tries never pass as a stored end", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ConcurrentQueue<string> warnings = new ConcurrentQueue<string>();
                HarborJobRecordService records = new HarborJobRecordService(testDb.Driver, Capture(warnings)) { ExitRetryDelay = TimeSpan.Zero };
                AssertEqual(TimeSpan.FromSeconds(10), records.ExitDeadline, "the default stays below the time after which a link counts as dead");
                await AssertThrowsAsync<ArgumentOutOfRangeException>(() => { records.ExitDeadline = TimeSpan.Zero; return Task.CompletedTask; }).ConfigureAwait(false);
                await AssertThrowsAsync<ArgumentOutOfRangeException>(() => { records.ExitRetryDelay = TimeSpan.FromMilliseconds(-1); return Task.CompletedTask; }).ConfigureAwait(false);
                await records.StoreLaunchAsync("hbr_three", null, Launch("job_three", HarborJobKindEnum.Mission, "ClaudeCode")).ConfigureAwait(false);

                await using HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, "UPDATE").ConfigureAwait(false);
                HarborExited exited = new HarborExited { JobId = "job_three", ExitCode = 3 };
                Exception? last = null;
                try { await records.StoreExitAsync("hbr_three", null, exited).ConfigureAwait(false); }
                catch (Exception e) { last = e; }
                AssertContains("harbor job refused", last?.Message ?? "", "the third refusal is the caller's");
                AssertEqual("attempt 1 of 3,attempt 2 of 3", Attempts(warnings), "two refusals were followed by another try, the third was not");

                warnings.Clear();
                last = null;
                try { await records.StoreExitOnceAsync("hbr_three", null, exited).ConfigureAwait(false); }
                catch (Exception e) { last = e; }
                AssertContains("harbor job refused", last?.Message ?? "");
                AssertEqual("", Attempts(warnings), "the only try was not followed by another");
                AssertNull((await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_three").ConfigureAwait(false))!.EndedUtc, "no end was stored");
            }));

            cases.Add(CaseAsync("exit_write_is_bounded_while_another_writer_holds_the_table", "An exit write that waits for another writer, neither stored nor refused, ends at the deadline", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborJobRecordService records = new HarborJobRecordService(testDb.Driver, Quiet()) { ExitDeadline = TimeSpan.FromSeconds(1) };
                await records.StoreLaunchAsync("hbr_locked", null, Launch("job_locked", HarborJobKindEnum.Mission, "ClaudeCode")).ConfigureAwait(false);
                HarborExited exited = new HarborExited { JobId = "job_locked", ExitCode = 7 };

                await using (HarborJobTableLock held = await HarborJobTableLock.StartAsync(testDb).ConfigureAwait(false))
                {
                    Stopwatch elapsed = Stopwatch.StartNew();
                    await AssertThrowsAsync<TimeoutException>(() => records.StoreExitAsync("hbr_locked", null, exited)).ConfigureAwait(false);
                    AssertTrue(elapsed.Elapsed < TimeSpan.FromSeconds(3), "the caller waited " + elapsed.Elapsed.TotalSeconds + "s for a deadline of 1s");
                }

                records.ExitDeadline = TimeSpan.FromSeconds(10);
                await records.StoreExitAsync("hbr_locked", null, exited).ConfigureAwait(false);
                AssertEqual((int?)7, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_locked").ConfigureAwait(false))!.ExitCode, "the same exit is stored once the lock is gone");
            }));

            cases.Add(CaseAsync("exit_write_is_bounded_while_another_process_holds_the_database", "An exit write that another process's lock on the database blocks ends at the deadline, without holding the calling thread", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborJobRecordService records = new HarborJobRecordService(testDb.Driver, Quiet()) { ExitDeadline = TimeSpan.FromSeconds(1) };
                await records.StoreLaunchAsync("hbr_outside", null, Launch("job_outside", HarborJobKindEnum.Mission, "ClaudeCode")).ConfigureAwait(false);
                HarborExited exited = new HarborExited { JobId = "job_outside", ExitCode = 7 };

                await using (HarborJobTableLock held = await HarborJobTableLock.StartOutsideAsync(testDb).ConfigureAwait(false))
                {
                    Stopwatch elapsed = Stopwatch.StartNew();
                    Task store = records.StoreExitAsync("hbr_outside", null, exited);
                    AssertTrue(elapsed.Elapsed < TimeSpan.FromMilliseconds(900), "the calling thread was held for " + elapsed.Elapsed.TotalSeconds + "s");
                    await AssertThrowsAsync<TimeoutException>(() => store).ConfigureAwait(false);
                    AssertTrue(elapsed.Elapsed < TimeSpan.FromSeconds(3), "the caller waited " + elapsed.Elapsed.TotalSeconds + "s for a deadline of 1s");

                    // The write given up above still waits in the database; the next one is bounded all the same.
                    elapsed.Restart();
                    await AssertThrowsAsync<TimeoutException>(() => records.StoreExitOnceAsync("hbr_outside", null, exited)).ConfigureAwait(false);
                    AssertTrue(elapsed.Elapsed < TimeSpan.FromSeconds(3), "the single try waited " + elapsed.Elapsed.TotalSeconds + "s for a deadline of 1s");
                }

                records.ExitDeadline = TimeSpan.FromSeconds(10);
                await records.StoreExitAsync("hbr_outside", null, exited).ConfigureAwait(false);
                AssertEqual((int?)7, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_outside").ConfigureAwait(false))!.ExitCode, "the same exit is stored once the lock is gone");
            }));

            cases.Add(CaseAsync("stop_is_bounded_while_another_process_holds_the_database", "A stop is sent, and a confirmed stop keeps its own time limit, although another process's lock on the database blocks the intent", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborConnectionManager manager = CreateManager(testDb.Driver, new ManualUtcClock(_Start), out HarborMetricsRecorder recorder);
                ConcurrentQueue<HarborMessage> sent = new ConcurrentQueue<HarborMessage>();
                await manager.OnHandshakeAsync(Handshake("hbr_slow"), null, null, (message, token) => { sent.Enqueue(message); return Task.CompletedTask; }).ConfigureAwait(false);
                foreach (string job in new[] { "job_kill", "job_confirm" })
                    await manager.LaunchAsync("hbr_slow", Launch(job, HarborJobKindEnum.Mission, "ClaudeCode"), new RecordingHarborJobListener()).ConfigureAwait(false);

                await using (HarborJobTableLock held = await HarborJobTableLock.StartOutsideAsync(testDb).ConfigureAwait(false))
                {
                    Stopwatch elapsed = Stopwatch.StartNew();
                    await AssertThrowsAsync<TimeoutException>(() => manager.StopJobAndConfirmAsync("hbr_slow", "job_confirm", TimeSpan.FromSeconds(1))).ConfigureAwait(false);
                    AssertTrue(elapsed.Elapsed < TimeSpan.FromSeconds(3), "the confirmed stop waited " + elapsed.Elapsed.TotalSeconds + "s for a limit of 1s");
                    AssertTrue(manager.OwnedJobIds("hbr_slow").Contains("job_confirm"), "an unconfirmed stop keeps the job owned");

                    recorder.JobRecords.ExitDeadline = TimeSpan.FromSeconds(1);
                    elapsed.Restart();
                    await manager.KillJobAsync("hbr_slow", "job_kill", 1000).ConfigureAwait(false);
                    AssertTrue(elapsed.Elapsed < TimeSpan.FromSeconds(3), "the stop waited " + elapsed.Elapsed.TotalSeconds + "s for a deadline of 1s");
                    AssertEqual("job_kill", sent.OfType<HarborKillRequest>().Single().JobId, "the stop was sent");
                }

                recorder.JobRecords.ExitDeadline = TimeSpan.FromSeconds(10);
                await manager.OnMessageAsync("hbr_slow", new HarborExited { JobId = "job_kill", ExitCode = 137 }).ConfigureAwait(false);
                AssertEqual(HarborJobOutcomeEnum.Stopped, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_kill").ConfigureAwait(false))!.Outcome, "the intent noted in memory was kept for the exit");
            }));

            foreach (bool stopping in new[] { false, true })
            {
                bool stop = stopping;
                cases.Add(CaseAsync("given_up_" + (stop ? "stop_intent" : "exit") + "_is_not_stored_later", "A write given up at its deadline rolls back when the other process's lock ends, so it cannot overwrite what was stored after it", TestTags.Negative, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    HarborJobRecordService records = new HarborJobRecordService(testDb.Driver, Quiet()) { ExitDeadline = TimeSpan.FromSeconds(1) };
                    await records.StoreLaunchAsync("hbr_late", null, Launch("job_late", HarborJobKindEnum.Mission, "ClaudeCode")).ConfigureAwait(false);

                    await using (HarborJobTableLock held = await HarborJobTableLock.StartOutsideAsync(testDb).ConfigureAwait(false))
                    {
                        if (stop) await AssertThrowsAsync<TimeoutException>(() => records.StoreStopIntentAsync("job_late")).ConfigureAwait(false);
                        else await AssertThrowsAsync<TimeoutException>(() => records.StoreExitAsync("hbr_late", null, new HarborExited { JobId = "job_late", ExitCode = 7 })).ConfigureAwait(false);
                    }

                    // Writes run in order, so once this one is stored the one given up has ended too.
                    await records.StoreLaunchAsync("hbr_late", null, Launch("job_after", HarborJobKindEnum.Mission, "ClaudeCode")).ConfigureAwait(false);
                    HarborJobRecord row = (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_late").ConfigureAwait(false))!;
                    AssertNull(row.EndedUtc, "the exit reported as not stored stayed unstored");
                    AssertFalse(row.StopRequested, "the stop intent reported as not stored stayed unstored");
                }));
            }

            foreach (string overlapping in new[] { "stop", "lost", "launch_failed", "lost_at_reconnect", "started" })
            {
                string write = overlapping;
                cases.Add(CaseAsync("exit_survives_an_overlapping_" + write + "_write", "A " + write.Replace('_', ' ') + " write that starts while the exit of the same job is being stored erases neither the end nor the exit code", TestTags.Reliability, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    ManualUtcClock clock = new ManualUtcClock(_Start);
                    HarborMetricsRecorder recorder = new HarborMetricsRecorder(testDb.Driver, Quiet(), new HarborServerSettings(), clock.Now);
                    await recorder.JobRecords.StoreLaunchAsync("hbr_overlap", null, Launch("job_overlap", HarborJobKindEnum.Mission, "ClaudeCode")).ConfigureAwait(false);
                    clock.Advance(TimeSpan.FromSeconds(5));
                    await recorder.OnLinkConnectedAsync("hbr_overlap").ConfigureAwait(false);

                    Task exit;
                    Task other;
                    await using (HarborJobTableLock held = await HarborJobTableLock.StartAsync(testDb).ConfigureAwait(false))
                    {
                        exit = recorder.JobRecords.StoreExitAsync("hbr_overlap", null, new HarborExited { JobId = "job_overlap", ExitCode = 7 });
                        await Task.Delay(300).ConfigureAwait(false);
                        other = OverlappingWriteAsync(recorder, write, "hbr_overlap", "job_overlap");
                        await Task.Delay(300).ConfigureAwait(false);
                        AssertFalse(exit.IsCompleted, "the exit write waits for the lock");
                        AssertFalse(other.IsCompleted, "the other write overlaps it");
                    }

                    await Task.WhenAll(exit, other).ConfigureAwait(false);
                    await AssertExitKeptAsync(testDb.Driver, "job_overlap").ConfigureAwait(false);
                }));
            }

            foreach (string earlier in new[] { "stop", "lost", "launch_failed", "started" })
            {
                string write = earlier;
                cases.Add(CaseAsync("exit_wins_over_an_earlier_overlapping_" + write + "_write", "An exit that starts while a " + write.Replace('_', ' ') + " write of the same job is being stored is kept, together with what the earlier write stored", TestTags.Reliability, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    HarborMetricsRecorder recorder = new HarborMetricsRecorder(testDb.Driver, Quiet(), new HarborServerSettings());
                    await recorder.JobRecords.StoreLaunchAsync("hbr_earlier", null, Launch("job_earlier", HarborJobKindEnum.Mission, "ClaudeCode")).ConfigureAwait(false);

                    Task other;
                    Task exit;
                    await using (HarborJobTableLock held = await HarborJobTableLock.StartAsync(testDb).ConfigureAwait(false))
                    {
                        other = OverlappingWriteAsync(recorder, write, "hbr_earlier", "job_earlier");
                        await Task.Delay(300).ConfigureAwait(false);
                        exit = recorder.JobRecords.StoreExitAsync("hbr_earlier", null, new HarborExited { JobId = "job_earlier", ExitCode = 7 });
                        await Task.Delay(300).ConfigureAwait(false);
                        AssertFalse(other.IsCompleted, "the earlier write waits for the lock");
                        AssertFalse(exit.IsCompleted, "the exit write overlaps it");
                    }

                    await Task.WhenAll(other, exit).ConfigureAwait(false);
                    await AssertExitKeptAsync(testDb.Driver, "job_earlier").ConfigureAwait(false);
                    HarborJobRecord row = (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_earlier").ConfigureAwait(false))!;
                    AssertEqual(write == "stop" ? HarborJobOutcomeEnum.Stopped : HarborJobOutcomeEnum.Failed, row.Outcome);
                    AssertEqual(write == "stop", row.StopRequested, "the stop intent");
                    AssertEqual(write == "started", row.StartedUtc.HasValue, "the exit does not erase the start stored just before it");
                }));
            }

            foreach (string racing in new[] { "stop", "lost" })
            {
                string write = racing;
                cases.Add(CaseAsync("exit_survives_300_races_with_a_" + write + "_write", "In 300 pairs of an exit and a " + write + " write that start together, no end and no exit code is erased", TestTags.Reliability, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    HarborMetricsRecorder recorder = new HarborMetricsRecorder(testDb.Driver, Quiet(), new HarborServerSettings());
                    List<string> jobs = Enumerable.Range(0, 300).Select(index => "job_race_" + index).ToList();
                    ConcurrentQueue<string> erased = new ConcurrentQueue<string>();
                    await Parallel.ForEachAsync(jobs, new ParallelOptions { MaxDegreeOfParallelism = 10 }, async (job, token) =>
                    {
                        await recorder.JobRecords.StoreLaunchAsync("hbr_race", null, Launch(job, HarborJobKindEnum.Mission, "ClaudeCode")).ConfigureAwait(false);
                        await Task.WhenAll(
                            Task.Run(() => OverlappingWriteAsync(recorder, write, "hbr_race", job)),
                            Task.Run(() => recorder.JobRecords.StoreExitAsync("hbr_race", null, new HarborExited { JobId = job, ExitCode = 7 }))).ConfigureAwait(false);
                        HarborJobRecord row = (await testDb.Driver.HarborJobs.ReadByJobIdAsync(job).ConfigureAwait(false))!;
                        if (!row.EndedUtc.HasValue || row.ExitCode != 7 || (row.Outcome != HarborJobOutcomeEnum.Failed && row.Outcome != HarborJobOutcomeEnum.Stopped)) erased.Enqueue(job);
                    }).ConfigureAwait(false);
                    AssertEqual(0, erased.Count, "exits erased in 300 races");
                }));
            }

            cases.Add(CaseAsync("exit_is_stored_after_a_given_up_stop_write", "An exit that arrives while a stop write given up at its deadline still runs waits for it and is then stored", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborJobRecordService records = new HarborJobRecordService(testDb.Driver, Quiet()) { ExitDeadline = TimeSpan.FromMilliseconds(500) };
                await records.StoreLaunchAsync("hbr_given_up", null, Launch("job_given_up", HarborJobKindEnum.Mission, "ClaudeCode")).ConfigureAwait(false);

                Task exit;
                await using (HarborJobTableLock held = await HarborJobTableLock.StartOutsideAsync(testDb).ConfigureAwait(false))
                {
                    await AssertThrowsAsync<TimeoutException>(() => records.StoreStopIntentAsync("job_given_up")).ConfigureAwait(false);
                    Stopwatch elapsed = Stopwatch.StartNew();
                    await records.RecordLostAsync("job_given_up").ConfigureAwait(false);
                    AssertTrue(elapsed.Elapsed < TimeSpan.FromSeconds(3), "the best-effort lost write waited " + elapsed.Elapsed.TotalSeconds + "s for a deadline of 0.5s");
                    records.ExitDeadline = TimeSpan.FromSeconds(10);
                    exit = records.StoreExitAsync("hbr_given_up", null, new HarborExited { JobId = "job_given_up", ExitCode = 7 });
                    await Task.Delay(300).ConfigureAwait(false);
                    AssertFalse(exit.IsCompleted, "the exit is not reported as stored while the database is locked");
                }

                await exit.ConfigureAwait(false);
                await AssertExitKeptAsync(testDb.Driver, "job_given_up").ConfigureAwait(false);
                AssertEqual(HarborJobOutcomeEnum.Stopped, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_given_up").ConfigureAwait(false))!.Outcome, "a lost write that was not stored keeps the stop noted in memory");
            }));

            cases.Add(CaseAsync("given_up_write_keeps_its_job_locked_until_it_ends", "No other write of the job reads its row before a stop write given up at its deadline has really ended", TestTags.Reliability, async () =>
            {
                // Only SQLite keeps a given up write running: it blocks inside the database. PostgreSQL ends it at once.
                if (TestDatabaseConfig.Type != DatabaseTypeEnum.Sqlite) return;
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborJobRecordService records = new HarborJobRecordService(testDb.Driver, Quiet()) { ExitDeadline = TimeSpan.FromMilliseconds(500) };
                await records.StoreLaunchAsync("hbr_held", null, Launch("job_held", HarborJobKindEnum.Mission, "ClaudeCode")).ConfigureAwait(false);

                int reads = 0;
                Func<Task<bool>> readOnly = () => records.ChangeAsync("job_held", record =>
                {
                    Interlocked.Increment(ref reads);
                    return false;
                });
                await readOnly().ConfigureAwait(false);
                AssertEqual(1, reads, "the probe sees a row that no write holds");

                await using (HarborJobTableLock held = await HarborJobTableLock.StartOutsideAsync(testDb).ConfigureAwait(false))
                {
                    await readOnly().ConfigureAwait(false);
                    AssertEqual(2, reads, "the lock on the database alone does not stop a read");
                    await AssertThrowsAsync<TimeoutException>(() => records.StoreStopIntentAsync("job_held")).ConfigureAwait(false);
                    await AssertThrowsAsync<TimeoutException>(() => readOnly()).ConfigureAwait(false);
                    AssertEqual(2, reads, "the given up write still holds the job");
                }

                records.ExitDeadline = TimeSpan.FromSeconds(20);
                await readOnly().ConfigureAwait(false);
                AssertEqual(3, reads, "the job is free once the given up write has ended");
            }));

            cases.Add(CaseAsync("exit_sent_again_after_a_cancelled_write_is_stored", "An exit write cancelled by its closing link, and a stop cancelled while it waited for that write, neither block nor overtake the exit that the Harbor sends again", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborJobRecordService records = new HarborJobRecordService(testDb.Driver, Quiet());
                await records.StoreLaunchAsync("hbr_again", null, Launch("job_again", HarborJobKindEnum.Mission, "ClaudeCode")).ConfigureAwait(false);

                Task again;
                Task lost;
                await using (HarborJobTableLock held = await HarborJobTableLock.StartOutsideAsync(testDb).ConfigureAwait(false))
                {
                    using CancellationTokenSource link = new CancellationTokenSource();
                    Task first = records.StoreExitAsync("hbr_again", null, new HarborExited { JobId = "job_again", ExitCode = 7 }, link.Token);
                    await Task.Delay(300).ConfigureAwait(false);
                    Task stop = records.StoreStopIntentAsync("job_again", link.Token);
                    await Task.Delay(300).ConfigureAwait(false);
                    AssertFalse(first.IsCompleted || stop.IsCompleted, "both writes wait");
                    link.Cancel();
                    await AssertThrowsAsync<OperationCanceledException>(() => first).ConfigureAwait(false);
                    await AssertThrowsAsync<OperationCanceledException>(() => stop).ConfigureAwait(false);

                    again = records.StoreExitAsync("hbr_again", null, new HarborExited { JobId = "job_again", ExitCode = 7 });
                    await Task.Delay(300).ConfigureAwait(false);
                    lost = records.RecordLostAsync("job_again");
                    await Task.Delay(300).ConfigureAwait(false);
                    AssertFalse(again.IsCompleted, "the exit is not reported as stored while the database is locked");
                }

                await Task.WhenAll(again, lost).WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false);
                await AssertExitKeptAsync(testDb.Driver, "job_again").ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("cancelled_writes_are_not_timeouts", "A cancelled exit write reports the cancellation, and a launch cancelled before its row is stored sends nothing and proves it", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborConnectionManager manager = CreateManager(testDb.Driver, new ManualUtcClock(_Start), out HarborMetricsRecorder recorder);
                ConcurrentQueue<HarborMessage> sent = new ConcurrentQueue<HarborMessage>();
                await manager.OnHandshakeAsync(Handshake("hbr_cancel"), null, null, (message, token) => { sent.Enqueue(message); return Task.CompletedTask; }).ConfigureAwait(false);
                using CancellationTokenSource cancelled = new CancellationTokenSource();
                cancelled.Cancel();
                Exception? launch = null;
                try { await manager.LaunchAsync("hbr_cancel", Launch("job_cancelled", HarborJobKindEnum.Mission, "ClaudeCode"), new RecordingHarborJobListener(), cancelled.Token).ConfigureAwait(false); }
                catch (Exception e) { launch = e; }
                AssertTrue(launch is OperationCanceledException, "got " + launch);
                AssertTrue(LaunchEvidence.ProvesNotStarted(launch!), "nothing was sent");
                AssertEqual(0, sent.Count);
                AssertFalse(manager.IsJobTracked("job_cancelled"));
                AssertEqual(0, manager.OwnedJobIds("hbr_cancel").Count);

                await manager.LaunchAsync("hbr_cancel", Launch("job_live", HarborJobKindEnum.Mission, "ClaudeCode"), new RecordingHarborJobListener()).ConfigureAwait(false);
                AssertEqual(1, sent.OfType<HarborLaunchRequest>().Count(), "the capture sees a launch that is sent");
                await using HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, "UPDATE").ConfigureAwait(false);
                recorder.JobRecords.ExitRetryDelay = TimeSpan.FromMinutes(1);
                using CancellationTokenSource during = new CancellationTokenSource(300);
                Exception? exit = null;
                try { await recorder.JobRecords.StoreExitAsync("hbr_cancel", null, new HarborExited { JobId = "job_live", ExitCode = 0 }, during.Token).ConfigureAwait(false); }
                catch (Exception e) { exit = e; }
                AssertTrue(exit is OperationCanceledException, "cancelled between two tries, got " + exit);
            }));

            cases.Add(CaseAsync("launch_that_cannot_be_sent_closes_its_row", "A launch whose row is stored but whose send fails leaves no open row, no owner and no proof that nothing started", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborConnectionManager manager = CreateManager(testDb.Driver, new ManualUtcClock(_Start), out HarborMetricsRecorder _);
                bool rowAtSend = false;
                await manager.OnHandshakeAsync(Handshake("hbr_send"), null, null, async (message, token) =>
                {
                    rowAtSend = await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_send").ConfigureAwait(false) != null;
                    throw new InvalidOperationException("transport broke");
                }).ConfigureAwait(false);
                Exception? failed = null;
                try { await manager.LaunchAsync("hbr_send", Launch("job_send", HarborJobKindEnum.Mission, "ClaudeCode"), new RecordingHarborJobListener()).ConfigureAwait(false); }
                catch (Exception e) { failed = e; }
                AssertContains("transport broke", failed?.Message ?? "");
                AssertTrue(rowAtSend, "the row was stored before the launch was sent");
                AssertFalse(LaunchEvidence.ProvesNotStarted(failed!), "a broken send does not prove that the Harbor got nothing");
                AssertEqual(0, manager.OwnedJobIds("hbr_send").Count);
                HarborJobRecord row = (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job_send").ConfigureAwait(false))!;
                AssertNotNull(row.EndedUtc);
                AssertEqual(HarborJobOutcomeEnum.Failed, row.Outcome);
            }));

            return new TestSuiteDescriptor(SuiteId, "Harbor Metrics Recorder", cases);
        }

        #endregion

        #region Private-Methods

        private static async Task OverlappingWriteAsync(HarborMetricsRecorder recorder, string write, string harborId, string jobId)
        {
            switch (write)
            {
                case "stop": await recorder.JobRecords.StoreStopIntentAsync(jobId).ConfigureAwait(false); break;
                case "lost": await recorder.JobRecords.RecordLostAsync(jobId).ConfigureAwait(false); break;
                case "launch_failed": await recorder.JobRecords.RecordLaunchFailedAsync(jobId).ConfigureAwait(false); break;
                case "lost_at_reconnect": await recorder.OnHeartbeatAsync(harborId, new HarborHeartbeat { LiveJobIds = new List<string>() }).ConfigureAwait(false); break;
                case "started": await recorder.OnStartedAsync(jobId).ConfigureAwait(false); break;
                default: throw new ArgumentOutOfRangeException(nameof(write), write, "unknown write");
            }
        }

        private static async Task AssertExitKeptAsync(DatabaseDriver db, string jobId)
        {
            HarborJobRecord row = (await db.HarborJobs.ReadByJobIdAsync(jobId).ConfigureAwait(false))!;
            AssertNotNull(row.EndedUtc, "the end was kept");
            AssertEqual((int?)7, row.ExitCode, "the exit code was kept");
            AssertTrue(row.Outcome == HarborJobOutcomeEnum.Failed || row.Outcome == HarborJobOutcomeEnum.Stopped, "got outcome " + row.Outcome);
        }

        private static HarborLinkClient NewClient(HarborLinkStatistics statistics)
        {
            HarborLinkClient client = new HarborLinkClient("hbr_rtt", "Rig", new List<HarborCapability>(), 2, new LocalHostCommandExecutor(), Quiet(), 20);
            client.LinkStatistics = statistics;
            return client;
        }

        private static async Task<List<HarborLinkEvent>> Events(DatabaseDriver db, string harborId)
        {
            return await db.HarborLinkEvents.EnumerateAsync(harborId, DateTime.MinValue.AddYears(1), DateTime.MaxValue.AddYears(-1)).ConfigureAwait(false);
        }

        private static HarborConnectionManager CreateManager(DatabaseDriver db, ManualUtcClock clock, out HarborMetricsRecorder recorder)
        {
            HarborService harbors = new HarborService(db, Quiet());
            HarborConnectionManager manager = new HarborConnectionManager(harbors, Quiet(), null);
            recorder = new HarborMetricsRecorder(db, Quiet(), new HarborServerSettings(), clock.Now);
            manager.Metrics = recorder;
            return manager;
        }

        private static HarborHandshake Handshake(string harborId)
        {
            return new HarborHandshake { HarborId = harborId, Name = "Rig", ProtocolVersion = HarborProtocol.Version, MaxConcurrentJobs = 4 };
        }

        private static HarborLaunchRequest Launch(string jobId, HarborJobKindEnum kind, string runtime)
        {
            return new HarborLaunchRequest
            {
                JobId = jobId,
                Runtime = runtime,
                JobKind = kind.ToString(),
                MissionId = kind == HarborJobKindEnum.Mission ? "msn_" + jobId : null,
                CaptainId = "cpt_metrics"
            };
        }

        private static Task NoopSend(HarborMessage message, CancellationToken token) => Task.CompletedTask;

        private static LoggingModule Capture(ConcurrentQueue<string> warnings)
        {
            LoggingModule logging = Quiet();
            logging.MessageLogged += entry => { if (entry.Severity == Severity.Warn) warnings.Enqueue(entry.Message); };
            return logging;
        }

        private static string Attempts(ConcurrentQueue<string> warnings)
        {
            return String.Join(",", warnings.Where(message => message.Contains("attempt ", StringComparison.Ordinal))
                .Select(message => message.Substring(message.IndexOf("attempt ", StringComparison.Ordinal), "attempt 1 of 3".Length)));
        }

        private static LoggingModule Quiet()
        {
            LoggingModule logging = LocalLogging.Create();
            return logging;
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        #endregion
    }
}
