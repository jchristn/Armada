namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Server;
    using SyslogLogging;

    /// <summary>
    /// R17-3.6: three vessels on one shared clone (<see cref="SharedCloneGitFixture"/>), each with one WorkProduced
    /// mission whose dock holds one commit, landed through the real <see cref="MissionLandingHandler"/> and
    /// <see cref="GitService"/>.
    /// </summary>
    public sealed class LandingScenario : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// Vessels (and docks) in the scenario.
        /// </summary>
        public const int Vessels = 3;

        /// <summary>
        /// The git fixture: origin, the shared clone and one dock per vessel.
        /// </summary>
        public SharedCloneGitFixture Git { get; }

        /// <summary>
        /// The database.
        /// </summary>
        public DatabaseDriver Database => _Db.Driver;

        /// <summary>
        /// Settings the landing handler runs with.
        /// </summary>
        public ArmadaSettings Settings { get; }

        /// <summary>
        /// The landing handler under test.
        /// </summary>
        public MissionLandingHandler Landing { get; }

        /// <summary>
        /// The real git service the handler runs (gh is a local shim).
        /// </summary>
        public GitService GitService { get; }

        /// <summary>
        /// The merge queue the handler enqueues into (MergeQueue mode).
        /// </summary>
        public MergeQueueService MergeQueue { get; }

        /// <summary>
        /// The vessels, one per dock.
        /// </summary>
        public List<Vessel> VesselList { get; } = new List<Vessel>();

        /// <summary>
        /// The missions, one per vessel.
        /// </summary>
        public List<Mission> Missions { get; } = new List<Mission>();

        /// <summary>
        /// The docks, one per vessel.
        /// </summary>
        public List<Dock> Docks { get; } = new List<Dock>();

        /// <summary>
        /// A non-bare checkout of origin that LocalMerge lands into (the vessels' working directory), or null.
        /// </summary>
        public string? WorkingDirectory { get; private set; }

        #endregion

        #region Private-Members

        private readonly TestDatabase _Db;

        #endregion

        #region Constructors-and-Factories

        private LandingScenario(TestDatabase db, SharedCloneGitFixture git)
        {
            _Db = db;
            Git = git;
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            Settings = new ArmadaSettings
            {
                DocksDirectory = TestTemp.NewDirectory("landing_docks"),
                ReposDirectory = TestTemp.NewDirectory("landing_repos")
            };
            GitService gitService = git.CreateGitService();
            gitService.GhExecutable = WriteGhShim(git.RootDir);
            GitService = gitService;
            DockService docks = new DockService(logging, db.Driver, Settings, gitService);
            MergeQueue = new MergeQueueService(logging, db.Driver, Settings, gitService);
            Landing = new MissionLandingHandler(logging, db.Driver, Settings, gitService, MergeQueue,
                new MessageTemplateService(logging), null, docks, null);
        }

        /// <summary>
        /// Create the scenario: origin, a shared clone, three vessels on it in one landing mode, and one WorkProduced
        /// mission per vessel whose dock holds one commit.
        /// </summary>
        /// <param name="mode">Landing mode of every vessel.</param>
        /// <param name="withCheckout">Give the vessels a working checkout of origin (always for LocalMerge).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The scenario.</returns>
        public static async Task<LandingScenario> CreateAsync(LandingModeEnum mode, bool withCheckout = false, CancellationToken token = default)
        {
            SharedCloneGitFixture git = await SharedCloneGitFixture.CreateAsync(Vessels, token).ConfigureAwait(false);
            TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            LandingScenario scenario = new LandingScenario(db, git);
            if (mode == LandingModeEnum.LocalMerge || withCheckout)
            {
                scenario.WorkingDirectory = System.IO.Path.Combine(git.RootDir, "checkout");
                await SharedCloneGitFixture.RunGitAsync(git.RootDir, token, "clone", "--quiet", git.OriginPath, scenario.WorkingDirectory).ConfigureAwait(false);
                await SharedCloneGitFixture.RunGitAsync(scenario.WorkingDirectory, token, "config", "user.email", "fixture@example.invalid").ConfigureAwait(false);
                await SharedCloneGitFixture.RunGitAsync(scenario.WorkingDirectory, token, "config", "user.name", "Fixture").ConfigureAwait(false);
                await SharedCloneGitFixture.RunGitAsync(scenario.WorkingDirectory, token, "config", "commit.gpgsign", "false").ConfigureAwait(false);
            }

            for (int i = 0; i < Vessels; i++)
            {
                string label = i.ToString(CultureInfo.InvariantCulture);
                Vessel vessel = new Vessel("shared-" + label, git.OriginPath)
                {
                    DefaultBranch = "main",
                    LandingMode = mode,
                    LocalPath = git.ClonePath,
                    WorkingDirectory = scenario.WorkingDirectory,
                    BranchCleanupPolicy = BranchCleanupPolicyEnum.None
                };
                vessel = await db.Driver.Vessels.CreateAsync(vessel, token).ConfigureAwait(false);
                scenario.VesselList.Add(vessel);

                string commit = await git.CommitInDockAsync(i, "vessel-" + label + ".txt", "work " + label + "\n", token).ConfigureAwait(false);
                await SharedCloneGitFixture.RunGitAsync(git.DockPaths[i], token, "commit", "--amend", "--quiet", "-m", "work of vessel " + label).ConfigureAwait(false);
                Dock dock = new Dock(vessel.Id)
                {
                    WorktreePath = git.DockPaths[i],
                    BranchName = git.DockBranches[i],
                    Active = true
                };
                dock = await db.Driver.Docks.CreateAsync(dock, token).ConfigureAwait(false);
                scenario.Docks.Add(dock);

                Mission mission = new Mission("land vessel " + label, "work of vessel " + label)
                {
                    VesselId = vessel.Id,
                    DockId = dock.Id,
                    BranchName = dock.BranchName,
                    Status = MissionStatusEnum.WorkProduced,
                    StartedUtc = DateTime.UtcNow.AddMinutes(-1),
                    CommitHash = commit,
                    DiffSnapshot = "diff --git a/vessel-" + label + ".txt b/vessel-" + label + ".txt\n+work " + label + "\n"
                };
                mission = await db.Driver.Missions.CreateAsync(mission, token).ConfigureAwait(false);
                scenario.Missions.Add(mission);
            }

            return scenario;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The pull request URL the gh shim reports for a branch.
        /// </summary>
        /// <param name="branch">Branch name.</param>
        /// <returns>The URL.</returns>
        public static string PullRequestUrl(string branch)
        {
            return "https://example.invalid/pulls/" + branch;
        }

        /// <summary>
        /// Land every mission at once and return each as stored afterwards.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The missions after landing, in vessel order.</returns>
        public async Task<List<Mission>> LandAllAsync(CancellationToken token = default)
        {
            await Task.WhenAll(StartLandings(token)).ConfigureAwait(false);
            List<Mission> result = new List<Mission>();
            foreach (Mission mission in Missions)
                result.Add((await Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false))!);
            return result;
        }

        /// <summary>
        /// Start every landing at once without waiting.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One task per landing.</returns>
        public List<Task> StartLandings(CancellationToken token = default)
        {
            List<Task> landings = new List<Task>();
            for (int i = 0; i < Vessels; i++)
            {
                string missionId = Missions[i].Id;
                Dock dock = Docks[i];
                landings.Add(Task.Run(async () =>
                {
                    Mission mission = (await Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false))!;
                    await Landing.HandleMissionCompleteAsync(mission, dock).ConfigureAwait(false);
                }, token));
            }

            return landings;
        }

        /// <summary>
        /// Dispose the database.
        /// </summary>
        public void Dispose()
        {
            _Db.Dispose();
            TestTemp.TryDelete(Settings.DocksDirectory);
            TestTemp.TryDelete(Settings.ReposDirectory);
        }

        #endregion

        #region Private-Methods

        // A stand-in for the GitHub CLI: "pr create" and "pr view --json url" answer with a URL naming the current branch.
        private static string WriteGhShim(string root)
        {
            string dir = System.IO.Path.Combine(root, "gh-shim");
            System.IO.Directory.CreateDirectory(dir);
            if (OperatingSystem.IsWindows())
            {
                string cmd = System.IO.Path.Combine(dir, "gh.cmd");
                System.IO.File.WriteAllText(cmd, "@echo off\r\nfor /f %%b in ('git rev-parse --abbrev-ref HEAD') do set BRANCH=%%b\r\n"
                    + "if \"%2\"==\"create\" echo https://example.invalid/pulls/%BRANCH%\r\n"
                    + "if \"%2\"==\"view\" echo {\"url\":\"https://example.invalid/pulls/%BRANCH%\"}\r\n");
                return cmd;
            }

            string sh = System.IO.Path.Combine(dir, "gh");
            System.IO.File.WriteAllText(sh, "#!/bin/sh\nbranch=$(git rev-parse --abbrev-ref HEAD)\n"
                + "case \"$2\" in\n  create) echo \"https://example.invalid/pulls/$branch\" ;;\n"
                + "  view) echo \"{\\\"url\\\":\\\"https://example.invalid/pulls/$branch\\\"}\" ;;\nesac\n");
            System.IO.File.SetUnixFileMode(sh, System.IO.UnixFileMode.UserRead | System.IO.UnixFileMode.UserWrite | System.IO.UnixFileMode.UserExecute);
            return sh;
        }

        #endregion
    }
}
