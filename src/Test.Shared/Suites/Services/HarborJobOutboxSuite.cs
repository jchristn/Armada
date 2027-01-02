namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A Harbor job survives a link blip: its output and exit, produced while the link is down, are held in the job outbox
    /// and replayed in order after the next handshake; heartbeats on the new link still list it; and the Admiral drops job
    /// messages it already received by their outbox sequence. Also covers the outbox's acknowledgement modes and bounds.
    /// </summary>
    public sealed class HarborJobOutboxSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.HarborJobOutbox";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("output_and_exit_during_drop_replay_after_reconnect", "Output and the exit a job produces while the link is down reach the Admiral's listener after the Harbor reconnects", TestTags.Reliability, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    HarborConnectionManager manager = NewManager(testDb);
                    ControlledHarborJobRunner runner = new ControlledHarborJobRunner();
                    HarborJobState jobs = new HarborJobState();

                    LoopbackHarborSession first = await LoopbackHarborSession.ConnectAsync(manager, "hbr_replay", NewClient("hbr_replay", runner, jobs, 0)).ConfigureAwait(false);
                    RecordingHarborJobListener listener = new RecordingHarborJobListener();
                    await manager.LaunchAsync("hbr_replay", new HarborLaunchRequest { JobId = "job-r", Runtime = "ClaudeCode", WorkingDirectory = "/w" }, listener).ConfigureAwait(false);
                    await WaitUntilAsync(() => runner.Launched("job-r")).ConfigureAwait(false);
                    runner.Start("job-r", 4100);
                    runner.Output("job-r", "before the drop");
                    await WaitUntilAsync(() => listener.Output.Contains("before the drop")).ConfigureAwait(false);
                    AssertEqual(4100, listener.ProcessId, "started reached the listener");

                    await first.DropAsync().ConfigureAwait(false);
                    AssertFalse(manager.IsConnected("hbr_replay"), "the link is down");

                    // The job keeps running and finishes while nobody can hear it.
                    runner.Output("job-r", "during the drop 1");
                    runner.Output("job-r", "during the drop 2");
                    runner.Exit("job-r", 3);
                    AssertEqual(0, jobs.LiveJobIds().Count, "the job ended on the Harbor");
                    AssertTrue(jobs.Outbox.UnsentCount >= 3, "its output and exit wait in the outbox: " + jobs.Outbox.UnsentCount);
                    AssertNull(listener.ExitCode, "the Admiral has not heard the exit yet");

                    LoopbackHarborSession second = await LoopbackHarborSession.ConnectAsync(manager, "hbr_replay", NewClient("hbr_replay", runner, jobs, 0)).ConfigureAwait(false);
                    await WaitUntilAsync(() => listener.ExitCode.HasValue).ConfigureAwait(false);
                    AssertEqual(3, listener.ExitCode, "the exit reached the listener after the reconnect");
                    List<string> output = new List<string>(listener.Output);
                    AssertEqual(1, output.Count(o => o == "before the drop"), "output already delivered is not delivered again");
                    int one = output.IndexOf("during the drop 1");
                    int two = output.IndexOf("during the drop 2");
                    AssertTrue(one >= 0 && two > one, "output from the drop arrives, in order: " + String.Join(" | ", output));
                    await second.DropAsync().ConfigureAwait(false);
                }
            }));

            cases.Add(CaseAsync("heartbeat_after_reconnect_lists_running_job", "A job still running after a reconnect is listed in the new session's handshake and heartbeats", TestTags.Reliability, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    HarborConnectionManager manager = NewManager(testDb);
                    ControlledHarborJobRunner runner = new ControlledHarborJobRunner();
                    HarborJobState jobs = new HarborJobState();

                    LoopbackHarborSession first = await LoopbackHarborSession.ConnectAsync(manager, "hbr_live", NewClient("hbr_live", runner, jobs, 0)).ConfigureAwait(false);
                    RecordingHarborJobListener listener = new RecordingHarborJobListener();
                    await manager.LaunchAsync("hbr_live", new HarborLaunchRequest { JobId = "job-l", Runtime = "ClaudeCode", WorkingDirectory = "/w" }, listener).ConfigureAwait(false);
                    await WaitUntilAsync(() => runner.Launched("job-l")).ConfigureAwait(false);
                    runner.Start("job-l", 4200);
                    await WaitUntilAsync(() => listener.ProcessId.HasValue).ConfigureAwait(false);
                    await first.DropAsync().ConfigureAwait(false);

                    HarborLinkClient client = NewClient("hbr_live", runner, jobs, 50);
                    AssertEqual(1, client.LiveJobs().Count, "a new session's client sees the running job");
                    LoopbackHarborSession second = await LoopbackHarborSession.ConnectAsync(manager, "hbr_live", client).ConfigureAwait(false);
                    AssertEqual(1, manager.InFlightJobs("hbr_live"), "the handshake lists the running job");
                    AssertTrue(client.BuildHeartbeat().LiveJobIds.Contains("job-l"), "heartbeats on the new link list it");

                    runner.Exit("job-l", 0);
                    await WaitUntilAsync(() => listener.ExitCode.HasValue).ConfigureAwait(false);
                    AssertEqual(0, listener.ExitCode);
                    AssertNull(listener.Failure, "the job was not given up on");
                    await second.DropAsync().ConfigureAwait(false);
                }
            }));

            cases.Add(CaseAsync("admiral_drops_replayed_duplicates", "The Admiral drops a job message it already received, acknowledges the last sequence, and starts over for a new outbox epoch", TestTags.Reliability, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    HarborConnectionManager manager = NewManager(testDb);
                    List<HarborMessage> sent = new List<HarborMessage>();
                    HarborHandshakeAck ack = await manager.OnHandshakeAsync(Handshake("hbr_dup", "epoch-1"), null, null, Recorder(sent)).ConfigureAwait(false);
                    AssertEqual(0L, ack.LastJobSequence, "a new outbox has nothing acknowledged");

                    RecordingHarborJobListener listener = new RecordingHarborJobListener();
                    await manager.LaunchAsync("hbr_dup", new HarborLaunchRequest { JobId = "job-d", Runtime = "ClaudeCode", WorkingDirectory = "/w" }, listener).ConfigureAwait(false);
                    await manager.OnMessageAsync("hbr_dup", new HarborStarted { JobId = "job-d", ProcessId = 1, OutboxSequence = 1 }).ConfigureAwait(false);
                    await manager.OnMessageAsync("hbr_dup", new HarborOutput { JobId = "job-d", Data = "a", OutboxSequence = 2 }).ConfigureAwait(false);
                    await manager.OnMessageAsync("hbr_dup", new HarborHeartbeat { Sequence = 1, LiveJobIds = new List<string> { "job-d" } }).ConfigureAwait(false);
                    HarborHeartbeatAck? heartbeatAck = sent.OfType<HarborHeartbeatAck>().LastOrDefault();
                    AssertNotNull(heartbeatAck, "heartbeat acknowledged");
                    AssertEqual(2L, heartbeatAck!.LastJobSequence, "the acknowledgement carries the last job sequence");

                    ack = await manager.OnHandshakeAsync(Handshake("hbr_dup", "epoch-1", "job-d"), null, null, Recorder(sent)).ConfigureAwait(false);
                    AssertEqual(2L, ack.LastJobSequence, "the reconnect acknowledgement says what arrived");
                    await manager.OnMessageAsync("hbr_dup", new HarborOutput { JobId = "job-d", Data = "a", OutboxSequence = 2 }).ConfigureAwait(false);
                    await manager.OnMessageAsync("hbr_dup", new HarborOutput { JobId = "job-d", Data = "b", OutboxSequence = 3 }).ConfigureAwait(false);
                    AssertEqual("a,b", String.Join(",", listener.Output), "the replayed duplicate is dropped");

                    ack = await manager.OnHandshakeAsync(Handshake("hbr_dup", "epoch-2", "job-d"), null, null, Recorder(sent)).ConfigureAwait(false);
                    AssertEqual(0L, ack.LastJobSequence, "a restarted Harbor (new epoch) counts from the start");
                    await manager.OnMessageAsync("hbr_dup", new HarborOutput { JobId = "job-d", Data = "c", OutboxSequence = 1 }).ConfigureAwait(false);
                    AssertEqual("a,b,c", String.Join(",", listener.Output), "the new epoch's messages are accepted");
                }
            }));

            cases.Add(CaseAsync("failed_handler_leaves_sequence_unacknowledged", "A job message whose handler throws is not acknowledged, so the Harbor replays it instead of dropping it", TestTags.Reliability, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    HarborConnectionManager manager = NewManager(testDb);
                    List<HarborMessage> sent = new List<HarborMessage>();
                    await manager.OnHandshakeAsync(Handshake("hbr_fail", "epoch-1"), null, null, Recorder(sent)).ConfigureAwait(false);

                    FailingOnceListener listener = new FailingOnceListener();
                    await manager.LaunchAsync("hbr_fail", new HarborLaunchRequest { JobId = "job-f", Runtime = "ClaudeCode", WorkingDirectory = "/w" }, listener).ConfigureAwait(false);
                    await manager.OnMessageAsync("hbr_fail", new HarborStarted { JobId = "job-f", ProcessId = 1, OutboxSequence = 1 }).ConfigureAwait(false);

                    bool threw = false;
                    try { await manager.OnMessageAsync("hbr_fail", new HarborOutput { JobId = "job-f", Data = "x", OutboxSequence = 2 }).ConfigureAwait(false); }
                    catch (InvalidOperationException) { threw = true; }
                    AssertTrue(threw, "the handler failure reaches the link, which then closes for replay");

                    await manager.OnMessageAsync("hbr_fail", new HarborHeartbeat { Sequence = 1, LiveJobIds = new List<string> { "job-f" } }).ConfigureAwait(false);
                    AssertEqual(1L, sent.OfType<HarborHeartbeatAck>().Last().LastJobSequence, "the failed message is not acknowledged");

                    await manager.OnMessageAsync("hbr_fail", new HarborOutput { JobId = "job-f", Data = "x", OutboxSequence = 2 }).ConfigureAwait(false);
                    AssertEqual("x", String.Join(",", listener.Output), "the replay is processed, not dropped as a duplicate");
                    await manager.OnMessageAsync("hbr_fail", new HarborHeartbeat { Sequence = 2, LiveJobIds = new List<string> { "job-f" } }).ConfigureAwait(false);
                    AssertEqual(2L, sent.OfType<HarborHeartbeatAck>().Last().LastJobSequence, "acknowledged once handled");
                }
            }));

            foreach (string access in new[] { "UPDATE", "SELECT" })
            {
                string refused = access;
                cases.Add(CaseAsync("exit_row_failure_is_not_acknowledged" + (refused == "SELECT" ? "_read" : ""), "An exit whose end the database refuses (" + refused + ") is not acknowledged: the job stays owned, the listener is not called, and the Harbor sends the exit again until it is stored", TestTags.Reliability, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    HarborConnectionManager manager = NewRecordingManager(testDb);
                    ControlledHarborJobRunner runner = new ControlledHarborJobRunner();
                    HarborJobState jobs = new HarborJobState();
                    CountingListener listener = new CountingListener();
                    using CancellationTokenSource stop = new CancellationTokenSource();

                    HarborQueuedTransport first = new HarborQueuedTransport(manager, "hbr_a29", false);
                    Task session = NewClient("hbr_a29", runner, jobs, 50).RunSessionAsync(first, stop.Token);
                    await WaitUntilAsync(() => jobs.Outbox.Mode == HarborJobOutboxModeEnum.Acknowledged).ConfigureAwait(false);
                    await LaunchAndStartAsync(manager, "hbr_a29", "job-a29", runner, listener).ConfigureAwait(false);
                    await WaitUntilAsync(() => jobs.Outbox.Count == 0).ConfigureAwait(false);

                    await using HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, refused).ConfigureAwait(false);
                    runner.Exit("job-a29", 5);
                    await session.WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false);
                    AssertTrue(first.EndedByAdmiral, "the refused write ended the link");
                    AssertEqual(1, jobs.Outbox.Snapshot().OfType<HarborExited>().Count(), "the Harbor still holds the exit");
                    AssertEqual(0, listener.Exits.Count + listener.Failures.Count, "the listener was not called");
                    AssertTrue(manager.OwnedJobIds("hbr_a29").Contains("job-a29"), "the job is still owned");

                    // The Harbor is away for longer than the grace of a vanished job: its exit is known to exist, so it is not lost.
                    manager.VanishedJobGrace = TimeSpan.Zero;
                    await manager.SweepAsync().ConfigureAwait(false);
                    AssertEqual(0, listener.Failures.Count, "a job whose exit was refused has not vanished");
                    manager.VanishedJobGrace = TimeSpan.FromSeconds(20);

                    await fault.LiftAsync().ConfigureAwait(false);
                    Task second = NewClient("hbr_a29", runner, jobs, 50).RunSessionAsync(new HarborQueuedTransport(manager, "hbr_a29", false), stop.Token);
                    await WaitUntilAsync(() => listener.Exits.Count > 0 && jobs.Outbox.Count == 0).ConfigureAwait(false);
                    AssertEqual("5", String.Join(",", listener.Exits), "one completion, with the real exit code");
                    HarborJobRecord row = (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-a29").ConfigureAwait(false))!;
                    AssertEqual((int?)5, row.ExitCode, "the end is stored");
                    AssertNotNull(row.EndedUtc);
                    AssertEqual(0, listener.Failures.Count);
                    stop.Cancel();
                    try { await second.ConfigureAwait(false); } catch (OperationCanceledException) { }
                }));
            }

            cases.Add(CaseAsync("exit_row_failure_keeps_the_sequence", "The sequence of an exit that is not stored does not move, and a manager built after a restart takes the replay from its row", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborConnectionManager manager = NewRecordingManager(testDb);
                List<HarborMessage> sent = new List<HarborMessage>();
                CountingListener listener = new CountingListener();
                await manager.OnHandshakeAsync(Handshake("hbr_seq", "epoch-1"), null, null, Recorder(sent)).ConfigureAwait(false);
                await manager.LaunchAsync("hbr_seq", new HarborLaunchRequest { JobId = "job-q", Runtime = "ClaudeCode" }, listener).ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_seq", new HarborStarted { JobId = "job-q", ProcessId = 1, OutboxSequence = 1 }).ConfigureAwait(false);

                await using HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, "UPDATE").ConfigureAwait(false);
                bool threw = false;
                try { await manager.OnMessageAsync("hbr_seq", new HarborExited { JobId = "job-q", ExitCode = 0, OutboxSequence = 2 }).ConfigureAwait(false); }
                catch (Exception) { threw = true; }
                await manager.OnMessageAsync("hbr_seq", new HarborHeartbeat { Sequence = 1, LiveJobIds = new List<string>() }).ConfigureAwait(false);
                AssertEqual(1L, sent.OfType<HarborHeartbeatAck>().Last().LastJobSequence, "the exit is not confirmed");
                AssertTrue(threw, "the error reaches the link, which then closes");
                AssertTrue(manager.IsJobTracked("job-q"), "the job is still tracked");
                AssertEqual(0, listener.Exits.Count, "the listener was not called");

                // Restart while the database still refuses, then the replay.
                HarborConnectionManager restarted = NewRecordingManager(testDb);
                CountingListener restored = new CountingListener();
                restarted.RestoreJob("hbr_seq", "job-q", 1, restored);
                HarborHandshakeAck ack = await restarted.OnHandshakeAsync(Handshake("hbr_seq", "epoch-1"), null, null, Recorder(sent)).ConfigureAwait(false);
                AssertEqual(0L, ack.LastJobSequence, "the new Admiral confirms nothing it has not stored");
                await fault.LiftAsync().ConfigureAwait(false);
                await restarted.OnMessageAsync("hbr_seq", new HarborExited { JobId = "job-q", ExitCode = 0, OutboxSequence = 2 }).ConfigureAwait(false);
                AssertEqual("0", String.Join(",", restored.Exits), "one completion");
                AssertEqual((int?)0, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-q").ConfigureAwait(false))!.ExitCode);
            }));

            foreach (string overlap in new[] { "kill_exit_first", "kill_stop_first", "confirm_exit_first", "confirm_stop_first" })
            {
                string order = overlap;
                cases.Add(CaseAsync("acknowledged_exit_survives_a_" + order, "An exit that overlaps a stop of the same job on the link (" + order.Replace('_', ' ') + ") is still stored after its sequence was confirmed", TestTags.Reliability, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    HarborConnectionManager manager = NewRecordingManager(testDb);
                    List<HarborMessage> sent = new List<HarborMessage>();
                    CountingListener listener = new CountingListener();
                    await manager.OnHandshakeAsync(Handshake("hbr_over", "epoch-1"), null, null, Recorder(sent)).ConfigureAwait(false);
                    await manager.LaunchAsync("hbr_over", new HarborLaunchRequest { JobId = "job-over", Runtime = "ClaudeCode" }, listener).ConfigureAwait(false);
                    await manager.OnMessageAsync("hbr_over", new HarborStarted { JobId = "job-over", ProcessId = 1, OutboxSequence = 1 }).ConfigureAwait(false);

                    bool confirm = order.StartsWith("confirm", StringComparison.Ordinal);
                    Func<Task> exit = () => manager.OnMessageAsync("hbr_over", new HarborExited { JobId = "job-over", ExitCode = 7, OutboxSequence = 2 });
                    Func<Task> stop = () => confirm
                        ? manager.StopJobAndConfirmAsync("hbr_over", "job-over", TimeSpan.FromSeconds(20))
                        : manager.KillJobAsync("hbr_over", "job-over", 1000);
                    bool exitFirst = order.EndsWith("exit_first", StringComparison.Ordinal);

                    Task earlier;
                    Task later;
                    await using (HarborJobTableLock held = await HarborJobTableLock.StartAsync(testDb).ConfigureAwait(false))
                    {
                        earlier = exitFirst ? exit() : stop();
                        await Task.Delay(300).ConfigureAwait(false);
                        later = exitFirst ? stop() : exit();
                        await Task.Delay(300).ConfigureAwait(false);
                        AssertFalse(earlier.IsCompleted, "the first write waits for the lock");
                        AssertFalse(later.IsCompleted, "the second write overlaps it");
                    }

                    await Task.WhenAll(earlier, later).WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false);
                    await manager.OnMessageAsync("hbr_over", new HarborHeartbeat { Sequence = 1, LiveJobIds = new List<string>() }).ConfigureAwait(false);
                    AssertEqual(2L, sent.OfType<HarborHeartbeatAck>().Last().LastJobSequence, "the exit is confirmed, so the Harbor does not send it again");
                    AssertEqual(1, sent.OfType<HarborKillRequest>().Count(), "the stop was sent");
                    HarborJobRecord row = (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-over").ConfigureAwait(false))!;
                    AssertNotNull(row.EndedUtc, "the confirmed end is stored");
                    AssertEqual((int?)7, row.ExitCode, "the confirmed exit code is stored");
                    // An exit that came before the stop may keep its own outcome; one that came after it counts as stopped.
                    AssertTrue(row.Outcome == HarborJobOutcomeEnum.Stopped || (exitFirst && row.Outcome == HarborJobOutcomeEnum.Failed), "got outcome " + row.Outcome);
                    if (confirm) AssertEqual("7", String.Join(",", listener.Exits), "a confirmed stop completes the job once");
                }));
            }

            foreach (bool confirmed in new[] { true, false })
            {
                bool confirms = confirmed;
                cases.Add(CaseAsync("exit_blocked_by_another_process_is_bounded_" + (confirms ? "acknowledged" : "legacy"), "An exit that another process's lock on the database blocks holds the link's messages no longer than the deadline, and is " + (confirms ? "not acknowledged" : "kept") + " until it is stored", TestTags.Reliability, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    HarborConnectionManager manager = NewRecordingManager(testDb);
                    manager.Metrics!.JobRecords.ExitDeadline = TimeSpan.FromSeconds(1);
                    List<HarborMessage> sent = new List<HarborMessage>();
                    CountingListener listener = new CountingListener();
                    await manager.OnHandshakeAsync(confirms ? Handshake("hbr_held", "epoch-1") : Unconfirmed("hbr_held"), null, null, Recorder(sent)).ConfigureAwait(false);
                    await manager.LaunchAsync("hbr_held", new HarborLaunchRequest { JobId = "job-h", Runtime = "ClaudeCode" }, listener).ConfigureAwait(false);
                    await manager.OnMessageAsync("hbr_held", new HarborStarted { JobId = "job-h", ProcessId = 1, OutboxSequence = 1 }).ConfigureAwait(false);
                    HarborExited exited = new HarborExited { JobId = "job-h", ExitCode = 3, OutboxSequence = 2 };

                    await using (HarborJobTableLock held = await HarborJobTableLock.StartOutsideAsync(testDb).ConfigureAwait(false))
                    {
                        Stopwatch elapsed = Stopwatch.StartNew();
                        Exception? error = null;
                        try { await manager.OnMessageAsync("hbr_held", exited).ConfigureAwait(false); }
                        catch (Exception e) { error = e; }
                        AssertTrue(elapsed.Elapsed < TimeSpan.FromSeconds(3), "the link waited " + elapsed.Elapsed.TotalSeconds + "s for a deadline of 1s");
                        if (confirms) AssertTrue(error is TimeoutException, "the error leaves the message handler, got " + error);
                        else AssertNull(error, "the link stays and the exit is kept");

                        AssertTrue(manager.OwnedJobIds("hbr_held").Contains("job-h"), "the job is still owned");
                        AssertEqual(0, listener.Exits.Count + listener.Failures.Count, "the listener was not called");
                    }

                    await manager.OnMessageAsync("hbr_held", new HarborHeartbeat { Sequence = 1, LiveJobIds = new List<string>() }).ConfigureAwait(false);
                    AssertEqual(1L, sent.OfType<HarborHeartbeatAck>().Last().LastJobSequence, "the exit is not confirmed");
                    manager.Metrics.JobRecords.ExitDeadline = TimeSpan.FromSeconds(10);
                    if (confirms) await manager.OnMessageAsync("hbr_held", exited).ConfigureAwait(false);
                    else await manager.SweepAsync().ConfigureAwait(false);
                    AssertEqual("3", String.Join(",", listener.Exits), "one completion, with the real exit code");
                    AssertEqual(0, listener.Failures.Count);
                    AssertEqual((int?)3, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-h").ConfigureAwait(false))!.ExitCode, "the end is stored");
                }));
            }

            // Heartbeats off: once with a Harbor the Admiral knows as older, once with a current Harbor on an older Admiral.
            foreach (string kind in new[] { "heartbeats_off", "heartbeats_off_old_admiral", "without_sequences" })
            {
                string link = kind;
                bool hideEpoch = kind == "without_sequences";
                foreach (bool restartFirst in new[] { false, true })
                {
                    bool restart = restartFirst;
                    cases.Add(CaseAsync("legacy_link_exit_row_failure_" + (restart ? "b_" : "a_") + link, "On a link that does not confirm results (" + link + ") a refused exit is " + (restart ? "lost by a restart before it is stored, and reported lost once" : "kept, and stored later with one completion"), TestTags.Reliability, async () =>
                    {
                        using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                        int kept = 0;
                        LoggingModule logging = Logging();
                        logging.MessageLogged += entry =>
                        {
                            if (entry.Message.Contains("keeping the exit in memory", StringComparison.Ordinal)) Interlocked.Increment(ref kept);
                        };
                        HarborConnectionManager manager = NewRecordingManager(testDb, logging);
                        ControlledHarborJobRunner runner = new ControlledHarborJobRunner();
                        HarborJobState jobs = new HarborJobState();
                        CountingListener listener = new CountingListener();
                        using CancellationTokenSource stop = new CancellationTokenSource();
                        HarborQueuedTransport transport = new HarborQueuedTransport(manager, "hbr_a30", hideEpoch, !hideEpoch);
                        Task session = NewClient("hbr_a30", runner, jobs, hideEpoch ? 50 : 0).RunSessionAsync(transport, stop.Token);
                        await WaitUntilAsync(() => jobs.Outbox.Mode == HarborJobOutboxModeEnum.Legacy).ConfigureAwait(false);
                        await LaunchAndStartAsync(manager, "hbr_a30", "job-a30", runner, listener).ConfigureAwait(false);

                        await using HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, "UPDATE").ConfigureAwait(false);
                        runner.Exit("job-a30", 6);
                        await WaitUntilAsync(() => jobs.Outbox.Count == 0).ConfigureAwait(false);
                        // The three tries of the link are over when the Admiral says that it keeps the exit.
                        await WaitUntilAsync(() => Volatile.Read(ref kept) > 0).ConfigureAwait(false);
                        AssertFalse(transport.EndedByAdmiral, "ending the link would not bring the exit back");
                        AssertFalse(transport.Received.Any(text => text.Contains("jobAck", StringComparison.Ordinal)), "neither a jobAck nor the promise of one is sent to a side that does not know it");
                        if (link == "heartbeats_off_old_admiral") AssertTrue(transport.JobAckAdvertised, "the Harbor is a current one; the Admiral does not know the flag");
                        AssertTrue(manager.IsConnected("hbr_a30"), "the link stays");
                        AssertTrue(manager.OwnedJobIds("hbr_a30").Contains("job-a30"), "the job stays owned");
                        manager.VanishedJobGrace = TimeSpan.Zero;
                        await manager.SweepAsync().ConfigureAwait(false);
                        await manager.SweepAsync().ConfigureAwait(false);
                        AssertEqual(0, listener.Exits.Count + listener.Failures.Count, "neither completed nor reported vanished while the write is refused");

                        if (!restart)
                        {
                            await fault.LiftAsync().ConfigureAwait(false);
                            await manager.SweepAsync().ConfigureAwait(false);
                            await manager.SweepAsync().ConfigureAwait(false);
                            AssertEqual("6", String.Join(",", listener.Exits), "one completion, with the real exit code");
                            AssertEqual(0, listener.Failures.Count);
                            AssertEqual((int?)6, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-a30").ConfigureAwait(false))!.ExitCode);
                            AssertEqual(0, manager.OwnedJobIds("hbr_a30").Count);
                            stop.Cancel();
                            try { await session.ConfigureAwait(false); } catch (OperationCanceledException) { }
                            return;
                        }

                        // The documented limit: the only copy of the exit went with the Admiral.
                        stop.Cancel();
                        try { await session.ConfigureAwait(false); } catch (OperationCanceledException) { }
                        await fault.LiftAsync().ConfigureAwait(false);
                        HarborConnectionManager restarted = NewRecordingManager(testDb);
                        restarted.VanishedJobGrace = TimeSpan.Zero;
                        CountingListener restored = new CountingListener();
                        restarted.RestoreJob("hbr_a30", "job-a30", 4300, restored);
                        using CancellationTokenSource stopAgain = new CancellationTokenSource();
                        Task again = NewClient("hbr_a30", runner, jobs, hideEpoch ? 50 : 0).RunSessionAsync(new HarborQueuedTransport(restarted, "hbr_a30", hideEpoch, !hideEpoch), stopAgain.Token);
                        await WaitUntilAsync(() => restarted.IsConnected("hbr_a30")).ConfigureAwait(false);
                        await restarted.SweepAsync().ConfigureAwait(false);
                        await restarted.SweepAsync().ConfigureAwait(false);
                        await WaitUntilAsync(() => restored.Failures.Count > 0).ConfigureAwait(false);
                        AssertEqual(1, restored.Failures.Count, "reported lost once");
                        AssertEqual(0, restored.Exits.Count, "the exit did not come back");
                        stopAgain.Cancel();
                        try { await again.ConfigureAwait(false); } catch (OperationCanceledException) { }
                    }));
                }
            }

            foreach (string access in new[] { "UPDATE", "SELECT" })
            {
                string refused = access;
                cases.Add(CaseAsync("legacy_link_exit_row_failure_c_job_ack" + (refused == "SELECT" ? "_read" : ""), "With heartbeats off and jobAck on both sides, an exit the database refuses (" + refused + ") stays in the outbox, is sent again after an Admiral restart and ends the job once", TestTags.Reliability, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    HarborConnectionManager manager = NewRecordingManager(testDb);
                    ControlledHarborJobRunner runner = new ControlledHarborJobRunner();
                    HarborJobState jobs = new HarborJobState();
                    CountingListener listener = new CountingListener();
                    using CancellationTokenSource stop = new CancellationTokenSource();
                    HarborQueuedTransport transport = new HarborQueuedTransport(manager, "hbr_a30c", false);
                    Task session = NewClient("hbr_a30c", runner, jobs, 0).RunSessionAsync(transport, stop.Token);
                    await WaitUntilAsync(() => jobs.Outbox.Mode != HarborJobOutboxModeEnum.Pending).ConfigureAwait(false);
                    AssertEqual(HarborJobOutboxModeEnum.Acknowledged, jobs.Outbox.Mode, "sent messages are kept until confirmed");
                    await LaunchAndStartAsync(manager, "hbr_a30c", "job-a30c", runner, listener).ConfigureAwait(false);
                    await WaitUntilAsync(() => jobs.Outbox.Count == 0).ConfigureAwait(false);

                    await using HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, refused).ConfigureAwait(false);
                    runner.Exit("job-a30c", 6);
                    await session.WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false);
                    AssertTrue(transport.EndedByAdmiral, "the refused write ended the link, so the Harbor connects again");
                    AssertEqual(1, jobs.Outbox.Snapshot().OfType<HarborExited>().Count(), "the Harbor still holds the exit");
                    AssertEqual(0, listener.Exits.Count + listener.Failures.Count, "the listener was not called");
                    AssertTrue(manager.OwnedJobIds("hbr_a30c").Contains("job-a30c"), "the job is still owned");
                    AssertEqual(1L, Acks(transport).Last(), "only the start was confirmed");

                    // The Admiral restarts while the database still refuses: its memory is gone, and the first replay is refused too.
                    HarborConnectionManager restarted = NewRecordingManager(testDb);
                    CountingListener restored = new CountingListener();
                    restarted.RestoreJob("hbr_a30c", "job-a30c", 4300, restored);
                    HarborQueuedTransport refusedAgain = new HarborQueuedTransport(restarted, "hbr_a30c", false);
                    await NewClient("hbr_a30c", runner, jobs, 0).RunSessionAsync(refusedAgain, stop.Token).WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false);
                    AssertEqual(0, Acks(refusedAgain).Count, "nothing is confirmed");
                    AssertEqual(1, jobs.Outbox.Snapshot().OfType<HarborExited>().Count(), "the exit is kept for the next link");
                    AssertEqual(0, restored.Exits.Count + restored.Failures.Count);

                    await fault.LiftAsync().ConfigureAwait(false);
                    AssertEqual(0, await restarted.SweepAsync().ConfigureAwait(false), "the Admiral keeps no copy; the Harbor has it");
                    HarborQueuedTransport last = new HarborQueuedTransport(restarted, "hbr_a30c", false);
                    Task again = NewClient("hbr_a30c", runner, jobs, 0).RunSessionAsync(last, stop.Token);
                    await WaitUntilAsync(() => restored.Exits.Count > 0 && jobs.Outbox.Count == 0).ConfigureAwait(false);
                    restarted.VanishedJobGrace = TimeSpan.Zero;
                    await restarted.SweepAsync().ConfigureAwait(false);
                    AssertEqual("6", String.Join(",", restored.Exits), "one completion, with the real exit code");
                    AssertEqual(0, restored.Failures.Count, "nothing is reported lost, so nothing is launched again");
                    AssertEqual(0, listener.Exits.Count + listener.Failures.Count);
                    HarborJobRecord row = (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-a30c").ConfigureAwait(false))!;
                    AssertEqual((int?)6, row.ExitCode, "the end is stored");
                    AssertNotNull(row.EndedUtc);
                    AssertEqual(2L, Acks(last).Last(), "and then confirmed");
                    stop.Cancel();
                    try { await again.ConfigureAwait(false); } catch (OperationCanceledException) { }
                }));
            }

            cases.Add(CaseAsync("job_ack_follows_the_stored_row", "The Admiral sends jobAck for an exit only after its row is stored and its listener was called, and a jobAck that cannot be sent changes nothing", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborConnectionManager manager = NewRecordingManager(testDb);
                CountingListener listener = new CountingListener();
                List<string> order = new List<string>();
                bool broken = false;
                HarborSendDelegate send = async (HarborMessage message, CancellationToken token) =>
                {
                    if (message is not HarborJobAck ack) return;
                    HarborJobRecord? row = await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-order").ConfigureAwait(false);
                    order.Add(ack.LastJobSequence + ":" + (row?.ExitCode?.ToString() ?? "open") + ":" + listener.Exits.Count);
                    if (broken) throw new InvalidOperationException("the socket is gone");
                };
                await manager.OnHandshakeAsync(Confirming("hbr_order"), null, null, send).ConfigureAwait(false);
                await manager.LaunchAsync("hbr_order", new HarborLaunchRequest { JobId = "job-order", Runtime = "ClaudeCode" }, listener).ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_order", new HarborStarted { JobId = "job-order", ProcessId = 1, OutboxSequence = 1 }).ConfigureAwait(false);
                broken = true;
                await manager.OnMessageAsync("hbr_order", new HarborExited { JobId = "job-order", ExitCode = 4, OutboxSequence = 2 }).ConfigureAwait(false);
                AssertEqual("1:open:0 2:4:1", String.Join(" ", order));

                // The confirmation was lost with the link: the next handshake gives it, and a replay that is under way is confirmed again.
                broken = false;
                HarborHandshakeAck next = await manager.OnHandshakeAsync(Confirming("hbr_order"), null, null, send).ConfigureAwait(false);
                AssertEqual(2L, next.LastJobSequence);
                await manager.OnMessageAsync("hbr_order", new HarborExited { JobId = "job-order", ExitCode = 4, OutboxSequence = 2 }).ConfigureAwait(false);
                AssertEqual("2:4:1", order.Last(), "the repeated exit is confirmed and not handled again");

                // What the Admiral ignores on purpose must not stay in the Harbor's outbox either.
                await manager.OnMessageAsync("hbr_order", new HarborOutput { JobId = "job-unknown", Data = "x", OutboxSequence = 3 }).ConfigureAwait(false);
                AssertEqual("3:4:1", order.Last());
            }));

            foreach (string kind in new[] { "job_ack", "old_harbor", "heartbeats_on" })
            {
                string link = kind;
                cases.Add(CaseAsync("outbox_does_not_grow_" + link, "Output of a running job does not pile up in the outbox (" + link.Replace('_', ' ') + ")", TestTags.Reliability, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    HarborConnectionManager manager = NewRecordingManager(testDb);
                    ControlledHarborJobRunner runner = new ControlledHarborJobRunner();
                    HarborJobState jobs = new HarborJobState();
                    CountingListener listener = new CountingListener();
                    using CancellationTokenSource stop = new CancellationTokenSource();
                    HarborQueuedTransport transport = new HarborQueuedTransport(manager, "hbr_grow", false, link == "old_harbor");
                    Task session = NewClient("hbr_grow", runner, jobs, link == "heartbeats_on" ? 50 : 0).RunSessionAsync(transport, stop.Token);
                    await WaitUntilAsync(() => jobs.Outbox.Mode != HarborJobOutboxModeEnum.Pending).ConfigureAwait(false);
                    AssertEqual(link == "old_harbor" ? HarborJobOutboxModeEnum.Legacy : HarborJobOutboxModeEnum.Acknowledged, jobs.Outbox.Mode);
                    await LaunchAndStartAsync(manager, "hbr_grow", "job-grow", runner, listener).ConfigureAwait(false);
                    for (int i = 0; i < 300; i++) runner.Output("job-grow", "line " + i);
                    await WaitUntilAsync(() => jobs.Outbox.Count == 0).ConfigureAwait(false);
                    await WaitUntilAsync(() => listener.Lines.Count == 300).ConfigureAwait(false);
                    AssertEqual("line 299", listener.Lines[299], "in order");
                    AssertEqual(0L, jobs.Outbox.DroppedCount, "nothing was dropped");

                    List<long> acks = Acks(transport);
                    if (link == "job_ack") AssertEqual(301L, acks.Last(), "the start and all output are confirmed");
                    else AssertEqual(0, acks.Count, "no jobAck on this link");
                    bool? promised = transport.Received.Select(HarborProtocol.Deserialize).OfType<HarborHandshakeAck>().Single().JobAcks;
                    AssertEqual(link == "old_harbor" ? null : (bool?)true, promised);
                    stop.Cancel();
                    try { await session.ConfigureAwait(false); } catch (OperationCanceledException) { }
                }));
            }

            cases.Add(CaseAsync("job_ack_waits_for_a_slow_write", "While the database holds an exit's row back, no jobAck is sent: not before a slow write ends, and not after the deadline passed", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborConnectionManager manager = NewRecordingManager(testDb);
                manager.Metrics!.JobRecords.ExitDeadline = TimeSpan.FromSeconds(1);
                List<HarborMessage> sent = new List<HarborMessage>();
                CountingListener listener = new CountingListener();
                await manager.OnHandshakeAsync(Confirming("hbr_slow"), null, null, Recorder(sent)).ConfigureAwait(false);
                await manager.LaunchAsync("hbr_slow", new HarborLaunchRequest { JobId = "job-slow", Runtime = "ClaudeCode" }, listener).ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_slow", new HarborStarted { JobId = "job-slow", ProcessId = 1, OutboxSequence = 1 }).ConfigureAwait(false);
                AssertEqual("1", Confirmed(sent), "the capture sees the confirmation of the start");
                HarborExited exited = new HarborExited { JobId = "job-slow", ExitCode = 3, OutboxSequence = 2 };

                Task slow;
                await using (HarborJobTableLock held = await HarborJobTableLock.StartOutsideAsync(testDb).ConfigureAwait(false))
                {
                    Exception? error = null;
                    try { await manager.OnMessageAsync("hbr_slow", exited).ConfigureAwait(false); }
                    catch (Exception e) { error = e; }
                    AssertTrue(error is TimeoutException, "the deadline ends the link, got " + error);
                    AssertEqual("1", Confirmed(sent), "an exit past its deadline is not confirmed");
                    AssertEqual(0, listener.Exits.Count + listener.Failures.Count);

                    manager.Metrics.JobRecords.ExitDeadline = TimeSpan.FromSeconds(10);
                    slow = Task.Run(() => manager.OnMessageAsync("hbr_slow", exited));
                    await Task.Delay(500).ConfigureAwait(false);
                    AssertFalse(slow.IsCompleted, "the write waits for the lock");
                    AssertEqual("1", Confirmed(sent), "a write under way is not confirmed");
                }

                await slow.WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false);
                AssertEqual("1,2", Confirmed(sent), "confirmed once stored");
                AssertEqual("3", String.Join(",", listener.Exits), "one completion");
                AssertEqual((int?)3, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-slow").ConfigureAwait(false))!.ExitCode);
            }));

            cases.Add(CaseAsync("job_ack_over_a_real_websocket", "Over the real link endpoint with heartbeats off, jobAck empties the outbox; a refused exit closes the socket, and the Harbor sends it again to the restarted Admiral", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborConnectionManager manager = NewRecordingManager(testDb);
                ControlledHarborJobRunner runner = new ControlledHarborJobRunner();
                HarborJobState jobs = new HarborJobState();
                CountingListener listener = new CountingListener();
                using CancellationTokenSource stop = new CancellationTokenSource();
                using (Webserver server = StartLinkServer(manager, out Uri address))
                {
                    using WebSocketHarborTransport socket = new WebSocketHarborTransport(address);
                    Task session = NewClient("hbr_ws", runner, jobs, 0).RunSessionAsync(socket, stop.Token);
                    await WaitUntilAsync(() => jobs.Outbox.Mode != HarborJobOutboxModeEnum.Pending).ConfigureAwait(false);
                    AssertEqual(HarborJobOutboxModeEnum.Acknowledged, jobs.Outbox.Mode);
                    await LaunchAndStartAsync(manager, "hbr_ws", "job-ws", runner, listener).ConfigureAwait(false);
                    for (int i = 0; i < 200; i++) runner.Output("job-ws", "line " + i);
                    await WaitUntilAsync(() => listener.Lines.Count == 200 && jobs.Outbox.Count == 0).ConfigureAwait(false);

                    await using (HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, "UPDATE").ConfigureAwait(false))
                    {
                        runner.Exit("job-ws", 6);
                        // Without heartbeats only the closed socket tells the Harbor to connect again.
                        try { await session.WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false); }
                        catch (System.Net.WebSockets.WebSocketException) { }
                        AssertEqual(1, jobs.Outbox.Snapshot().OfType<HarborExited>().Count(), "the Harbor still holds the exit");
                        AssertEqual(0, listener.Exits.Count + listener.Failures.Count);
                        server.Stop();
                    }
                }

                HarborConnectionManager restarted = NewRecordingManager(testDb);
                CountingListener restored = new CountingListener();
                restarted.RestoreJob("hbr_ws", "job-ws", 4300, restored);
                using (Webserver server = StartLinkServer(restarted, out Uri address))
                {
                    using WebSocketHarborTransport socket = new WebSocketHarborTransport(address);
                    Task again = NewClient("hbr_ws", runner, jobs, 0).RunSessionAsync(socket, stop.Token);
                    await WaitUntilAsync(() => restored.Exits.Count > 0 && jobs.Outbox.Count == 0).ConfigureAwait(false);
                    restarted.VanishedJobGrace = TimeSpan.Zero;
                    await restarted.SweepAsync().ConfigureAwait(false);
                    AssertEqual("6", String.Join(",", restored.Exits), "one completion, with the real exit code");
                    AssertEqual(0, restored.Failures.Count + listener.Exits.Count + listener.Failures.Count);
                    AssertEqual((int?)6, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-ws").ConfigureAwait(false))!.ExitCode, "the end is stored");
                    stop.Cancel();
                    try { await again.WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false); }
                    catch (Exception e) when (e is OperationCanceledException || e is System.Net.WebSockets.WebSocketException) { }
                    server.Stop();
                }
            }));

            foreach (int beat in new[] { 0, 1000 })
            {
                cases.Add(CaseAsync("new_epoch_while_an_exit_is_written_" + (beat == 0 ? "job_ack" : "heartbeats_on"), "A Harbor that restarts while the exit of its earlier process is being written counts from the start: the earlier sequence neither drops nor confirms its messages (heartbeats " + beat + " ms)", TestTags.Reliability, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    HarborConnectionManager manager = NewRetryingManager(testDb, out Task retrying);
                    HarborHandshake one = Confirming("hbr_epoch");
                    HarborHandshake two = Confirming("hbr_epoch");
                    one.JobOutboxEpoch = "epoch-one";
                    two.JobOutboxEpoch = "epoch-two";
                    one.HeartbeatIntervalMs = two.HeartbeatIntervalMs = beat;
                    List<HarborMessage> sent = new List<HarborMessage>();
                    List<HarborMessage> sentTwo = new List<HarborMessage>();
                    CountingListener first = new CountingListener();
                    await manager.OnHandshakeAsync(one, null, null, Recorder(sent)).ConfigureAwait(false);
                    await manager.LaunchAsync("hbr_epoch", new HarborLaunchRequest { JobId = "job-1", Runtime = "ClaudeCode" }, first).ConfigureAwait(false);
                    await manager.OnMessageAsync("hbr_epoch", new HarborStarted { JobId = "job-1", ProcessId = 1, OutboxSequence = 51 }).ConfigureAwait(false);
                    AssertEqual(beat == 0 ? "51" : "", Confirmed(sent), "the capture sees the confirmation of the start");

                    await using (HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, "UPDATE").ConfigureAwait(false))
                    {
                        Task writing = Task.Run(() => manager.OnMessageAsync("hbr_epoch", new HarborExited { JobId = "job-1", ExitCode = 7, OutboxSequence = 52 }));
                        await retrying.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
                        AssertEqual(0L, (await manager.OnHandshakeAsync(two, null, null, Recorder(sentTwo)).ConfigureAwait(false)).LastJobSequence);
                        await fault.LiftAsync().ConfigureAwait(false);
                        await writing.WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false);
                    }

                    AssertEqual("7", String.Join(",", first.Exits), "the exit of the earlier process still counts, once");
                    AssertEqual((int?)7, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-1").ConfigureAwait(false))!.ExitCode);
                    AssertEqual("", Confirmed(sentTwo), "its sequence is not confirmed to the new process");
                    await manager.OnMessageAsync("hbr_epoch", new HarborHeartbeat { Sequence = 1, LiveJobIds = new List<string>() }).ConfigureAwait(false);
                    AssertEqual(0L, sentTwo.OfType<HarborHeartbeatAck>().Single().LastJobSequence, "nor in a heartbeat answer");

                    CountingListener second = new CountingListener();
                    await manager.LaunchAsync("hbr_epoch", new HarborLaunchRequest { JobId = "job-2", Runtime = "ClaudeCode" }, second).ConfigureAwait(false);
                    await manager.OnMessageAsync("hbr_epoch", new HarborStarted { JobId = "job-2", ProcessId = 2, OutboxSequence = 1 }).ConfigureAwait(false);
                    await manager.OnMessageAsync("hbr_epoch", new HarborExited { JobId = "job-2", ExitCode = 5, OutboxSequence = 2 }).ConfigureAwait(false);
                    AssertTrue(second.Started, "the new process's job is reported started");
                    AssertEqual("5", String.Join(",", second.Exits), "one completion");
                    AssertEqual((int?)5, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-2").ConfigureAwait(false))!.ExitCode, "its end is stored");
                    AssertEqual(beat == 0 ? "1,2" : "", Confirmed(sentTwo));
                    AssertEqual(2L, (await manager.OnHandshakeAsync(two, null, null, Recorder(sentTwo)).ConfigureAwait(false)).LastJobSequence);
                }));

                cases.Add(CaseAsync("new_epoch_with_frames_left_on_the_old_socket_" + (beat == 0 ? "job_ack" : "heartbeats_on"), "Over the real link endpoint, what an earlier Harbor process left unread on its socket is handled in its own outbox and does not count in that of the restarted Harbor (heartbeats " + beat + " ms)", TestTags.Reliability, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    HarborConnectionManager manager = NewRetryingManager(testDb, out Task retrying);
                    using CancellationTokenSource stop = new CancellationTokenSource();
                    using Webserver server = StartLinkServer(manager, out Uri address);

                    // The earlier process, frame by frame: its link stays open and nobody answers on it, as after a crash of its computer.
                    using WebSocketHarborTransport old = new WebSocketHarborTransport(address);
                    HarborHandshake one = Confirming("hbr_left");
                    one.JobOutboxEpoch = "epoch-one";
                    one.HeartbeatIntervalMs = beat;
                    await old.ConnectAsync(stop.Token).ConfigureAwait(false);
                    await old.SendAsync(HarborProtocol.Serialize(one), stop.Token).ConfigureAwait(false);
                    AssertTrue(HarborProtocol.Deserialize((await old.ReceiveAsync(stop.Token).ConfigureAwait(false))!) is HarborHandshakeAck { Accepted: true }, "the earlier process is linked");
                    CountingListener first = new CountingListener();
                    CountingListener late = new CountingListener();
                    await manager.LaunchAsync("hbr_left", new HarborLaunchRequest { JobId = "job-1", Runtime = "ClaudeCode" }, first).ConfigureAwait(false);
                    await manager.LaunchAsync("hbr_left", new HarborLaunchRequest { JobId = "job-late", Runtime = "ClaudeCode" }, late).ConfigureAwait(false);

                    ControlledHarborJobRunner runner = new ControlledHarborJobRunner();
                    HarborJobState jobs = new HarborJobState();
                    using WebSocketHarborTransport socket = new WebSocketHarborTransport(address);
                    Task session;
                    await using (HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, "UPDATE").ConfigureAwait(false))
                    {
                        await old.SendAsync(HarborProtocol.Serialize(new HarborExited { JobId = "job-1", ExitCode = 7, OutboxSequence = 52 }), stop.Token).ConfigureAwait(false);
                        await old.SendAsync(HarborProtocol.Serialize(new HarborOutput { JobId = "job-late", Data = "late", OutboxSequence = 53 }), stop.Token).ConfigureAwait(false);
                        await retrying.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
                        session = NewClient("hbr_left", runner, jobs, beat).RunSessionAsync(socket, stop.Token);
                        await WaitUntilAsync(() => jobs.Outbox.Mode == HarborJobOutboxModeEnum.Acknowledged).ConfigureAwait(false);
                        AssertEqual(0, late.Lines.Count, "the second frame still waits behind the exit");
                        await fault.LiftAsync().ConfigureAwait(false);
                        await WaitUntilAsync(() => late.Lines.Count > 0).ConfigureAwait(false);
                    }

                    AssertEqual("7", String.Join(",", first.Exits));
                    AssertEqual("late", String.Join(",", late.Lines));
                    // One more frame on the old socket, which its endpoint reads only after it finished the one before.
                    await old.SendAsync(HarborProtocol.Serialize(new HarborOutput { JobId = "job-late", Data = "later", OutboxSequence = 54 }), stop.Token).ConfigureAwait(false);
                    await WaitUntilAsync(() => late.Lines.Count > 1).ConfigureAwait(false);

                    CountingListener second = new CountingListener();
                    await LaunchAndStartAsync(manager, "hbr_left", "job-2", runner, second).ConfigureAwait(false);
                    runner.Exit("job-2", 5);
                    await WaitUntilAsync(() => second.Exits.Count > 0 && jobs.Outbox.Count == 0).ConfigureAwait(false);
                    AssertEqual("5", String.Join(",", second.Exits), "one completion");
                    AssertEqual((int?)5, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-2").ConfigureAwait(false))!.ExitCode, "its end is stored");
                    AssertEqual(0, first.Failures.Count + late.Failures.Count + second.Failures.Count);
                    stop.Cancel();
                    try { await session.WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false); }
                    catch (Exception e) when (e is OperationCanceledException || e is System.Net.WebSockets.WebSocketException) { }
                    server.Stop();
                }));
            }

            foreach (string origin in new[] { "legacy", "heartbeats_on", "job_ack" })
            {
                foreach (string next in new[] { "older", "unnumbered", "job_ack", "heartbeats_on" })
                {
                    cases.Add(CaseAsync("exit_of_a_replaced_" + origin + "_harbor_is_kept_" + next, "The exit of a Harbor is kept although that Harbor was replaced while the exit was being written: the outbox of the earlier process is gone, whatever either link confirms (" + origin + " to " + next + ")", TestTags.Reliability, async () =>
                    {
                        using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                        HarborConnectionManager manager = NewRetryingManager(testDb, out Task retrying);
                        HarborHandshake one = origin == "job_ack" ? Confirming("hbr_upg") : Unconfirmed("hbr_upg");
                        if (origin == "heartbeats_on") one.HeartbeatIntervalMs = 15000;
                        HarborHandshake two = next == "older" || next == "unnumbered" ? Unconfirmed("hbr_upg") : Confirming("hbr_upg");
                        two.JobOutboxEpoch = next == "unnumbered" ? null : "epoch-two";
                        if (next == "heartbeats_on") two.HeartbeatIntervalMs = 15000;
                        HarborSendDelegate old = Recorder(new List<HarborMessage>());
                        CountingListener listener = new CountingListener();
                        await manager.OnHandshakeAsync(one, null, null, old).ConfigureAwait(false);
                        await manager.LaunchAsync("hbr_upg", new HarborLaunchRequest { JobId = "job-1", Runtime = "ClaudeCode" }, listener).ConfigureAwait(false);
                        await manager.OnMessageAsync("hbr_upg", new HarborStarted { JobId = "job-1", ProcessId = 1, OutboxSequence = 1 }, default, old).ConfigureAwait(false);

                        Exception? thrown = null;
                        await using (HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, "UPDATE").ConfigureAwait(false))
                        {
                            Task writing = Task.Run(() => manager.OnMessageAsync("hbr_upg", new HarborExited { JobId = "job-1", ExitCode = 0, OutboxSequence = 2 }, default, old));
                            await retrying.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
                            await manager.OnHandshakeAsync(two, null, null, Recorder(new List<HarborMessage>())).ConfigureAwait(false);
                            try { await writing.WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false); }
                            catch (Exception e) { thrown = e; }
                            await fault.LiftAsync().ConfigureAwait(false);
                        }

                        manager.VanishedJobGrace = TimeSpan.Zero;
                        await manager.SweepAsync().ConfigureAwait(false);
                        await manager.OnMessageAsync("hbr_upg", new HarborHeartbeat { Sequence = 1, LiveJobIds = new List<string>() }).ConfigureAwait(false);
                        await manager.SweepAsync().ConfigureAwait(false);
                        HarborJobRecord row = (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-1").ConfigureAwait(false))!;
                        AssertEqual("exits 0; failures 0; row 0", "exits " + String.Join(",", listener.Exits) + "; failures " + listener.Failures.Count + "; row " + (row.ExitCode?.ToString() ?? "none") + (thrown == null ? "" : "; thrown " + thrown.Message));
                    }));
                }
            }

            foreach (string origin in new[] { "legacy", "confirming" })
            {
                foreach (string refused in new[] { "UPDATE", "SELECT" })
                {
                    cases.Add(CaseAsync("late_exit_of_a_replaced_" + origin + "_harbor_is_kept" + (refused == "SELECT" ? "_read" : ""), "An exit that is read from the link of a replaced Harbor (" + origin + ") only after its successor linked, and that the database refuses (" + refused + "), is kept for the reason of its own link and counts nowhere in the successor's outbox", TestTags.Reliability, async () =>
                    {
                        using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                        await testDb.Driver.HarborJobs.CreateAsync(new HarborJobRecord { JobId = "job-late", HarborId = "hbr_late" }).ConfigureAwait(false);
                        List<string> kept = new List<string>();
                        LoggingModule logging = Logging();
                        logging.MessageLogged += entry =>
                        {
                            if (entry.Message.Contains("keeping the exit in memory", StringComparison.Ordinal)) lock (kept) kept.Add(entry.Message);
                        };
                        HarborConnectionManager manager = NewRecordingManager(testDb, logging);
                        manager.Metrics!.JobRecords.ExitRetryDelay = TimeSpan.Zero;
                        HarborSendDelegate old = Recorder(new List<HarborMessage>());
                        await manager.OnHandshakeAsync(origin == "legacy" ? Unconfirmed("hbr_late") : Confirming("hbr_late"), null, null, old).ConfigureAwait(false);
                        HarborHandshake two = Confirming("hbr_late");
                        two.JobOutboxEpoch = "epoch-two";
                        List<HarborMessage> sent = new List<HarborMessage>();
                        HarborSendDelegate current = Recorder(sent);
                        await manager.OnHandshakeAsync(two, null, null, current).ConfigureAwait(false);

                        // The job is only in the database, as after an Admiral restart, so the owner is read from there first.
                        await using (HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, refused).ConfigureAwait(false))
                        {
                            await manager.OnMessageAsync("hbr_late", new HarborExited { JobId = "job-late", ExitCode = 0, OutboxSequence = 9 }, default, old).ConfigureAwait(false);
                            AssertContains(origin == "legacy" ? "heartbeats are off" : "the Harbor restarted since", kept.Single(), "the log gives the reason of the link the exit arrived on");

                            // The same refusal on the successor's own link is not kept: that Harbor sends its exit again.
                            Exception? thrown = null;
                            try { await manager.OnMessageAsync("hbr_late", new HarborExited { JobId = "job-late", ExitCode = 3, OutboxSequence = 1 }, default, current).ConfigureAwait(false); }
                            catch (Exception e) { thrown = e; }
                            AssertNotNull(thrown, "the link that confirms is still judged by its own handshake");
                            AssertEqual(1, kept.Count, "and keeps nothing in memory");
                            await fault.LiftAsync().ConfigureAwait(false);
                        }

                        AssertEqual(1, await manager.SweepAsync().ConfigureAwait(false), "the kept exit is stored once");
                        AssertEqual((int?)0, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-late").ConfigureAwait(false))!.ExitCode);
                        AssertEqual("", Confirmed(sent), "the successor is told nothing about a message it did not send");
                        AssertEqual((long?)0, (await manager.OnHandshakeAsync(two, null, null, current).ConfigureAwait(false)).LastJobSequence, "and its sequence did not move");
                    }));
                }
            }

            cases.Add(CaseAsync("refused_exit_of_a_reconnected_harbor_is_sent_again", "A Harbor that only reconnected while its exit was being written keeps its outbox, so an exit that cannot be stored is not kept in memory but sent again", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborConnectionManager manager = NewRetryingManager(testDb, out Task retrying);
                HarborSendDelegate old = Recorder(new List<HarborMessage>());
                HarborSendDelegate current = Recorder(new List<HarborMessage>());
                CountingListener listener = new CountingListener();
                HarborExited exited = new HarborExited { JobId = "job-again", ExitCode = 0, OutboxSequence = 2 };
                await manager.OnHandshakeAsync(Confirming("hbr_again"), null, null, old).ConfigureAwait(false);
                await manager.LaunchAsync("hbr_again", new HarborLaunchRequest { JobId = "job-again", Runtime = "ClaudeCode" }, listener).ConfigureAwait(false);
                Exception? thrown = null;
                await using (HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, "UPDATE").ConfigureAwait(false))
                {
                    Task writing = Task.Run(() => manager.OnMessageAsync("hbr_again", exited, default, old));
                    await retrying.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
                    await manager.OnHandshakeAsync(Confirming("hbr_again"), null, null, current).ConfigureAwait(false);
                    try { await writing.WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false); }
                    catch (Exception e) { thrown = e; }
                    await fault.LiftAsync().ConfigureAwait(false);
                }

                AssertContains("harbor job refused", thrown?.Message ?? "", "the exit is not confirmed");
                AssertEqual(0, await manager.SweepAsync().ConfigureAwait(false), "nothing was kept in memory");
                AssertEqual(0, listener.Exits.Count);
                await manager.OnMessageAsync("hbr_again", exited, default, current).ConfigureAwait(false);
                AssertEqual("0", String.Join(",", listener.Exits), "the replay completes the job once");
                AssertEqual((int?)0, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-again").ConfigureAwait(false))!.ExitCode);
            }));

            cases.Add(CaseAsync("refused_exit_when_the_same_process_turns_heartbeats_off", "A Harbor process that reconnects with heartbeats off while its exit is being written still has its outbox: the exit is not kept for the earlier link, and the replay that the new link does not confirm is kept and ends the job once", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborConnectionManager manager = NewRetryingManager(testDb, out Task retrying);
                HarborSendDelegate old = Recorder(new List<HarborMessage>());
                HarborSendDelegate current = Recorder(new List<HarborMessage>());
                CountingListener listener = new CountingListener();
                HarborExited exited = new HarborExited { JobId = "job-off", ExitCode = 0, OutboxSequence = 2 };
                HarborHandshake one = Unconfirmed("hbr_off");
                one.HeartbeatIntervalMs = 15000;
                await manager.OnHandshakeAsync(one, null, null, old).ConfigureAwait(false);
                await manager.LaunchAsync("hbr_off", new HarborLaunchRequest { JobId = "job-off", Runtime = "ClaudeCode" }, listener).ConfigureAwait(false);
                Exception? thrown = null;
                await using (HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, "UPDATE").ConfigureAwait(false))
                {
                    Task writing = Task.Run(() => manager.OnMessageAsync("hbr_off", exited, default, old));
                    await retrying.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
                    await manager.OnHandshakeAsync(Unconfirmed("hbr_off"), null, null, current).ConfigureAwait(false);
                    try { await writing.WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false); }
                    catch (Exception e) { thrown = e; }
                    AssertContains("harbor job refused", thrown?.Message ?? "", "the earlier link is judged by its own handshake, and its outbox still exists");
                    AssertEqual(0, await manager.SweepAsync().ConfigureAwait(false), "nothing was kept for the earlier link");

                    await manager.OnMessageAsync("hbr_off", exited, default, current).ConfigureAwait(false);
                    AssertEqual(0, listener.Exits.Count, "the replay cannot be stored yet");
                    await fault.LiftAsync().ConfigureAwait(false);
                }

                AssertEqual(1, await manager.SweepAsync().ConfigureAwait(false), "the replay was kept and is stored once");
                AssertEqual(0, await manager.SweepAsync().ConfigureAwait(false));
                AssertEqual("exits 0; failures 0", "exits " + String.Join(",", listener.Exits) + "; failures " + listener.Failures.Count);
                AssertEqual((int?)0, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-off").ConfigureAwait(false))!.ExitCode);
            }));

            cases.Add(CaseAsync("kept_exit_of_a_replaced_harbor_needs_its_owner", "An exit kept because its confirming Harbor was replaced is still no authority: when the owner can be read again, a job of another Harbor is left alone and nothing stays in memory", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                await testDb.Driver.HarborJobs.CreateAsync(new HarborJobRecord { JobId = "job-theirs", HarborId = "hbr_owner" }).ConfigureAwait(false);
                List<string> log = new List<string>();
                LoggingModule logging = Logging();
                logging.MessageLogged += entry => { lock (log) log.Add(entry.Message); };
                HarborConnectionManager manager = NewRecordingManager(testDb, logging);
                HarborSendDelegate old = Recorder(new List<HarborMessage>());
                HarborHandshake two = Confirming("hbr_other");
                two.JobOutboxEpoch = "epoch-two";
                await manager.OnHandshakeAsync(Confirming("hbr_other"), null, null, old).ConfigureAwait(false);
                await manager.OnHandshakeAsync(two, null, null, Recorder(new List<HarborMessage>())).ConfigureAwait(false);
                await using (HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, "SELECT").ConfigureAwait(false))
                {
                    await manager.OnMessageAsync("hbr_other", new HarborExited { JobId = "job-theirs", ExitCode = 0, OutboxSequence = 2 }, default, old).ConfigureAwait(false);
                    await fault.LiftAsync().ConfigureAwait(false);
                }

                lock (log) AssertEqual(1, log.Count(line => line.Contains("keeping the exit in memory", StringComparison.Ordinal)), "the exit was kept while the owner could not be read");
                AssertEqual(0, await manager.SweepAsync().ConfigureAwait(false), "the exit of a foreign job is not stored");
                AssertEqual(0, await manager.SweepAsync().ConfigureAwait(false));
                lock (log) AssertEqual(1, log.Count(line => line.Contains("does not own the referenced job", StringComparison.Ordinal)), "it is dropped once, not tried again");
                HarborJobRecord row = (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-theirs").ConfigureAwait(false))!;
                AssertNull(row.ExitCode);
                AssertEqual("hbr_owner", row.HarborId);
            }));

            cases.Add(CaseAsync("same_epoch_while_an_exit_is_written", "A Harbor that only reconnects while its exit is being written gets that exit confirmed on the new link, and its replay is dropped", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborConnectionManager manager = NewRetryingManager(testDb, out Task retrying);
                List<HarborMessage> sent = new List<HarborMessage>();
                CountingListener listener = new CountingListener();
                HarborExited exited = new HarborExited { JobId = "job-same", ExitCode = 7, OutboxSequence = 52 };
                await manager.OnHandshakeAsync(Confirming("hbr_same"), null, null, Recorder(new List<HarborMessage>())).ConfigureAwait(false);
                await manager.LaunchAsync("hbr_same", new HarborLaunchRequest { JobId = "job-same", Runtime = "ClaudeCode" }, listener).ConfigureAwait(false);
                await using (HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, "UPDATE").ConfigureAwait(false))
                {
                    Task writing = Task.Run(() => manager.OnMessageAsync("hbr_same", exited));
                    await retrying.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
                    await manager.OnHandshakeAsync(Confirming("hbr_same"), null, null, Recorder(sent)).ConfigureAwait(false);
                    AssertEqual("", Confirmed(sent), "not confirmed before it is stored");
                    await fault.LiftAsync().ConfigureAwait(false);
                    await writing.WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false);
                }

                AssertEqual("52", Confirmed(sent), "confirmed on the link that is open now");
                await manager.OnMessageAsync("hbr_same", exited).ConfigureAwait(false);
                AssertEqual("52,52", Confirmed(sent), "the replay is confirmed again");
                AssertEqual("7", String.Join(",", listener.Exits), "and not handled again");
            }));

            cases.Add(CaseAsync("outbox_follows_an_admiral_upgrade_and_downgrade", "One Harbor without heartbeats keeps what it sent only while its Admiral knows jobAck, and nothing is lost, repeated or left behind when that changes", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ControlledHarborJobRunner runner = new ControlledHarborJobRunner();
                HarborJobState jobs = new HarborJobState();
                CountingListener listener = new CountingListener();
                HarborConnectionManager? earlier = null;
                int line = 0;
                foreach (bool older in new[] { true, false, true })
                {
                    HarborConnectionManager manager = NewRecordingManager(testDb);
                    if (earlier != null) manager.RestoreJob("hbr_roll", "job-roll", 4300, listener);
                    using CancellationTokenSource stop = new CancellationTokenSource();
                    HarborQueuedTransport transport = new HarborQueuedTransport(manager, "hbr_roll", false, older);
                    Task session = NewClient("hbr_roll", runner, jobs, 0).RunSessionAsync(transport, stop.Token);
                    await WaitUntilAsync(() => jobs.Outbox.Mode == (older ? HarborJobOutboxModeEnum.Legacy : HarborJobOutboxModeEnum.Acknowledged)).ConfigureAwait(false);
                    if (earlier == null) await LaunchAndStartAsync(manager, "hbr_roll", "job-roll", runner, listener).ConfigureAwait(false);
                    int expected = line + 2;
                    runner.Output("job-roll", "line " + expected);
                    await WaitUntilAsync(() => listener.Lines.LastOrDefault() == "line " + expected && jobs.Outbox.Count == 0).ConfigureAwait(false);
                    AssertEqual(!older, Acks(transport).Count > 0, "jobAck only from the Admiral that knows it");
                    stop.Cancel();
                    try { await session.ConfigureAwait(false); } catch (OperationCanceledException) { }

                    // Produced while no Admiral is there; the next one gets it first.
                    line = expected + 1;
                    runner.Output("job-roll", "line " + line);
                    AssertEqual(1, jobs.Outbox.Count);
                    earlier = manager;
                }

                AssertEqual("line 2,line 3,line 5,line 6,line 8", String.Join(",", listener.Lines), "every line once, in order");
                AssertEqual(0L, jobs.Outbox.DroppedCount);
                AssertEqual(0, listener.Exits.Count + listener.Failures.Count);
            }));

            cases.Add(CaseAsync("legacy_link_keeps_an_exit_whose_owner_cannot_be_read", "On a link that does not confirm results, the exit of a job that is only in the database is kept while the database refuses to say who owns it; a job of another Harbor is then ignored", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                foreach (string job in new[] { "job-mine", "job-theirs" })
                    await testDb.Driver.HarborJobs.CreateAsync(new HarborJobRecord { JobId = job, HarborId = job == "job-mine" ? "hbr_owner" : "hbr_other" }).ConfigureAwait(false);
                HarborConnectionManager manager = NewRecordingManager(testDb);
                await manager.OnHandshakeAsync(new HarborHandshake { HarborId = "hbr_owner", Name = "Rig", ProtocolVersion = HarborProtocol.Version, HeartbeatIntervalMs = 0 }, null, null, Recorder(new List<HarborMessage>())).ConfigureAwait(false);

                await using HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, "SELECT").ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_owner", new HarborExited { JobId = "job-mine", ExitCode = 2 }).ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_owner", new HarborExited { JobId = "job-theirs", ExitCode = 2 }).ConfigureAwait(false);
                await fault.LiftAsync().ConfigureAwait(false);
                await manager.SweepAsync().ConfigureAwait(false);
                AssertEqual((int?)2, (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-mine").ConfigureAwait(false))!.ExitCode, "stored once the owner could be read");
                AssertNull((await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-theirs").ConfigureAwait(false))!.EndedUtc, "a Harbor cannot end another Harbor's job");
            }));

            cases.Add(CaseAsync("kept_exits_are_stored_by_the_background_sweep", "Exits kept on a link that does not confirm results are written again on their own after that link closed, each completing its own job once", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborConnectionManager manager = NewRecordingManager(testDb);
                manager.SweepInterval = TimeSpan.FromMilliseconds(100);
                manager.VanishedJobGrace = TimeSpan.Zero;
                await manager.OnHandshakeAsync(Unconfirmed("hbr_loop"), null, null, Recorder(new List<HarborMessage>())).ConfigureAwait(false);
                CountingListener[] listeners = new[] { new CountingListener(), new CountingListener() };
                for (int i = 0; i < 2; i++)
                {
                    await manager.LaunchAsync("hbr_loop", new HarborLaunchRequest { JobId = "job-loop-" + i, Runtime = "ClaudeCode" }, listeners[i]).ConfigureAwait(false);
                    await manager.OnMessageAsync("hbr_loop", new HarborStarted { JobId = "job-loop-" + i, ProcessId = 10 + i }).ConfigureAwait(false);
                }

                await using HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, "UPDATE").ConfigureAwait(false);
                for (int i = 0; i < 2; i++)
                    await manager.OnMessageAsync("hbr_loop", new HarborExited { JobId = "job-loop-" + i, ExitCode = 20 + i }).ConfigureAwait(false);

                // The Harbor comes back without the jobs, then goes away: neither may pass for a vanished job.
                await manager.OnHandshakeAsync(Unconfirmed("hbr_loop"), null, null, Recorder(new List<HarborMessage>())).ConfigureAwait(false);
                await manager.OnDisconnectedAsync("hbr_loop").ConfigureAwait(false);
                await Task.Delay(500).ConfigureAwait(false);
                AssertFalse(manager.IsConnected("hbr_loop"));
                AssertEqual(0, listeners.Sum(item => item.Exits.Count + item.Failures.Count), "nothing completes or vanishes while the write is refused");
                AssertEqual(2, manager.OwnedJobIds("hbr_loop").Count, "both jobs stay owned");

                await fault.LiftAsync().ConfigureAwait(false);
                await WaitUntilAsync(() => listeners.All(item => item.Exits.Count > 0)).ConfigureAwait(false);
                await Task.Delay(300).ConfigureAwait(false);
                for (int i = 0; i < 2; i++)
                {
                    AssertEqual((20 + i).ToString(), String.Join(",", listeners[i].Exits), "one completion with the job's own exit code");
                    AssertEqual(0, listeners[i].Failures.Count);
                    HarborJobRecord row = (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-loop-" + i).ConfigureAwait(false))!;
                    AssertEqual((int?)(20 + i), row.ExitCode);
                    AssertEqual(HarborJobOutcomeEnum.Failed, row.Outcome, "the exit wins over a lost verdict");
                }
            }));

            cases.Add(CaseAsync("stop_while_an_exit_is_kept", "A stop of a job whose exit waits for the database is sent, and the exit is stored as stopped without calling the listener that was given up", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborConnectionManager manager = NewRecordingManager(testDb);
                List<HarborMessage> sent = new List<HarborMessage>();
                CountingListener listener = new CountingListener();
                await manager.OnHandshakeAsync(Unconfirmed("hbr_kept"), null, null, Recorder(sent)).ConfigureAwait(false);
                await manager.LaunchAsync("hbr_kept", new HarborLaunchRequest { JobId = "job-kept", Runtime = "ClaudeCode" }, listener).ConfigureAwait(false);
                await using HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, "UPDATE").ConfigureAwait(false);
                await manager.OnMessageAsync("hbr_kept", new HarborExited { JobId = "job-kept", ExitCode = 143 }).ConfigureAwait(false);
                await manager.KillJobAsync("hbr_kept", "job-kept", 1000).ConfigureAwait(false);
                AssertEqual(1, sent.OfType<HarborKillRequest>().Count());
                await fault.LiftAsync().ConfigureAwait(false);
                AssertEqual(1, await manager.SweepAsync().ConfigureAwait(false), "the kept exit was stored");
                AssertEqual(0, await manager.SweepAsync().ConfigureAwait(false), "and is not kept any more");
                HarborJobRecord row = (await testDb.Driver.HarborJobs.ReadByJobIdAsync("job-kept").ConfigureAwait(false))!;
                AssertEqual((int?)143, row.ExitCode);
                AssertEqual(HarborJobOutcomeEnum.Stopped, row.Outcome);
                AssertEqual(0, listener.Exits.Count + listener.Failures.Count);
            }));

            cases.Add(CaseAsync("link_kind_follows_the_latest_handshake", "The Admiral logs which link does not confirm results and why, says nothing for one that does, and judges a refused exit by the latest handshake", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                List<string> warnings = new List<string>();
                LoggingModule logging = Logging();
                logging.MessageLogged += entry =>
                {
                    if (entry.Severity == Severity.Warn && entry.Message.Contains("does not confirm results: ", StringComparison.Ordinal)) lock (warnings) warnings.Add(entry.Message);
                };
                HarborConnectionManager manager = new HarborConnectionManager(new HarborService(testDb.Driver, logging), logging, null) { SweepInterval = TimeSpan.Zero };
                manager.Metrics = new HarborMetricsRecorder(testDb.Driver, logging, new Armada.Core.Settings.HarborServerSettings());
                HarborHandshake off = Handshake("hbr_kind", "epoch-1");
                off.HeartbeatIntervalMs = 0;
                await manager.OnHandshakeAsync(off, null, null, Recorder(new List<HarborMessage>())).ConfigureAwait(false);
                AssertContains("heartbeats are off", warnings.Single());
                HarborHandshake old = Handshake("hbr_kind", "epoch-1");
                old.JobOutboxEpoch = null;
                await manager.OnHandshakeAsync(old, null, null, Recorder(new List<HarborMessage>())).ConfigureAwait(false);
                AssertEqual(2, warnings.Count);
                AssertContains("does not number its job messages", warnings[1]);
                AssertContains("hbr_kind", warnings[1]);

                await manager.OnHandshakeAsync(Handshake("hbr_kind", "epoch-1"), null, null, Recorder(new List<HarborMessage>())).ConfigureAwait(false);
                AssertEqual(2, warnings.Count, "a link that confirms is not warned about");
                await manager.OnHandshakeAsync(Confirming("hbr_kind"), null, null, Recorder(new List<HarborMessage>())).ConfigureAwait(false);
                AssertEqual(2, warnings.Count, "neither is a link without heartbeats that confirms with jobAck");
                HarborHandshake unnumbered = Confirming("hbr_kind");
                unnumbered.JobOutboxEpoch = null;
                HarborHandshakeAck none = await manager.OnHandshakeAsync(unnumbered, null, null, Recorder(new List<HarborMessage>())).ConfigureAwait(false);
                AssertEqual(3, warnings.Count, "without sequences there is nothing a jobAck could confirm");
                AssertNull(none.JobAcks);
                await manager.OnHandshakeAsync(Confirming("hbr_kind"), null, null, Recorder(new List<HarborMessage>())).ConfigureAwait(false);
                CountingListener listener = new CountingListener();
                await manager.LaunchAsync("hbr_kind", new HarborLaunchRequest { JobId = "job-kind", Runtime = "ClaudeCode" }, listener).ConfigureAwait(false);
                await using HarborJobTableFault fault = await HarborJobTableFault.StartAsync(testDb, "UPDATE").ConfigureAwait(false);
                Exception? refused = null;
                try { await manager.OnMessageAsync("hbr_kind", new HarborExited { JobId = "job-kind", ExitCode = 0, OutboxSequence = 1 }).ConfigureAwait(false); }
                catch (Exception e) { refused = e; }
                AssertContains("harbor job refused", refused?.Message ?? "", "the link confirms now, so the Harbor sends the exit again");
                await fault.LiftAsync().ConfigureAwait(false);
                AssertEqual(0, await manager.SweepAsync().ConfigureAwait(false), "nothing was kept in memory");
                AssertEqual(0, listener.Exits.Count);
            }));

            cases.Add(CaseAsync("superseded_link_fails_pending_requests", "A request sent over a Harbor link that a reconnect replaces fails at once instead of waiting out its timeout", TestTags.Reliability, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    HarborConnectionManager manager = NewManager(testDb);
                    List<HarborMessage> sent = new List<HarborMessage>();
                    await manager.OnHandshakeAsync(Handshake("hbr_swap", "epoch-1"), null, null, Recorder(sent)).ConfigureAwait(false);

                    HarborGitRequest request = new HarborGitRequest { RequestId = Guid.NewGuid().ToString("N"), Executable = "git", WorkingDirectory = String.Empty, Arguments = new List<string> { "status" } };
                    Task<HarborGitResult?> pending = manager.SendGitAsync("hbr_swap", request, 60000);
                    await Task.Delay(50).ConfigureAwait(false);
                    AssertFalse(pending.IsCompleted, "no reply yet");

                    await manager.OnHandshakeAsync(Handshake("hbr_swap", "epoch-1"), null, null, Recorder(sent)).ConfigureAwait(false);
                    Task finished = await Task.WhenAny(pending, Task.Delay(5000)).ConfigureAwait(false);
                    AssertTrue(Object.ReferenceEquals(finished, pending), "the request ended when its link was replaced, not after 60 seconds");
                    bool failed = false;
                    try { await pending.ConfigureAwait(false); }
                    catch (InvalidOperationException) { failed = true; }
                    AssertTrue(failed, "the caller learns the request cannot be answered");
                }
            }));

            cases.Add(CaseAsync("reconnect_restarts_vanished_job_grace", "A job missing from heartbeats before a reconnect gets a fresh grace period on the new link instead of being declared lost at once", TestTags.Reliability, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    HarborConnectionManager manager = NewManager(testDb);
                    manager.VanishedJobGrace = TimeSpan.FromMilliseconds(1000);
                    List<HarborMessage> sent = new List<HarborMessage>();
                    await manager.OnHandshakeAsync(Handshake("hbr_grace", "epoch-1"), null, null, Recorder(sent)).ConfigureAwait(false);

                    RecordingHarborJobListener listener = new RecordingHarborJobListener();
                    await manager.LaunchAsync("hbr_grace", new HarborLaunchRequest { JobId = "job-g", Runtime = "ClaudeCode", WorkingDirectory = "/w" }, listener).ConfigureAwait(false);
                    await manager.OnMessageAsync("hbr_grace", new HarborStarted { JobId = "job-g", ProcessId = 1, OutboxSequence = 1 }).ConfigureAwait(false);
                    await manager.OnMessageAsync("hbr_grace", new HarborHeartbeat { Sequence = 1, LiveJobIds = new List<string>() }).ConfigureAwait(false);

                    await Task.Delay(700).ConfigureAwait(false);
                    await manager.OnHandshakeAsync(Handshake("hbr_grace", "epoch-1"), null, null, Recorder(sent)).ConfigureAwait(false);
                    await Task.Delay(400).ConfigureAwait(false);
                    await manager.OnMessageAsync("hbr_grace", new HarborHeartbeat { Sequence = 2, LiveJobIds = new List<string>() }).ConfigureAwait(false);
                    AssertNull(listener.Failure, "over a full grace after first going missing, but only just measured on the new link: not lost yet");

                    await Task.Delay(1100).ConfigureAwait(false);
                    await manager.OnMessageAsync("hbr_grace", new HarborHeartbeat { Sequence = 3, LiveJobIds = new List<string>() }).ConfigureAwait(false);
                    AssertNotNull(listener.Failure, "still missing after a full grace on the new link: reported lost");
                }
            }));

            cases.Add(CaseAsync("slow_stop_does_not_block_the_harbor_link", "A job stop that waits for its process does not hold up the Harbor's other requests", TestTags.Reliability, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    HarborConnectionManager manager = NewManager(testDb);
                    BlockingStopRunner runner = new BlockingStopRunner();
                    LoopbackHarborSession session = await LoopbackHarborSession.ConnectAsync(manager, "hbr_slowstop", NewClient("hbr_slowstop", runner, new HarborJobState(), 0)).ConfigureAwait(false);
                    try
                    {
                        RecordingHarborJobListener listener = new RecordingHarborJobListener();
                        await manager.LaunchAsync("hbr_slowstop", new HarborLaunchRequest { JobId = "job-s", Runtime = "ClaudeCode", WorkingDirectory = "/w" }, listener).ConfigureAwait(false);
                        await manager.KillJobAsync("hbr_slowstop", "job-s", 10000).ConfigureAwait(false);
                        await WaitUntilAsync(() => runner.StopRequested).ConfigureAwait(false);

                        HarborGitRequest request = new HarborGitRequest { RequestId = Guid.NewGuid().ToString("N"), Executable = "git", WorkingDirectory = String.Empty, Arguments = new List<string> { "status" } };
                        HarborGitResult? result = await manager.SendGitAsync("hbr_slowstop", request, 5000).ConfigureAwait(false);
                        AssertNotNull(result, "the git request was answered while the stop was still waiting");
                    }
                    finally
                    {
                        runner.Release();
                        await session.DropAsync().ConfigureAwait(false);
                    }
                }
            }));

            cases.Add(CaseAsync("outbox_acknowledgement_modes", "The outbox keeps sent messages until acknowledged, drops them once written for an Admiral that does not acknowledge, and replays the rest on the next session", TestTags.Positive, () =>
            {
                HarborJobOutbox outbox = new HarborJobOutbox();
                outbox.Add(new HarborStarted { JobId = "j" });
                outbox.Add(new HarborOutput { JobId = "j", Data = "1" });
                outbox.Add(new HarborExited { JobId = "j" });

                outbox.BeginSession();
                SendNext(outbox);
                SendNext(outbox);
                AssertEqual(HarborJobOutboxModeEnum.Pending, outbox.Mode);
                AssertEqual(3, outbox.Count, "before the acknowledgement, sent messages are kept");
                outbox.SetAcknowledgementMode(1);
                AssertEqual(2, outbox.Count, "acknowledged messages are dropped");
                outbox.Acknowledge(2);
                AssertEqual(1, outbox.Count);
                AssertEqual(1, outbox.UnsentCount, "the exit is still to be sent");

                outbox.BeginSession();
                outbox.SetAcknowledgementMode(null);
                HarborMessage? next = SendNext(outbox);
                AssertTrue(next is HarborExited, "the next session replays the exit");
                AssertEqual(0, outbox.Count, "an Admiral that does not acknowledge: written messages are dropped");
                return Task.CompletedTask;
            }));

            cases.Add(CaseAsync("outbox_is_bounded_and_keeps_lifecycle", "A full outbox drops the oldest output and keeps started and exited", TestTags.Negative, () =>
            {
                HarborJobOutbox outbox = new HarborJobOutbox { MaxMessages = 16 };
                outbox.Add(new HarborStarted { JobId = "j" });
                for (int i = 0; i < 40; i++) outbox.Add(new HarborOutput { JobId = "j", Data = "line " + i });
                outbox.Add(new HarborExited { JobId = "j", ExitCode = 0 });

                List<HarborMessage> held = outbox.Snapshot();
                AssertEqual(16, held.Count, "bounded");
                AssertTrue(held[0] is HarborStarted, "started is kept");
                AssertTrue(held[held.Count - 1] is HarborExited, "exited is kept");
                AssertEqual("line 39", ((HarborOutput)held[held.Count - 2]).Data, "the newest output is kept");
                AssertEqual(26L, outbox.DroppedCount, "the oldest output was dropped");
                long previous = 0;
                foreach (HarborMessage message in held)
                {
                    AssertTrue(message.OutboxSequence.HasValue && message.OutboxSequence.Value > previous, "sequences increase");
                    previous = message.OutboxSequence!.Value;
                }

                return Task.CompletedTask;
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Harbor Job Outbox", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static HarborMessage? SendNext(HarborJobOutbox outbox)
        {
            if (!outbox.TryPeekNext(out HarborMessage? message) || message == null) return null;
            outbox.MarkSent(message);
            return message;
        }

        private static HarborLinkClient NewClient(string harborId, IHarborJobRunner runner, HarborJobState jobs, int heartbeatMs)
        {
            HarborLinkClient client = new HarborLinkClient(harborId, "Rig", new List<HarborCapability> { new HarborCapability { Name = "ClaudeCode" } }, 4,
                new StubHostCommandExecutor(new HostCommandResult { ExitCode = 0 }), Logging(), heartbeatMs, null, runner);
            client.JobState = jobs;
            return client;
        }

        private static HarborConnectionManager NewManager(TestDatabase testDb, LoggingModule? logging = null)
        {
            HarborConnectionManager manager = new HarborConnectionManager(new HarborService(testDb.Driver, Logging()), logging ?? Logging(), null);
            manager.SweepInterval = TimeSpan.Zero;
            return manager;
        }

        private static HarborConnectionManager NewRecordingManager(TestDatabase testDb, LoggingModule? logging = null)
        {
            HarborConnectionManager manager = NewManager(testDb, logging);
            manager.Metrics = new HarborMetricsRecorder(testDb.Driver, Logging(), new Armada.Core.Settings.HarborServerSettings());
            return manager;
        }

        // The task ends when the first try to store an exit failed; the second one comes a second later.
        private static HarborConnectionManager NewRetryingManager(TestDatabase testDb, out Task retrying)
        {
            TaskCompletionSource<bool> failed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            LoggingModule logging = Logging();
            logging.MessageLogged += entry =>
            {
                if (entry.Message.Contains("to store the exit of job", StringComparison.Ordinal)) failed.TrySetResult(true);
            };
            HarborConnectionManager manager = NewManager(testDb);
            manager.Metrics = new HarborMetricsRecorder(testDb.Driver, logging, new Armada.Core.Settings.HarborServerSettings());
            manager.Metrics.JobRecords.ExitRetryDelay = TimeSpan.FromSeconds(1);
            retrying = failed.Task;
            return manager;
        }

        private static async Task LaunchAndStartAsync(HarborConnectionManager manager, string harborId, string jobId, ControlledHarborJobRunner runner, CountingListener listener)
        {
            await manager.LaunchAsync(harborId, new HarborLaunchRequest { JobId = jobId, Runtime = "ClaudeCode", WorkingDirectory = "/w" }, listener).ConfigureAwait(false);
            await WaitUntilAsync(() => runner.Launched(jobId)).ConfigureAwait(false);
            runner.Start(jobId, 4300);
            await WaitUntilAsync(() => listener.Started).ConfigureAwait(false);
        }

        private static HarborHandshake Unconfirmed(string harborId)
        {
            HarborHandshake handshake = Handshake(harborId, "epoch-off");
            handshake.HeartbeatIntervalMs = 0;
            return handshake;
        }

        private static HarborHandshake Confirming(string harborId)
        {
            HarborHandshake handshake = Unconfirmed(harborId);
            handshake.Capabilities!.Add(new HarborCapability { Name = HarborCapabilityFlags.JobAck, Available = true });
            return handshake;
        }

        private static List<long> Acks(HarborQueuedTransport transport)
        {
            return transport.Received.Select(HarborProtocol.Deserialize).OfType<HarborJobAck>().Select(ack => ack.LastJobSequence).ToList();
        }

        private static string Confirmed(List<HarborMessage> sent)
        {
            lock (sent) return String.Join(",", sent.OfType<HarborJobAck>().Select(ack => ack.LastJobSequence));
        }

        private static Webserver StartLinkServer(HarborConnectionManager manager, out Uri address)
        {
            int port = 0;
            Webserver server = TestPorts.StartOnFreePorts(1, ports =>
            {
                WebserverSettings settings = new WebserverSettings { Hostname = "127.0.0.1", Port = ports[0] };
                settings.WebSockets.Enable = true;
                Webserver candidate = new Webserver(settings, ctx => ctx.Response.Send());
                candidate.WebSocket("/harbor", new Armada.Server.HarborLinkEndpoint(manager, new Armada.Core.Settings.HarborServerSettings(), Logging()).HandleWebSocketAsync);
                candidate.Start();
                port = ports[0];
                return candidate;
            });
            address = new Uri("ws://127.0.0.1:" + port + "/harbor");
            return server;
        }

        private static HarborHandshake Handshake(string harborId, string epoch, params string[] liveJobIds)
        {
            return new HarborHandshake
            {
                HarborId = harborId,
                Name = "Rig",
                ProtocolVersion = HarborProtocol.Version,
                MaxConcurrentJobs = 4,
                JobOutboxEpoch = epoch,
                LiveJobIds = new List<string>(liveJobIds),
                Capabilities = new List<HarborCapability> { new HarborCapability { Name = "ClaudeCode", Available = true } }
            };
        }

        private static HarborSendDelegate Recorder(List<HarborMessage> sink)
        {
            return (HarborMessage message, CancellationToken token) =>
            {
                lock (sink) sink.Add(message);
                return Task.CompletedTask;
            };
        }

        private static async Task WaitUntilAsync(Func<bool> condition)
        {
            MonotonicDeadline deadline = MonotonicDeadline.After(TimeSpan.FromSeconds(10));
            while (!condition())
            {
                if (deadline.Passed) throw new TimeoutException("condition not met within 10 s");
                await Task.Delay(10).ConfigureAwait(false);
            }
        }

        private static LoggingModule Logging()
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

        #region Private-Classes

        private sealed class BlockingStopRunner : IHarborJobRunner
        {
            private readonly TaskCompletionSource<bool> _Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            public bool StopRequested { get; private set; } = false;

            public Task StartAsync(HarborLaunchRequest request, string? mcpBaseUrl, Action<int> onStarted, Action<HarborOutputStreamEnum, string> onOutput, Action<int> onExited, CancellationToken token)
            {
                return Task.CompletedTask;
            }

            public string? ResolveWorkingDirectory(HarborLaunchRequest request)
            {
                return request.WorkingDirectory;
            }

            public async Task StopAsync(string jobId, int gracefulTimeoutMs, CancellationToken token)
            {
                StopRequested = true;
                await _Gate.Task.ConfigureAwait(false);
            }

            public void Release()
            {
                _Gate.TrySetResult(true);
            }
        }

        private sealed class CountingListener : IHarborJobListener
        {
            public bool Started { get; private set; } = false;

            public List<int> Exits { get; } = new List<int>();

            public List<string> Failures { get; } = new List<string>();

            public List<string> Lines { get; } = new List<string>();

            public void OnStarted(int processId)
            {
                Started = true;
            }

            public void OnOutput(HarborOutputStreamEnum stream, string data)
            {
                Lines.Add(data);
            }

            public void OnActivity(RuntimeActivity activity)
            {
            }

            public void OnExited(int exitCode)
            {
                Exits.Add(exitCode);
            }

            public void OnFailed(string message)
            {
                Failures.Add(message);
            }
        }

        private sealed class FailingOnceListener : IHarborJobListener
        {
            public List<string> Output { get; } = new List<string>();

            private bool _Failed = false;

            public void OnStarted(int processId)
            {
            }

            public void OnOutput(HarborOutputStreamEnum stream, string data)
            {
                if (!_Failed)
                {
                    _Failed = true;
                    throw new InvalidOperationException("simulated handler fault");
                }
                Output.Add(data);
            }

            public void OnActivity(RuntimeActivity activity)
            {
            }

            public void OnExited(int exitCode)
            {
            }

            public void OnFailed(string message)
            {
            }
        }

        #endregion
    }
}
