namespace Test.Shared.Infrastructure
{
    using System;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// A database with the services that lineages, guards and freezes need, a clock a test moves, and two executives of which
    /// the first has a report.
    /// </summary>
    public sealed class LineageFixture : IDisposable
    {
        #region Public-Members

        /// <summary>Database.</summary>
        public DatabaseDriver Db => _Database.Driver;

        /// <summary>Settings with the default guards.</summary>
        public ArmadaSettings Settings { get; } = new ArmadaSettings();

        /// <summary>Silent logging.</summary>
        public LoggingModule Logging { get; } = LocalLogging.Create(true);

        /// <summary>The time that lineages and guards see.</summary>
        public DateTime Now { get; set; } = DateTime.UtcNow.Date.AddHours(6);

        /// <summary>Lineage context.</summary>
        public LineageContext Lineages { get; private set; } = null!;

        /// <summary>Freeze service with no kind of work registered.</summary>
        public FreezeService Freezes { get; private set; } = null!;

        /// <summary>Captain service.</summary>
        public CaptainService Captains { get; private set; } = null!;

        /// <summary>Mission service.</summary>
        public MissionService Missions { get; private set; } = null!;

        /// <summary>Admiral.</summary>
        public AdmiralService Admiral { get; private set; } = null!;

        /// <summary>First executive.</summary>
        public Employee Executive { get; private set; } = null!;

        /// <summary>Employee below the first executive.</summary>
        public Employee Report { get; private set; } = null!;

        /// <summary>Second executive.</summary>
        public Employee Other { get; private set; } = null!;

        /// <summary>Tenant administrator with a signed-in session.</summary>
        public AuthContext Admin { get; } = new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, IsTenantAdmin = true, AuthMethod = "Session", CredentialKind = CredentialKindEnum.Session };

        #endregion

        #region Private-Members

        private TestDatabase _Database = null!;

        #endregion

        #region Constructors-and-Factories

        private LineageFixture()
        {
            Logging.Settings.EnableConsole = false;
        }

        /// <summary>
        /// Create the fixture.
        /// </summary>
        /// <returns>The fixture.</returns>
        public static async Task<LineageFixture> CreateAsync()
        {
            LineageFixture fx = new LineageFixture();
            fx._Database = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            StubGitService git = new StubGitService();
            DockService docks = new DockService(fx.Logging, fx.Db, fx.Settings, git);
            fx.Captains = new CaptainService(fx.Logging, fx.Db, fx.Settings, git, docks);
            fx.Missions = new MissionService(fx.Logging, fx.Db, fx.Settings, docks, fx.Captains);
            fx.Admiral = new AdmiralService(fx.Logging, fx.Db, fx.Settings, fx.Captains, fx.Missions, new VoyageService(fx.Logging, fx.Db), docks);
            fx.Lineages = fx.NewContext();
            fx.Freezes = new FreezeService(fx.Db, fx.Logging, fx.Lineages);
            fx.Executive = await fx.HireAsync("Executive one", null).ConfigureAwait(false);
            fx.Report = await fx.HireAsync("Report", fx.Executive.Id).ConfigureAwait(false);
            fx.Other = await fx.HireAsync("Executive two", null).ConfigureAwait(false);
            return fx;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// A context of its own on the same database, as a restarted Admiral has.
        /// </summary>
        /// <returns>The context.</returns>
        public LineageContext NewContext()
        {
            return new LineageContext(Db, Settings, Logging, () => Now);
        }

        /// <summary>
        /// Open a lineage that an executive runs.
        /// </summary>
        /// <param name="employeeId">Executive, or null for none.</param>
        /// <param name="kind">What starts it.</param>
        /// <param name="cause">Position that opens it, or null.</param>
        /// <returns>The lineage.</returns>
        public Task<Lineage> OpenAsync(string? employeeId, LineageRootKindEnum kind = LineageRootKindEnum.Schedule, LineagePosition? cause = null)
        {
            LineageOpening opening = new LineageOpening { TenantId = Constants.DefaultTenantId, RootKind = kind, RootEmployeeId = employeeId, Cause = cause };
            opening.UserIds.Add(Constants.DefaultUserId);
            return Lineages.OpenAsync(opening);
        }

        /// <summary>
        /// Store a mission in a lineage.
        /// </summary>
        /// <param name="lineage">Lineage, or null.</param>
        /// <param name="employee">Employee, or null.</param>
        /// <param name="status">Status.</param>
        /// <param name="hop">Hop.</param>
        /// <returns>The mission.</returns>
        public Task<Mission> MissionAsync(Lineage? lineage, Employee? employee = null, MissionStatusEnum status = MissionStatusEnum.Pending, int hop = 0)
        {
            Mission mission = new Mission("work", "do it") { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, Status = status, EmployeeId = employee?.Id };
            if (lineage != null) LineageContext.Apply(new LineagePosition { LineageId = lineage.Id, Hop = hop, Depth = hop }, mission);
            return Db.Missions.CreateAsync(mission);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _Database.Dispose();
        }

        #endregion

        #region Private-Methods

        private async Task<Employee> HireAsync(string name, string? manager)
        {
            EmployeeService employees = new EmployeeService(Db, new OrganizationTreeService(Db));
            EmployeeWriteResult result = await employees.CreateAsync(Admin, new EmployeeCreateRequest { Name = name, ParentEmployeeId = manager }.ToEmployee()).ConfigureAwait(false);
            return result.Employee ?? throw new InvalidOperationException(result.Message);
        }

        #endregion
    }
}
