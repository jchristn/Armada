namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Hosting;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Server;
    using SyslogLogging;
    using Test.Shared.Infrastructure;

    /// <summary>
    /// One life of an Admiral around the Harbor jobs: real link manager, job rows, lifecycle handler, mission launcher and
    /// recovery on a test database, and a stand-in Harbor that starts every job it is sent. A second instance on the same
    /// database and settings is the Admiral after a restart: nothing but the stored state carries over.
    /// </summary>
    public sealed class HarborJobAdmiral
    {
        #region Public-Members

        /// <summary>The Harbor's identifier.</summary>
        public const string HarborId = "hbr_job_rows";

        /// <summary>Settings of this life; pass them to the next one.</summary>
        public ArmadaSettings Settings { get; }

        /// <summary>Link manager.</summary>
        public HarborConnectionManager Manager { get; }

        /// <summary>Captain service (recovery relaunches).</summary>
        public CaptainService Captains { get; }

        /// <summary>Mission service (launches).</summary>
        public MissionService Missions { get; }

        /// <summary>Admiral service (exits).</summary>
        public AdmiralService Admiral { get; }

        /// <summary>Lifecycle handler (restore).</summary>
        public AgentLifecycleHandler Handler { get; }

        /// <summary>Launch requests the Harbor received in this life.</summary>
        public List<HarborLaunchRequest> Launches { get; } = new List<HarborLaunchRequest>();

        /// <summary>Stop requests the Harbor received in this life.</summary>
        public List<HarborKillRequest> Kills { get; } = new List<HarborKillRequest>();

        /// <summary>Run tokens; minted only for a mission with a tenant.</summary>
        public RunTokenService Tokens { get; }

        /// <summary>Exit code the Harbor reports as soon as it is asked to stop a job, or null to leave the stop unanswered.</summary>
        public int? KillExitCode { get; set; } = null;

        /// <summary>Raised when a stop request is sent, before the Harbor has it; throw to make the send fail.</summary>
        public Action? SendingKill { get; set; } = null;

        /// <summary>Agents started on the Admiral host; a Harbor job must never fall back there.</summary>
        public int LocalLaunches { get; private set; } = 0;

        #endregion

        #region Private-Members

        private readonly TestDatabase _Database;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Start an Admiral.
        /// </summary>
        /// <param name="database">Test database.</param>
        /// <param name="settings">Settings of the earlier life, or null for the first one.</param>
        /// <param name="clock">Clock of the health check and the links, which also wires the stops, or null for the system clock
        /// and no stops.</param>
        public HarborJobAdmiral(TestDatabase database, ArmadaSettings? settings = null, SettableTimeProvider? clock = null)
        {
            _Database = database;
            LoggingModule logging = LocalLogging.Create();
            string root = Path.Combine(Path.GetTempPath(), "armada_job_rows_" + Guid.NewGuid().ToString("N"));
            Settings = settings ?? new ArmadaSettings { LogDirectory = Path.Combine(root, "logs"), DocksDirectory = Path.Combine(root, "docks"), ReposDirectory = Path.Combine(root, "repos") };

            AgentRuntimeFactory runtimes = new AgentRuntimeFactory(logging);
            runtimes.Override(AgentRuntimeEnum.ClaudeCode, () =>
            {
                LocalLaunches++;
                return new StubCaptainRuntime(logging, new StubCaptainBehavior());
            });

            Manager = new HarborConnectionManager(new HarborService(database.Driver, logging), logging, null) { SweepInterval = TimeSpan.Zero };
            Manager.Metrics = new HarborMetricsRecorder(database.Driver, logging, Settings.Harbor);
            DirCreatingGitService git = new DirCreatingGitService();
            IDockService docks = new DockService(logging, database.Driver, Settings, git);
            Captains = new CaptainService(logging, database.Driver, Settings, git, docks);
            Missions = new MissionService(logging, database.Driver, Settings, docks, Captains, git: git);
            TestAgentProcessMonitor processes = new TestAgentProcessMonitor();
            Admiral = new AdmiralService(logging, database.Driver, Settings, Captains, Missions, new VoyageService(logging, database.Driver), docks,
                hosts: new AdmiralHosts { Processes = processes });
            Handler = new AgentLifecycleHandler(logging, database.Driver, Settings, runtimes, Admiral, new MessageTemplateService(logging), null, null,
                (eventType, message, entityType, entityId, captainId, missionId, vesselId, voyageId) => Task.CompletedTask);
            Handler.SetHarborConnections(Manager);
            Captains.OnLaunchAgent = Handler.HandleLaunchAgentAsync;
            processes.ExitHandled = Handler.IsProcessExitHandled;
            processes.Tracked = Handler.IsProcessTracked;
            processes.RemoteTracked = Manager.IsProcessTracked;
            processes.AwaitingReconnect = Manager.IsProcessAwaitingReconnect;
            Admiral.HarborLinks = Manager;
            Tokens = new RunTokenService(database.Driver, logging);
            Handler.SetRunTokenService(Tokens);
            if (clock == null) return;
            Admiral.Time = clock;
            Manager.Clock = () => clock.GetUtcNow().UtcDateTime;
            Captains.OnStopAgent = Handler.HandleStopAgentAsync;
            Captains.OnWithdrawStop = Handler.WithdrawStopAsync;
            Manager.StopConfirmTimeout = TimeSpan.FromSeconds(2);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Link the Harbor.
        /// </summary>
        /// <param name="confirms">Whether the link confirms results (heartbeats on, outbox epoch sent).</param>
        /// <param name="liveJobIds">Jobs the Harbor says it runs.</param>
        /// <returns>The Admiral's answer.</returns>
        public Task<HarborHandshakeAck> LinkAsync(bool confirms, params string[] liveJobIds)
        {
            return Manager.OnHandshakeAsync(new HarborHandshake
            {
                HarborId = HarborId,
                Name = "Job rows rig",
                ProtocolVersion = HarborProtocol.Version,
                MaxConcurrentJobs = 4,
                HeartbeatIntervalMs = confirms ? 15000 : 0,
                JobOutboxEpoch = confirms ? "epoch-rows" : null,
                LiveJobIds = new List<string>(liveJobIds),
                Capabilities = new List<HarborCapability> { new HarborCapability { Name = "ClaudeCode", Available = true } }
            }, null, Constants.DefaultUserId, AnswerAsync);
        }

        /// <summary>
        /// Store an idle captain and a Pending mission.
        /// </summary>
        /// <param name="duty">Duty of the mission's stage.</param>
        /// <param name="tenantId">Tenant of the vessel, captain and mission, or null; a mission with one gets a run token.</param>
        /// <returns>The mission.</returns>
        public async Task<Mission> CreateMissionAsync(DutyEnum duty, string? tenantId = null)
        {
            Vessel vessel = new Vessel("job-rows-vessel", "https://github.com/test/repo.git") { LocalPath = Path.Combine(Settings.ReposDirectory, "job-rows.git"), TenantId = tenantId, DefaultBranch = "main" };
            vessel = await _Database.Driver.Vessels.CreateAsync(vessel).ConfigureAwait(false);
            await CaptainAssignmentFixture.CreateAsync(_Database.Driver, new Captain("job-rows-captain", AgentRuntimeEnum.ClaudeCode) { TenantId = tenantId, State = CaptainStateEnum.Idle }).ConfigureAwait(false);
            return await _Database.Driver.Missions.CreateAsync(new Mission("Job rows", "Do the work") { TenantId = tenantId, VesselId = vessel.Id, UserId = Constants.DefaultUserId, Duty = duty, Status = MissionStatusEnum.Pending }).ConfigureAwait(false);
        }

        /// <summary>
        /// Let the launcher try the mission once.
        /// </summary>
        /// <param name="missionId">Mission identifier.</param>
        /// <returns>Whether it launched.</returns>
        public async Task<bool> TryLaunchAsync(string missionId)
        {
            Mission mission = await ReadAsync(missionId).ConfigureAwait(false);
            Vessel vessel = (await _Database.Driver.Vessels.ReadAsync(mission.VesselId!).ConfigureAwait(false))!;
            return await Missions.TryAssignAsync(mission, vessel).ConfigureAwait(false);
        }

        /// <summary>
        /// The stored mission.
        /// </summary>
        /// <param name="missionId">Mission identifier.</param>
        /// <returns>The mission.</returns>
        public async Task<Mission> ReadAsync(string missionId)
        {
            return (await _Database.Driver.Missions.ReadAsync(missionId).ConfigureAwait(false))!;
        }

        #endregion

        #region Private-Methods

        private async Task AnswerAsync(HarborMessage message, System.Threading.CancellationToken token)
        {
            if (message is HarborGitRequest git)
            {
                await Manager.OnMessageAsync(HarborId, new HarborGitResult { RequestId = git.RequestId, ExitCode = 0 }, token).ConfigureAwait(false);
            }
            else if (message is HarborKillRequest kill)
            {
                SendingKill?.Invoke();
                lock (Kills) Kills.Add(kill);
                if (KillExitCode.HasValue) await Manager.OnMessageAsync(HarborId, new HarborExited { JobId = kill.JobId, ExitCode = KillExitCode.Value }, token).ConfigureAwait(false);
            }
            else if (message is HarborLaunchRequest launch)
            {
                lock (Launches) Launches.Add(launch);
                await Manager.OnMessageAsync(HarborId, new HarborStarted { JobId = launch.JobId, ProcessId = 7000 + Launches.Count }, token).ConfigureAwait(false);
            }
        }

        #endregion
    }
}
