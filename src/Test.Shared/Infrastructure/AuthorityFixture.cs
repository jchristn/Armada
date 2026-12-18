namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// An organization with two fleets, for the authority suites: VP over Director over Builder, and Other beside them. Admin
    /// owns it, and Grantor is another tenant admin.
    /// </summary>
    public sealed class AuthorityFixture : IDisposable
    {
        /// <summary>Employees, users and tenants.</summary>
        public EmployeeFixture Employees { get; }

        /// <summary>Database.</summary>
        public DatabaseDriver Db { get; }

        /// <summary>Authority service.</summary>
        public AuthorityService Authority { get; }

        /// <summary>Grants.</summary>
        public AuthorityGrantService Grants { get; }

        /// <summary>The owner, signed in.</summary>
        public AuthContext Admin { get; }

        /// <summary>Another tenant admin, signed in.</summary>
        public AuthContext Grantor { get; }

        /// <summary>The root.</summary>
        public Employee Vp { get; private set; } = null!;

        /// <summary>Reports to the VP.</summary>
        public Employee Director { get; private set; } = null!;

        /// <summary>Reports to the Director.</summary>
        public Employee Builder { get; private set; } = null!;

        /// <summary>A root of its own.</summary>
        public Employee Other { get; private set; } = null!;

        /// <summary>The fleet of vessel 2.</summary>
        public Fleet Fleet2 { get; private set; } = null!;

        /// <summary>A vessel.</summary>
        public Vessel Vessel1 { get; private set; } = null!;

        /// <summary>A vessel in fleet 2.</summary>
        public Vessel Vessel2 { get; private set; } = null!;

        private AuthorityFixture(EmployeeFixture employees)
        {
            Employees = employees;
            Db = employees.Db;
            Authority = new AuthorityService(Db);
            Grants = new AuthorityGrantService(Db, Authority);
            Admin = AsPerson(employees.AdminA);
            Grantor = AsPerson(AuthContext.Authenticated(EmployeeFixture.TenantA, "usr_authority_grantor", false, true, "Session"));
        }

        /// <summary>
        /// Create the organization in a new test database.
        /// </summary>
        /// <returns>The fixture.</returns>
        public static async Task<AuthorityFixture> CreateAsync()
        {
            AuthorityFixture fx = new AuthorityFixture(await EmployeeFixture.CreateAsync().ConfigureAwait(false));
            await fx.Db.Users.CreateAsync(new UserMaster(EmployeeFixture.TenantA, "authority-grantor@example.com", "password") { Id = fx.Grantor.UserId!, IsTenantAdmin = true }).ConfigureAwait(false);
            UserMaster owner = (await fx.Db.Users.ReadByIdAsync(fx.Admin.UserId!).ConfigureAwait(false))!;
            owner.IsTenantAdmin = true;
            await fx.Db.Users.UpdateAsync(owner).ConfigureAwait(false);
            fx.Vp = await fx.Employees.HireAsync(fx.Admin, "VP").ConfigureAwait(false);
            fx.Director = await fx.Employees.HireAsync(fx.Admin, "Director", fx.Vp).ConfigureAwait(false);
            fx.Builder = await fx.Employees.HireAsync(fx.Admin, "Builder", fx.Director).ConfigureAwait(false);
            fx.Other = await fx.Employees.HireAsync(fx.Admin, "Other").ConfigureAwait(false);
            Fleet fleet1 = await fx.Db.Fleets.CreateAsync(new Fleet("authority fleet 1") { TenantId = EmployeeFixture.TenantA }).ConfigureAwait(false);
            fx.Fleet2 = await fx.Db.Fleets.CreateAsync(new Fleet("authority fleet 2") { TenantId = EmployeeFixture.TenantA }).ConfigureAwait(false);
            fx.Vessel1 = await fx.Db.Vessels.CreateAsync(new Vessel("authority vessel 1", "https://example.com/acme/one") { TenantId = EmployeeFixture.TenantA, FleetId = fleet1.Id }).ConfigureAwait(false);
            fx.Vessel2 = await fx.Db.Vessels.CreateAsync(new Vessel("authority vessel 2", "https://example.com/acme/two") { TenantId = EmployeeFixture.TenantA, FleetId = fx.Fleet2.Id }).ConfigureAwait(false);
            return fx;
        }

        /// <summary>
        /// A caller as a signed-in person.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <returns>The session.</returns>
        public static AuthContext AsPerson(AuthContext caller)
        {
            AuthContext person = AuthContext.Authenticated(caller.TenantId!, caller.UserId!, caller.IsAdmin, caller.IsTenantAdmin, "Session");
            person.CredentialKind = CredentialKindEnum.Session;
            person.ElevatedUntilUtc = DateTime.UtcNow.AddMinutes(5);
            return person;
        }

        /// <summary>
        /// A caller as a harness token.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="credentialId">Credential id, or null.</param>
        /// <returns>The token's caller.</returns>
        public AuthContext AsToken(AuthContext caller, string? credentialId = null)
        {
            AuthContext token = AuthContext.Authenticated(caller.TenantId!, caller.UserId!, caller.IsAdmin, caller.IsTenantAdmin, "Bearer", credentialId);
            token.CredentialKind = CredentialKindEnum.Harness;
            return token;
        }

        /// <summary>
        /// A run of an employee.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <returns>The run's caller.</returns>
        public AuthContext RunOf(Employee employee)
        {
            AuthContext run = AuthContext.Authenticated(EmployeeFixture.TenantA, Admin.UserId!, false, false, "RunToken");
            run.EmployeeId = employee.Id;
            run.RunTokenId = "rtk_test";
            return run;
        }

        /// <summary>
        /// A run that carries a mission token of 1.x.
        /// </summary>
        /// <param name="employee">Employee the mission names.</param>
        /// <param name="duty">Duty of the mission.</param>
        /// <param name="ownerIsAdmin">Whether the mission's owner is a tenant admin.</param>
        /// <returns>The run's caller.</returns>
        public async Task<AuthContext> MissionRunAsync(Employee employee, DutyEnum duty, bool ownerIsAdmin)
        {
            Mission mission = await Db.Missions.CreateAsync(new Mission("authority mission") { TenantId = EmployeeFixture.TenantA, UserId = Admin.UserId, EmployeeId = employee.Id, Duty = duty, VesselId = Vessel1.Id }).ConfigureAwait(false);
            AuthContext run = AuthContext.Authenticated(EmployeeFixture.TenantA, Admin.UserId!, false, ownerIsAdmin, "Session");
            run.MissionId = mission.Id;
            return run;
        }

        /// <summary>
        /// Grant an authority as Grantor.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="kind">Authority kind.</param>
        /// <param name="change">Changes to the request, or null.</param>
        /// <param name="scopes">Scopes.</param>
        /// <returns>The item.</returns>
        public async Task<AuthorityItem> GrantAsync(Employee employee, AuthorityKindEnum kind, Action<AuthorityGrantRequest>? change, params AuthorityScope[] scopes)
        {
            AuthorityGrantRequest request = new AuthorityGrantRequest { Kind = kind, Scopes = new List<AuthorityScope>(scopes) };
            change?.Invoke(request);
            AuthorityResult<AuthorityItem> result = await Grants.GrantAsync(Grantor, employee.Id, request).ConfigureAwait(false);
            AssertEqual(EmployeeWriteStatusEnum.Ok, result.Status, "grant " + kind + ": " + result.Message);
            return result.Value!;
        }

        /// <summary>
        /// Judge a tool call of an employee's run.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="tool">Tool name.</param>
        /// <param name="json">Arguments.</param>
        /// <returns>The decision.</returns>
        public Task<AuthorityDecision> EvaluateAsync(Employee employee, string tool, string json)
        {
            return Authority.EvaluateAsync(RunOf(employee), AuthorityAct.ForTool(tool, json));
        }

        /// <summary>
        /// Judge a dispatch to a vessel.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="vesselId">Vessel id.</param>
        /// <returns>The decision.</returns>
        public Task<AuthorityDecision> DispatchAsync(Employee employee, string vesselId)
        {
            return EvaluateAsync(employee, "dispatch", JsonHelper.Serialize(new { vesselId = vesselId, title = "t" }));
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Employees.Dispose();
        }
    }
}
