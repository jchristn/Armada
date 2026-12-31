namespace Test.Shared.Infrastructure
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// A Pending mission and an idle captain behind the real assignment path. A test sets
    /// <see cref="CaptainService.OnLaunchAgent"/> to decide how the launch ends.
    /// </summary>
    internal sealed class OperateLaunchRig
    {
        /// <summary>Settings of the services.</summary>
        internal ArmadaSettings Settings { get; private init; } = null!;

        /// <summary>The captain service that holds the launch callback.</summary>
        internal CaptainService Captains { get; private init; } = null!;

        /// <summary>The mission service under test.</summary>
        internal MissionService Missions { get; private init; } = null!;

        /// <summary>The vessel of the mission.</summary>
        internal Vessel Vessel { get; private init; } = null!;

        /// <summary>The idle captain.</summary>
        internal Captain Captain { get; private init; } = null!;

        /// <summary>The Pending mission.</summary>
        internal Mission Mission { get; private init; } = null!;

        /// <summary>
        /// Create the rig.
        /// </summary>
        /// <param name="db">Database.</param>
        /// <param name="settings">Settings with directories of their own.</param>
        /// <param name="duty">Duty of the mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The rig.</returns>
        internal static async Task<OperateLaunchRig> CreateAsync(DatabaseDriver db, ArmadaSettings settings, DutyEnum duty, CancellationToken token)
        {
            LoggingModule logging = LocalLogging.Create();
            DirCreatingGitService git = new DirCreatingGitService();
            DockService docks = new DockService(logging, db, settings, git);
            CaptainService captains = new CaptainService(logging, db, settings, git, docks);
            Vessel vessel = await db.Vessels.CreateAsync(new Vessel("operate-launch", "https://example.invalid/repo.git")
            {
                LocalPath = TestTemp.NewDirectory("operate_launch_bare"),
                WorkingDirectory = TestTemp.NewDirectory("operate_launch_work"), DefaultBranch = "main"
            }, token);
            return new OperateLaunchRig
            {
                Settings = settings,
                Captains = captains,
                Missions = new MissionService(logging, db, settings, docks, captains, git: git),
                Vessel = vessel,
                Captain = await CaptainAssignmentFixture.CreateAsync(db, new Captain("operate-launch") { State = CaptainStateEnum.Idle }),
                Mission = await db.Missions.CreateAsync(new Mission("Run operations", "Run the requested operation.")
                {
                    VesselId = vessel.Id, Duty = duty, Status = MissionStatusEnum.Pending
                }, token)
            };
        }
    }
}
