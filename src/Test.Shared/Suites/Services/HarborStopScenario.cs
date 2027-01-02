namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A mission whose agent runs on a stand-in Harbor and that somebody tries to stop, through the real stop handler, remote
    /// runtime, exit observer, run tokens, job rows and health check. One settable clock drives the health check and the link.
    /// </summary>
    public sealed class HarborStopScenario
    {
        #region Public-Members

        /// <summary>The running Admiral; <see cref="RestartAsync"/> replaces it.</summary>
        public HarborJobAdmiral Admiral { get; private set; }

        /// <summary>The mission's identifier.</summary>
        public string MissionId { get; private set; } = String.Empty;

        /// <summary>The mission's Harbor job.</summary>
        public string JobId { get; private set; } = String.Empty;

        /// <summary>The run token the agent got at its launch.</summary>
        public string Token { get; private set; } = String.Empty;

        /// <summary>Launches sent to the Harbor in all lives.</summary>
        public int Launches => _EarlierLaunches + Admiral.Launches.Count;

        #endregion

        #region Private-Members

        private readonly TestDatabase _Database;
        private readonly SettableTimeProvider _Clock = new SettableTimeProvider();
        private int _EarlierLaunches = 0;
        private long _Sequence = 0;

        #endregion

        #region Constructors-and-Factories

        private HarborStopScenario(TestDatabase database)
        {
            _Database = database;
            _Clock.Advance(DateTimeOffset.UtcNow - _Clock.GetUtcNow());
            Admiral = new HarborJobAdmiral(database, null, _Clock);
            ArmadaSettings settings = Admiral.Settings;
            settings.RequireHarborForLaunch = true;
            settings.HarborDisconnectGraceMinutes = 1;
            settings.StallThresholdMinutes = 10;
            settings.MaxMissionRuntimeMinutes = 0;
            settings.MaxRecoveryAttempts = 3;
        }

        /// <summary>
        /// Launch the mission on the linked Harbor.
        /// </summary>
        /// <param name="database">Test database.</param>
        /// <returns>The scenario.</returns>
        public static async Task<HarborStopScenario> StartAsync(TestDatabase database)
        {
            HarborStopScenario scenario = new HarborStopScenario(database);
            Mission mission = await scenario.Admiral.CreateMissionAsync(DutyEnum.Build, Constants.DefaultTenantId).ConfigureAwait(false);
            scenario.MissionId = mission.Id;
            await scenario.Admiral.LinkAsync(true).ConfigureAwait(false);
            AssertTrue(await scenario.Admiral.TryLaunchAsync(mission.Id).ConfigureAwait(false), "launched");
            HarborLaunchRequest launch = scenario.Admiral.Launches.Single();
            scenario.JobId = launch.JobId;
            scenario.Token = launch.McpSessionToken ?? String.Empty;
            // The agent has worked for a while: the silence that the cases add lies within its run, not before its launch.
            Mission running = await scenario.ReadAsync().ConfigureAwait(false);
            running.StartedUtc = scenario._Clock.GetUtcNow().UtcDateTime.AddMinutes(-20);
            await database.Driver.Missions.UpdateAsync(running).ConfigureAwait(false);
            await scenario.SetActivityAsync(TimeSpan.Zero).ConfigureAwait(false);
            await scenario.HeartbeatAsync(true).ConfigureAwait(false);
            await scenario.AssertTokenAsync(true, "the token works before anybody stops the agent").ConfigureAwait(false);
            return scenario;
        }

        #endregion

        #region Public-Methods

        /// <summary>Move the clock and run one health check.</summary>
        /// <param name="advance">How far to move the clock first.</param>
        /// <returns>Task.</returns>
        public async Task TickAsync(TimeSpan advance)
        {
            _Clock.Advance(advance);
            await Admiral.Admiral.HealthCheckAsync().ConfigureAwait(false);
        }

        /// <summary>The link drops; the agent works on.</summary>
        /// <returns>Task.</returns>
        public Task DisconnectAsync()
        {
            return Admiral.Manager.OnDisconnectedAsync(HarborJobAdmiral.HarborId);
        }

        /// <summary>The link drops past the grace and the stall check asks for a stop that cannot be delivered.</summary>
        /// <returns>Task.</returns>
        public async Task FailStopWithoutLinkAsync()
        {
            await DisconnectAsync().ConfigureAwait(false);
            await SetActivityAsync(TimeSpan.FromMinutes(-15)).ConfigureAwait(false);
            await TickAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
            AssertEqual(0, (await EventsAsync("captain.stop_unconfirmed").ConfigureAwait(false)).Count, "no stop within the grace");
            await TickAsync(TimeSpan.FromSeconds(61)).ConfigureAwait(false);
            AssertEqual(1, (await EventsAsync("captain.stop_unconfirmed").ConfigureAwait(false)).Count, "the stop was asked for and not confirmed");
            AssertEqual(1, (await ReadAsync().ConfigureAwait(false)).StallRecoveryAttempts, "the waiting stop counts one attempt");
        }

        /// <summary>The agent has been silent for longer than the stall threshold, and the health check sees it.</summary>
        /// <returns>Task.</returns>
        public async Task StallAsync()
        {
            await SetActivityAsync(TimeSpan.FromMinutes(-15)).ConfigureAwait(false);
            await TickAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
        }

        /// <summary>The stall check asks for a stop over the open link; it is sent, and the Harbor does not confirm it in time.</summary>
        /// <returns>Task.</returns>
        public async Task FailSentStopAsync()
        {
            await StallAsync().ConfigureAwait(false);
            AssertEqual(1, Admiral.Kills.Count, "the stop was sent");
            AssertEqual(1, (await EventsAsync("captain.stop_unconfirmed").ConfigureAwait(false)).Count, "and not confirmed");
        }

        /// <summary>The Harbor links again and reports the job.</summary>
        /// <param name="running">Whether the agent still runs.</param>
        /// <returns>The Admiral's answer to the handshake.</returns>
        public async Task<HarborHandshakeAck> ReconnectAsync(bool running)
        {
            HarborHandshakeAck ack = await Admiral.LinkAsync(true, running ? new[] { JobId } : Array.Empty<string>()).ConfigureAwait(false);
            await HeartbeatAsync(running).ConfigureAwait(false);
            return ack;
        }

        /// <summary>The Harbor's heartbeat.</summary>
        /// <param name="running">Whether it lists the job.</param>
        /// <returns>Task.</returns>
        public Task HeartbeatAsync(bool running)
        {
            return Admiral.Manager.OnMessageAsync(HarborJobAdmiral.HarborId, new HarborHeartbeat { LiveJobIds = running ? new List<string> { JobId } : new List<string>() });
        }

        /// <summary>The agent reports activity one second from now.</summary>
        /// <returns>Task.</returns>
        public Task WorkAsync()
        {
            return SetActivityAsync(TimeSpan.FromSeconds(1));
        }

        /// <summary>The Harbor reports the end of the job through its outbox.</summary>
        /// <param name="exitCode">Exit code.</param>
        /// <returns>Task.</returns>
        public Task ExitAsync(int exitCode)
        {
            return Admiral.Manager.OnMessageAsync(HarborJobAdmiral.HarborId, new HarborExited { JobId = JobId, ExitCode = exitCode, OutboxSequence = ++_Sequence });
        }

        /// <summary>The agent hands in its result with its run token, as the submit tool does.</summary>
        /// <returns>Task.</returns>
        public async Task SubmitAsync()
        {
            await AssertTokenAsync(true, "the agent can still submit").ConfigureAwait(false);
            StageSubmitResult result = await new StageSubmissionService(_Database.Driver, LocalLogging.Create())
                .SubmitAsync(await ReadAsync().ConfigureAwait(false), StageSubmissionKindEnum.Result, "{\"status\":\"complete\",\"summary\":\"Done after the outage.\"}", StageSubmissionSourceEnum.Mcp).ConfigureAwait(false);
            AssertTrue(result.Accepted, String.Join("; ", result.Errors));
        }

        /// <summary>The Admiral ends and another one starts on the same database, before any Harbor links.</summary>
        /// <returns>Number of missions restored.</returns>
        public async Task<int> RestartAsync()
        {
            Admiral.Handler.DetachHarborMissions();
            _EarlierLaunches += Admiral.Launches.Count;
            Admiral = new HarborJobAdmiral(_Database, Admiral.Settings, _Clock);
            return await Admiral.Handler.RestoreHarborMissionsAsync().ConfigureAwait(false);
        }

        /// <summary>The stored mission.</summary>
        /// <returns>The mission.</returns>
        public Task<Mission> ReadAsync()
        {
            return Admiral.ReadAsync(MissionId);
        }

        /// <summary>The captain as it works on the mission.</summary>
        /// <returns>The captain.</returns>
        public async Task<Captain> ReadCaptainAsync()
        {
            Mission mission = await ReadAsync().ConfigureAwait(false);
            return (await _Database.Driver.Captains.ReadAsync(mission.CaptainId!).ConfigureAwait(false))!.ForMission(mission);
        }

        /// <summary>The job's stored row.</summary>
        /// <returns>The row.</returns>
        public async Task<HarborJobRecord> ReadJobAsync()
        {
            return (await _Database.Driver.HarborJobs.ReadByJobIdAsync(JobId).ConfigureAwait(false))!;
        }

        /// <summary>The mission's events of one type.</summary>
        /// <param name="eventType">Event type.</param>
        /// <returns>The events.</returns>
        public async Task<List<ArmadaEvent>> EventsAsync(string eventType)
        {
            List<ArmadaEvent> events = await _Database.Driver.Events.EnumerateByMissionAsync(MissionId, 1000).ConfigureAwait(false);
            return events.Where(e => e.EventType == eventType).ToList();
        }

        /// <summary>Check whether Armada still takes the agent's token.</summary>
        /// <param name="accepted">Expected answer.</param>
        /// <param name="message">What it means.</param>
        /// <returns>Task.</returns>
        public async Task AssertTokenAsync(bool accepted, string message)
        {
            RunTokenResolution resolution = await Admiral.Tokens.ResolveAsync(Token).ConfigureAwait(false);
            AssertEqual(accepted, resolution.Caller != null, message + " (" + resolution.Message + ")");
        }

        /// <summary>Check that no stop is noted anywhere.</summary>
        /// <returns>Task.</returns>
        public async Task AssertNoTraceAsync()
        {
            AssertFalse(Admiral.Manager.IsStopRequested(JobId), "nothing waits for a stop, and the runtime knows of none");
            AssertFalse((await ReadJobAsync().ConfigureAwait(false)).StopRequested, "the job row carries no stop");
            await AssertTokenAsync(true, "the token was not revoked").ConfigureAwait(false);
        }

        /// <summary>Wait for the exit to be handled and check that it completed the mission once.</summary>
        /// <returns>Task.</returns>
        public async Task AssertCompletedOnceAsync()
        {
            await WaitAsync(async () => (await ReadAsync().ConfigureAwait(false)).Status != MissionStatusEnum.InProgress).ConfigureAwait(false);
            await WaitAsync(async () => MissionStateMachine.IsTerminalOrPostWork((await ReadAsync().ConfigureAwait(false)).Status)).ConfigureAwait(false);
            for (int i = 0; i < 2; i++) await TickAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
            Mission mission = await ReadAsync().ConfigureAwait(false);
            AssertEqual(MissionStatusEnum.WorkProduced, mission.Status, mission.FailureReason);
            AssertEqual(1, (await EventsAsync("captain.process_exited").ConfigureAwait(false)).Count, "one completion");
            AssertEqual(1, Launches, "no relaunch");
            AssertEqual(0, mission.RedispatchAttempts + mission.ProcessExitRecoveries + mission.ModelTimeoutRecoveries + mission.HostLostRecoveries + mission.AdmiralRestartRecoveries, "no allowance spent");
        }

        /// <summary>Wait for a condition, for at most ten seconds.</summary>
        /// <param name="condition">The condition.</param>
        /// <returns>Task.</returns>
        public static async Task WaitAsync(Func<Task<bool>> condition)
        {
            AssertTrue(await AskTestHarness.WaitUntilAsync(condition, 10000).ConfigureAwait(false), "the condition held within 10 seconds");
        }

        #endregion

        #region Private-Methods

        private async Task SetActivityAsync(TimeSpan fromNow)
        {
            Mission mission = await ReadAsync().ConfigureAwait(false);
            AssertTrue(await _Database.Driver.Missions.TryUpdateRuntimeContextAsync(mission.Id, mission.CaptainId!, mission.ProcessId,
                _Clock.GetUtcNow().UtcDateTime + fromNow, mission.StallRecoveryAttempts).ConfigureAwait(false), "activity recorded");
        }

        #endregion
    }
}
