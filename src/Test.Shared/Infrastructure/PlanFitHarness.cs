namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// A Plan stage whose captain answers with <see cref="Plan"/>, in the authority fixture's organization: the Director
    /// dispatched the voyage, Builder builds and a Judge named Checker verifies. The stage completes through the real
    /// mission service.
    /// </summary>
    public sealed class PlanFitHarness : IDisposable
    {
        /// <summary>
        /// Organization.
        /// </summary>
        public AuthorityFixture Org { get; private set; } = null!;

        /// <summary>
        /// Mission service.
        /// </summary>
        public MissionService Missions { get; private set; } = null!;

        /// <summary>
        /// Captain, tier Economy, owned by the tenant.
        /// </summary>
        public Captain Captain { get; private set; } = null!;

        /// <summary>
        /// Employee that holds Judge.
        /// </summary>
        public Employee Checker { get; private set; } = null!;

        /// <summary>
        /// Voyage.
        /// </summary>
        public Voyage Voyage { get; private set; } = null!;

        /// <summary>
        /// The Plan stage.
        /// </summary>
        public Mission Architect { get; private set; } = null!;

        /// <summary>
        /// The plan the captain answers with.
        /// </summary>
        public ArchitectPlan Plan { get; set; } = new ArchitectPlan();

        /// <summary>
        /// Create the harness. The Plan stage is running.
        /// </summary>
        /// <param name="executive">Whether the Director dispatched the voyage, rather than a person.</param>
        /// <returns>The harness.</returns>
        public static async Task<PlanFitHarness> CreateAsync(bool executive = true)
        {
            PlanFitHarness h = new PlanFitHarness { Org = await AuthorityFixture.CreateAsync().ConfigureAwait(false) };
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            ArmadaSettings settings = new ArmadaSettings
            {
                DocksDirectory = TestTemp.NewDirectory("planfit_docks"),
                ReposDirectory = TestTemp.NewDirectory("planfit_repos"),
                LogDirectory = TestTemp.NewDirectory("planfit_logs")
            };
            StubGitService git = new StubGitService { HeadCommitResult = "8888888888888888888888888888888888888888" };
            IDockService docks = new DockService(logging, h.Org.Db, settings, git);
            h.Missions = new MissionService(logging, h.Org.Db, settings, docks, new CaptainService(logging, h.Org.Db, settings, git, docks), git: git);
            h.Missions.OnGetMissionOutput = _ => "```armada-plan\n" + JsonSerializer.Serialize(h.Plan) + "\n```\n";

            string tenant = EmployeeFixture.TenantA;
            string? user = h.Org.Admin.UserId;
            h.Checker = await h.Org.Employees.HireAsync(h.Org.Admin, "Checker").ConfigureAwait(false);
            h.Checker.Duties = new List<DutyEnum> { DutyEnum.Judge };
            await h.Org.Db.Employees.UpdateAsync(h.Checker).ConfigureAwait(false);
            foreach (Employee builder in new[] { h.Org.Builder, h.Org.Other })
            {
                builder.Duties = new List<DutyEnum> { DutyEnum.Build };
                await h.Org.Db.Employees.UpdateAsync(builder).ConfigureAwait(false);
            }

            h.Captain = await CaptainAssignmentFixture.CreateAsync(h.Org.Db, new Captain("planner") { TenantId = tenant, UserId = user, State = CaptainStateEnum.Working, Tier = CaptainTierEnum.Economy }).ConfigureAwait(false);
            h.Voyage = await h.Org.Db.Voyages.CreateAsync(new Voyage("Fit") { TenantId = tenant, UserId = user, Status = VoyageStatusEnum.InProgress, RequestedByEmployeeId = executive ? h.Org.Director.Id : null }).ConfigureAwait(false);
            h.Architect = await h.Org.Db.Missions.CreateAsync(h.Stage("[Architect] Plan", "Architect", DutyEnum.Plan, null)).ConfigureAwait(false);
            Mission worker = await h.Org.Db.Missions.CreateAsync(h.Stage("[Worker] Build", "Worker", DutyEnum.Build, h.Architect.Id)).ConfigureAwait(false);
            await h.Org.Db.Missions.CreateAsync(h.Stage("[Judge] Review", "Judge", DutyEnum.Judge, worker.Id)).ConfigureAwait(false);
            await h.RunPlanAsync().ConfigureAwait(false);
            return h;
        }

        /// <summary>
        /// Put the Plan stage on the captain, as a launch does.
        /// </summary>
        /// <returns>Task.</returns>
        public async Task RunPlanAsync()
        {
            Mission architect = (await Org.Db.Missions.ReadAsync(Architect.Id).ConfigureAwait(false))!;
            Dock dock = new Dock(architect.VesselId!) { TenantId = architect.TenantId, CaptainId = Captain.Id, BranchName = "armada/planfit", Active = true, WorktreePath = TestTemp.NewDirectory("planfit_dock") };
            dock = await Org.Db.Docks.CreateAsync(dock).ConfigureAwait(false);
            architect.Status = MissionStatusEnum.InProgress;
            architect.CaptainId = Captain.Id;
            architect.DockId = dock.Id;
            architect.BranchName = dock.BranchName;
            await Org.Db.Missions.UpdateAsync(architect).ConfigureAwait(false);
            Captain captain = (await Org.Db.Captains.ReadAsync(Captain.Id).ConfigureAwait(false))!;
            captain.State = CaptainStateEnum.Working;
            captain.Assignment = architect;
            Captain = await CaptainAssignmentFixture.UpdateAsync(Org.Db, captain).ConfigureAwait(false);
        }

        /// <summary>
        /// The Plan stage's captain finishes.
        /// </summary>
        /// <returns>The Plan stage afterward.</returns>
        public async Task<Mission> CompletePlanAsync()
        {
            await Missions.HandleCompletionAsync(Captain, Architect.Id).ConfigureAwait(false);
            return (await Org.Db.Missions.ReadAsync(Architect.Id).ConfigureAwait(false))!;
        }

        /// <summary>
        /// The voyage's missions.
        /// </summary>
        /// <returns>Missions.</returns>
        public Task<List<Mission>> VoyageMissionsAsync()
        {
            return Org.Db.Missions.EnumerateByVoyageAsync(Voyage.Id);
        }

        /// <summary>
        /// A valid v5 plan: slices with estimates, in order, with an integration slice at the end.
        /// </summary>
        /// <param name="files">Estimated files of each slice.</param>
        /// <returns>The plan.</returns>
        public static ArchitectPlan PlanOf(params int[] files)
        {
            ArchitectPlan plan = new ArchitectPlan { ContractVersion = 5, Requirements = new List<string> { "R1" }, Decisions = new List<string>() };
            for (int i = 0; i < files.Length; i++)
            {
                bool last = files.Length > 1 && i == files.Length - 1;
                plan.Missions.Add(new ArchitectPlanMission
                {
                    Kind = last ? "integration" : "implementation",
                    Title = "Slice " + (i + 1),
                    Description = "Do part " + (i + 1),
                    WaitForOtherMissions = last,
                    OwnedPaths = new List<string> { "part" + (i + 1) + "/" },
                    ValidationCommands = new List<string> { "true" },
                    AcceptanceCriteria = new List<ArchitectAcceptanceCriterion>
                    {
                        new ArchitectAcceptanceCriterion { Id = "A" + (i + 1), Scenario = "It runs", Expected = "It passes", Verification = "true", RequirementIds = new List<string> { "R1" }, DecisionIndexes = new List<int>(), NegativeCases = new List<string> { "Nothing to do" } }
                    },
                    Estimate = new SliceEstimate { Files = files[i] }
                });
            }

            plan.Decisions.Add("Keep the layout");
            plan.Missions[0].DecisionIndexes = new List<int> { 1 };
            plan.Missions[0].AcceptanceCriteria[0].DecisionIndexes = new List<int> { 1 };
            return plan;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Org.Dispose();
        }

        private Mission Stage(string title, string employee, DutyEnum duty, string? dependsOn)
        {
            return new Mission(title, title)
            {
                TenantId = EmployeeFixture.TenantA, UserId = Org.Admin.UserId, VesselId = Org.Vessel1.Id, VoyageId = Voyage.Id, EmployeeName = employee, Duty = duty, DependsOnMissionId = dependsOn
            };
        }
    }
}
