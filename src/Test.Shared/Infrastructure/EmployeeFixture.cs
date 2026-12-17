namespace Test.Shared.Infrastructure
{
    using System;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A database with the employee services and callers of two tenants, for the employee suites. Runs on the configured
    /// provider.
    /// </summary>
    public sealed class EmployeeFixture : IDisposable
    {
        /// <summary>
        /// First tenant.
        /// </summary>
        public const string TenantA = "ten_employees_a";

        /// <summary>
        /// Second tenant.
        /// </summary>
        public const string TenantB = "ten_employees_b";

        /// <summary>
        /// Database driver.
        /// </summary>
        public DatabaseDriver Db { get; }

        /// <summary>
        /// Tree service.
        /// </summary>
        public OrganizationTreeService Tree { get; }

        /// <summary>
        /// Employee service.
        /// </summary>
        public EmployeeService Employees { get; }

        /// <summary>
        /// Admin of the first tenant.
        /// </summary>
        public AuthContext AdminA { get; } = AuthContext.Authenticated(TenantA, "usr_employees_admin_a", false, true, "Test");

        /// <summary>
        /// Admin of the second tenant.
        /// </summary>
        public AuthContext AdminB { get; } = AuthContext.Authenticated(TenantB, "usr_employees_admin_b", false, true, "Test");

        /// <summary>
        /// A person of the first tenant who is no admin.
        /// </summary>
        public AuthContext UserA { get; } = AuthContext.Authenticated(TenantA, "usr_employees_user_a", false, false, "Test");

        /// <summary>
        /// Another person of the first tenant who is no admin.
        /// </summary>
        public AuthContext OtherA { get; } = AuthContext.Authenticated(TenantA, "usr_employees_other_a", false, false, "Test");

        private readonly TestDatabase _TestDatabase;

        private EmployeeFixture(TestDatabase testDatabase)
        {
            _TestDatabase = testDatabase;
            Db = testDatabase.Driver;
            Tree = new OrganizationTreeService(Db);
            Employees = new EmployeeService(Db, Tree);
        }

        /// <summary>
        /// Create the fixture.
        /// </summary>
        /// <returns>The fixture.</returns>
        public static async Task<EmployeeFixture> CreateAsync()
        {
            EmployeeFixture fixture = new EmployeeFixture(await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false));
            foreach (string tenant in new[] { TenantA, TenantB })
                await fixture.Db.Tenants.CreateAsync(new TenantMetadata(tenant) { Id = tenant }).ConfigureAwait(false);
            foreach (AuthContext caller in new[] { fixture.AdminA, fixture.AdminB, fixture.UserA, fixture.OtherA })
                await fixture.Db.Users.CreateAsync(new UserMaster(caller.TenantId!, caller.UserId + "@example.com", "password") { Id = caller.UserId! }).ConfigureAwait(false);
            return fixture;
        }

        /// <summary>
        /// Create an employee and require success.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="name">Name.</param>
        /// <param name="manager">Manager, or null for a root.</param>
        /// <returns>The employee.</returns>
        public async Task<Employee> HireAsync(AuthContext caller, string name, Employee? manager = null)
        {
            Employee employee = new Employee(name, "employee.worker") { ParentEmployeeId = manager?.Id };
            EmployeeWriteResult result = await Employees.CreateAsync(caller, employee).ConfigureAwait(false);
            AssertEqual(EmployeeWriteStatusEnum.Ok, result.Status, "create " + name + ": " + result.Message);
            return result.Employee!;
        }

        /// <summary>
        /// Create a captain in the first tenant.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <returns>The captain.</returns>
        public Task<Captain> CaptainAsync(string name)
        {
            return Db.Captains.CreateAsync(new Captain(name) { TenantId = TenantA, UserId = AdminA.UserId });
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _TestDatabase.Dispose();
        }
    }
}
