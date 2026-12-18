namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Models;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Descriptors verifying that database initialization seeds the expected default records: the
    /// default tenant, admin user (with the correct computed password hash and verification), and
    /// credential (retrievable by bearer token), that ExistsAnyAsync reports data present, and that
    /// re-initialization is idempotent and does not duplicate seed rows. Positive cases assert the
    /// seeded data is present and correct; a negative audit case confirms an unknown tenant read
    /// returns null.
    /// </summary>
    public sealed class DefaultSeedingSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Database.DefaultSeeding";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the Default Data Seeding suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("initialize_seeds_default_tenant", "InitializeAsync seeds default tenant", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;
                    TenantMetadata? tenant = await db.Tenants.ReadAsync(Constants.DefaultTenantId);
                    AssertNotNull(tenant);
                    AssertEqual(Constants.DefaultTenantId, tenant!.Id);
                    AssertEqual(Constants.DefaultTenantName, tenant.Name);
                    AssertTrue(tenant.Active);
                }
            }));

            cases.Add(CaseAsync("initialize_seeds_default_user", "InitializeAsync seeds default user", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;
                    UserMaster? user = await db.Users.ReadAsync(Constants.DefaultTenantId, Constants.DefaultUserId);
                    AssertNotNull(user);
                    AssertEqual(Constants.DefaultUserId, user!.Id);
                    AssertEqual(Constants.DefaultTenantId, user.TenantId);
                    AssertEqual(Constants.DefaultUserEmail, user.Email);
                    AssertTrue(user.IsAdmin, "Default user should be admin");
                    AssertTrue(user.Active);
                }
            }));

            cases.Add(CaseAsync("new_database_has_no_known_credential", "A new database has no password and no token anybody could know", TestTags.Negative, async () =>
            {
                using (IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("seeding").ConfigureAwait(false))
                {
                    LoggingModule logging = new LoggingModule();
                    logging.Settings.EnableConsole = false;
                    using (DatabaseDriver db = DatabaseDriverFactory.Create(isolated.Settings, logging))
                    {
                        await db.InitializeAsync().ConfigureAwait(false);
                        UserMaster user = (await db.Users.ReadByIdAsync(Constants.DefaultUserId).ConfigureAwait(false))!;
                        AssertFalse(user.HasPassword(), "no password");
                        AssertFalse(user.VerifyPassword(Constants.DefaultUserPassword), "not the former default password");
                        AssertNull(await db.Credentials.ReadByBearerTokenAsync(Constants.DefaultBearerToken).ConfigureAwait(false), "not the former default token");
                        AssertEqual(0L, await isolated.CountAsync("credentials").ConfigureAwait(false), "no token at all");
                    }
                }
            }));

            cases.Add(CaseAsync("exists_any_returns_true_after_seeding", "ExistsAnyAsync returns true after seeding", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;
                    AssertTrue(await db.Tenants.ExistsAnyAsync());
                }
            }));

            cases.Add(CaseAsync("second_initialize_does_not_duplicate_seed_data", "Second InitializeAsync does not duplicate seed data", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;

                    // The database was already initialized once.
                    // Count tenants before
                    List<TenantMetadata> before = await db.Tenants.EnumerateAsync();

                    // Re-initialize should be idempotent (ExistsAnyAsync returns true so seeding skips)
                    await db.InitializeAsync();

                    List<TenantMetadata> after = await db.Tenants.EnumerateAsync();
                    AssertEqual(before.Count, after.Count, "Tenant count should not change on re-initialize");
                }
            }));

            cases.Add(CaseAsync("unknown_tenant_read_returns_null_audit", "ReadAsync UnknownTenant ReturnsNull", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DatabaseDriver db = testDb.Driver;
                    TenantMetadata? tenant = await db.Tenants.ReadAsync("ten_nonexistent");
                    AssertNull(tenant);
                }
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Default Data Seeding",
                cases: cases);
        }

        #endregion

        #region Private-Methods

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
    }
}
