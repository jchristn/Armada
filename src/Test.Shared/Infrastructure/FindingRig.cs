namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// A voyage with a planner, builders and a reviewer, and the real mission service over it, for the finding suites. The
    /// Director plans, the Builder builds and the VP reviews.
    /// </summary>
    public sealed class FindingRig : IDisposable
    {
        #region Public-Members

        /// <summary>The organization.</summary>
        public AuthorityFixture Fx { get; }

        /// <summary>The database.</summary>
        public DatabaseDriver Db => Fx.Db;

        /// <summary>The mission service.</summary>
        public MissionService Missions { get; }

        /// <summary>The finding service of the mission service.</summary>
        public FindingService Findings => Missions.Findings;

        /// <summary>Settings.</summary>
        public ArmadaSettings Settings { get; }

        /// <summary>Disputes and refused amendments handed on.</summary>
        public RecordingFindingEscalations Escalations { get; } = new RecordingFindingEscalations();

        /// <summary>Every announced change.</summary>
        public List<FindingChange> Changes { get; } = new List<FindingChange>();

        /// <summary>The lineage of the voyage.</summary>
        public Lineage Lineage { get; private set; } = null!;

        /// <summary>The voyage.</summary>
        public Voyage Voyage { get; private set; } = null!;

        #endregion

        #region Constructors-and-Factories

        private FindingRig(AuthorityFixture fx)
        {
            Fx = fx;
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            string root = TestTemp.NewDirectory("finding_rig");
            Settings = new ArmadaSettings { DocksDirectory = System.IO.Path.Combine(root, "docks"), ReposDirectory = System.IO.Path.Combine(root, "repos"), LogDirectory = System.IO.Path.Combine(root, "logs") };
            StubGitService git = new StubGitService();
            DockService docks = new DockService(logging, fx.Db, Settings, git);
            CaptainService captains = new CaptainService(logging, fx.Db, Settings, git, docks);
            Missions = new MissionService(logging, fx.Db, Settings, docks, captains);
            Findings.Escalations = Escalations;
            Findings.OnChanged = Changes.Add;
        }

        /// <summary>
        /// Create the rig with an open voyage.
        /// </summary>
        /// <returns>The rig.</returns>
        public static async Task<FindingRig> CreateAsync()
        {
            FindingRig rig = new FindingRig(await AuthorityFixture.CreateAsync().ConfigureAwait(false));
            await rig.DutyAsync(rig.Fx.Director, DutyEnum.Plan).ConfigureAwait(false);
            await rig.DutyAsync(rig.Fx.Builder, DutyEnum.Build).ConfigureAwait(false);
            await rig.DutyAsync(rig.Fx.Vp, DutyEnum.Judge).ConfigureAwait(false);
            rig.Lineage = new Lineage { TenantId = EmployeeFixture.TenantA };
            rig.Lineage = await rig.Db.Lineages.CreateAsync(rig.Lineage).ConfigureAwait(false);
            rig.Voyage = await rig.Db.Voyages.CreateAsync(new Voyage("findings") { TenantId = EmployeeFixture.TenantA, UserId = rig.Fx.Admin.UserId, LineageId = rig.Lineage.Id, Status = VoyageStatusEnum.InProgress }).ConfigureAwait(false);
            return rig;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Give an employee one duty in place of those it has.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="duty">Duty.</param>
        /// <returns>Task.</returns>
        public async Task DutyAsync(Employee employee, DutyEnum duty)
        {
            Employee stored = (await Db.Employees.ReadAsync(employee.Id).ConfigureAwait(false))!;
            stored.Duties.Clear();
            stored.Duties.Add(duty);
            await Db.Employees.UpdateAsync(stored, null, null).ConfigureAwait(false);
            employee.Duties = stored.Duties;
        }

        /// <summary>
        /// Store a mission of the voyage.
        /// </summary>
        /// <param name="employee">Its employee.</param>
        /// <param name="duty">Its duty.</param>
        /// <param name="change">Sets more fields, or null.</param>
        /// <returns>The mission.</returns>
        public async Task<Mission> MissionAsync(Employee employee, DutyEnum duty, Action<Mission>? change = null)
        {
            Mission mission = new Mission("Do it [" + employee.Name + "]", "Do it")
            {
                TenantId = EmployeeFixture.TenantA, UserId = Fx.Admin.UserId, VoyageId = Voyage.Id, VesselId = Fx.Vessel1.Id, LineageId = Lineage.Id,
                EmployeeId = employee.Id, EmployeeName = employee.Name, Duty = duty, RevisionId = employee.CurrentRevisionId
            };
            change?.Invoke(mission);
            return await Db.Missions.CreateAsync(mission).ConfigureAwait(false);
        }

        /// <summary>
        /// The caller of a mission's run.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="mission">Its mission.</param>
        /// <returns>The caller.</returns>
        public AuthContext RunOf(Employee employee, Mission mission)
        {
            AuthContext run = Fx.RunOf(employee);
            run.MissionId = mission.Id;
            run.LineageId = Lineage.Id;
            return run;
        }

        /// <summary>
        /// Store a finding of the reviewer about the builder's change.
        /// </summary>
        /// <param name="review">The review that raised it.</param>
        /// <param name="work">The change.</param>
        /// <param name="blocking">Whether it blocks.</param>
        /// <param name="change">Sets more fields, or null.</param>
        /// <returns>The finding.</returns>
        public async Task<Finding> FindingAsync(Mission review, Mission work, bool blocking = true, Action<Finding>? change = null)
        {
            Finding finding = new Finding
            {
                TenantId = EmployeeFixture.TenantA, LineageId = Lineage.Id, VoyageId = Voyage.Id, VesselId = Fx.Vessel1.Id, Severity = blocking ? HandoffFindingSeverityEnum.Blocking : HandoffFindingSeverityEnum.NonBlocking,
                Scenario = "Empty input is accepted.", AuthorEmployeeId = review.EmployeeId, AuthorEmployeeName = review.EmployeeName, AuthorMissionId = review.Id, AuthorUserId = review.UserId,
                AddresseeEmployeeId = work.EmployeeId, AddresseeEmployeeName = work.EmployeeName, SubjectMissionId = work.Id, Duty = DutyEnum.Judge
            };
            change?.Invoke(finding);
            await Db.Findings.CreateAsync(finding, new FindingEvent { Act = FindingActEnum.Filed, Text = finding.Scenario }).ConfigureAwait(false);
            return finding;
        }

        /// <summary>
        /// A build, its review and the rework that the review asked for.
        /// </summary>
        /// <returns>The three missions, in that order.</returns>
        public async Task<List<Mission>> ReviewedAsync()
        {
            Mission work = await MissionAsync(Fx.Builder, DutyEnum.Build, m => { m.Status = MissionStatusEnum.WorkProduced; m.CommitHash = "1111111aaaa"; }).ConfigureAwait(false);
            Mission review = await MissionAsync(Fx.Vp, DutyEnum.Judge, m => { m.Status = MissionStatusEnum.Failed; m.DependsOnMissionId = work.Id; }).ConfigureAwait(false);
            Mission rework = await MissionAsync(Fx.Builder, DutyEnum.Build, m => { m.Status = MissionStatusEnum.InProgress; m.DependsOnMissionId = review.Id; m.ReworkRound = 1; m.CommitHash = "2222222bbbb"; }).ConfigureAwait(false);
            return new List<Mission> { work, review, rework };
        }

        /// <summary>Dispose the database.</summary>
        public void Dispose()
        {
            Fx.Dispose();
        }

        #endregion
    }
}
