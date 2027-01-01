namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Threading;
    using System.Threading.Tasks;
    using SyslogLogging;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// CRUD and query descriptors for the dock database methods: create, read, update, existence,
    /// enumeration (all, paginated, by vessel), available-dock discovery (found and none), delete,
    /// and not-found paths. Each case builds a fresh SQLite store seeded with a fleet and vessel.
    /// Tenant and user dock lists return newest created docks first. The tenant cascade case uses an isolated in-process server.
    /// </summary>
    public sealed class DockDatabaseSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Database.DockDatabase";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the Dock Database suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("dock_create", "Dock_Create", TestTags.Positive, async () =>
            {
                TestDatabaseSetup setup = await SetupWithVesselAsync();
                using (setup.Database)
                {
                    DatabaseDriver db = setup.Database.Driver;
                    Dock dock = new Dock(setup.Vessel.Id);
                    dock.WorktreePath = "/tmp/worktree";
                    dock.BranchName = "armada/test";

                    Dock result = await db.Docks.CreateAsync(dock);

                    AssertNotNull(result);
                    AssertEqual(dock.Id, result.Id);
                    AssertEqual(setup.Vessel.Id, result.VesselId);
                    AssertEqual("/tmp/worktree", result.WorktreePath);
                    AssertEqual("armada/test", result.BranchName);
                    AssertTrue(result.Active);
                }
            }));

            cases.Add(CaseAsync("dock_enumerate_pages_ties_by_id", "Dock_Enumerate_EqualTimestampsPageWithoutGapsOrDuplicatesInBothOrders", TestTags.Positive, async () =>
            {
                TestDatabaseSetup setup = await SetupWithVesselAsync();
                using (setup.Database)
                {
                    DatabaseDriver db = setup.Database.Driver;
                    DateTime same = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
                    List<string> ids = new List<string>();
                    for (int i = 0; i < 5; i++)
                    {
                        Dock dock = new Dock(setup.Vessel.Id) { BranchName = "armada/tie/" + i, CreatedUtc = same, LastUpdateUtc = same };
                        ids.Add((await db.Docks.CreateAsync(dock)).Id);
                    }

                    Dictionary<EnumerationOrderEnum, List<string>> byOrder = new Dictionary<EnumerationOrderEnum, List<string>>();
                    foreach (EnumerationOrderEnum order in new[] { EnumerationOrderEnum.CreatedAscending, EnumerationOrderEnum.CreatedDescending })
                    {
                        List<string> seen = new List<string>();
                        for (int page = 1; page <= 3; page++)
                        {
                            EnumerationResult<Dock> result = await db.Docks.EnumerateAsync(new EnumerationQuery { VesselId = setup.Vessel.Id, Order = order, Skip = (page - 1) * 2, MaxResults = 2 });
                            AssertEqual(5L, result.TotalRecords, order + " total");
                            seen.AddRange(result.Objects.Select(d => d.Id));
                        }

                        AssertEqual(5, seen.Distinct().Count(), order + ": no duplicates across pages: " + String.Join(",", seen));
                        AssertTrue(ids.All(seen.Contains), order + ": no gaps across pages");
                        byOrder[order] = seen;
                    }

                    // The id tie-break follows the provider's collation; descending must be the exact reverse of ascending.
                    List<string> reversed = byOrder[EnumerationOrderEnum.CreatedAscending].AsEnumerable().Reverse().ToList();
                    AssertEqual(String.Join(",", reversed), String.Join(",", byOrder[EnumerationOrderEnum.CreatedDescending]), "descending is the reverse of ascending (deterministic id tie-break)");
                }
            }));

            cases.Add(CaseAsync("dock_read", "Dock_Read", TestTags.Positive, async () =>
            {
                TestDatabaseSetup setup = await SetupWithVesselAsync();
                using (setup.Database)
                {
                    DatabaseDriver db = setup.Database.Driver;
                    Dock dock = new Dock(setup.Vessel.Id);
                    dock.WorktreePath = "/tmp/worktree";
                    dock.BranchName = "armada/test";
                    await db.Docks.CreateAsync(dock);

                    Dock? result = await db.Docks.ReadAsync(dock.Id);

                    AssertNotNull(result);
                    AssertEqual(dock.Id, result!.Id);
                    AssertEqual(setup.Vessel.Id, result.VesselId);
                    AssertEqual("/tmp/worktree", result.WorktreePath);
                    AssertEqual("armada/test", result.BranchName);
                    AssertTrue(result.Active);
                }
            }));

            cases.Add(CaseAsync("dock_update", "Dock_Update", TestTags.Positive, async () =>
            {
                TestDatabaseSetup setup = await SetupWithVesselAsync();
                using (setup.Database)
                {
                    DatabaseDriver db = setup.Database.Driver;
                    Dock dock = new Dock(setup.Vessel.Id);
                    dock.WorktreePath = "/tmp/worktree";
                    dock.BranchName = "armada/test";
                    await db.Docks.CreateAsync(dock);

                    dock.WorktreePath = "/tmp/worktree-updated";
                    dock.BranchName = "armada/updated";
                    dock.Active = false;
                    Dock updated = await db.Docks.UpdateAsync(dock);

                    AssertNotNull(updated);
                    AssertEqual("/tmp/worktree-updated", updated.WorktreePath);
                    AssertEqual("armada/updated", updated.BranchName);
                    AssertFalse(updated.Active);

                    Dock? readBack = await db.Docks.ReadAsync(dock.Id);
                    AssertNotNull(readBack);
                    AssertEqual("/tmp/worktree-updated", readBack!.WorktreePath);
                    AssertEqual("armada/updated", readBack.BranchName);
                    AssertFalse(readBack.Active);
                }
            }));

            cases.Add(CaseAsync("dock_pending_release_round_trips", "Dock_PendingRelease_RoundTripsAndIsNotAvailable", TestTags.Positive, async () =>
            {
                TestDatabaseSetup setup = await SetupWithVesselAsync();
                using (setup.Database)
                {
                    DatabaseDriver db = setup.Database.Driver;
                    Dock plain = await db.Docks.CreateAsync(new Dock(setup.Vessel.Id));
                    Dock read = (await db.Docks.ReadAsync(plain.Id))!;
                    AssertNull(read.ReclaimRequestedUtc);
                    AssertNull(read.ReclaimReason);
                    AssertEqual(0, read.ReclaimAttempts);
                    AssertNull(read.ReclaimLastError);

                    DateTime requested = new DateTime(2027, 1, 2, 3, 4, 5, DateTimeKind.Utc);
                    read.State = DockStateEnum.Reclaiming;
                    read.ReclaimRequestedUtc = requested;
                    read.ReclaimReason = "pipeline handoff";
                    read.ReclaimAttempts = 3;
                    read.ReclaimLastError = "not connected";
                    await db.Docks.UpdateAsync(read);
                    Dock created = new Dock(setup.Vessel.Id) { State = DockStateEnum.Reclaiming, ReclaimRequestedUtc = requested, ReclaimReason = "pipeline handoff", ReclaimAttempts = 3, ReclaimLastError = "not connected" };
                    await db.Docks.CreateAsync(created);
                    foreach (string id in new[] { plain.Id, created.Id })
                    {
                        Dock pending = (await db.Docks.ReadAsync(id))!;
                        AssertEqual(DockStateEnum.Reclaiming, pending.State);
                        AssertEqual(requested, pending.ReclaimRequestedUtc);
                        AssertEqual(DateTimeKind.Utc, pending.ReclaimRequestedUtc!.Value.Kind);
                        AssertEqual("pipeline handoff", pending.ReclaimReason);
                        AssertEqual(3, pending.ReclaimAttempts);
                        AssertEqual("not connected", pending.ReclaimLastError);
                    }
                    AssertNull(await db.Docks.FindAvailableAsync(setup.Vessel.Id), "a dock that is being released is not available");
                }
            }));

            cases.Add(CaseAsync("dock_exists", "Dock_Exists", TestTags.Positive, async () =>
            {
                TestDatabaseSetup setup = await SetupWithVesselAsync();
                using (setup.Database)
                {
                    DatabaseDriver db = setup.Database.Driver;
                    Dock dock = new Dock(setup.Vessel.Id);
                    await db.Docks.CreateAsync(dock);

                    bool exists = await db.Docks.ExistsAsync(dock.Id);
                    AssertTrue(exists);
                }
            }));

            cases.Add(CaseAsync("dock_enumerate", "Dock_Enumerate", TestTags.Positive, async () =>
            {
                TestDatabaseSetup setup = await SetupWithVesselAsync();
                using (setup.Database)
                {
                    DatabaseDriver db = setup.Database.Driver;
                    Dock d1 = new Dock(setup.Vessel.Id);
                    Dock d2 = new Dock(setup.Vessel.Id);
                    Dock d3 = new Dock(setup.Vessel.Id);
                    await db.Docks.CreateAsync(d1);
                    await db.Docks.CreateAsync(d2);
                    await db.Docks.CreateAsync(d3);

                    List<Dock> docks = await db.Docks.EnumerateAsync();

                    AssertNotNull(docks);
                    AssertEqual(3, docks.Count);
                }
            }));

            cases.Add(CaseAsync("dock_enumerate_by_tenant_orders_created_descending", "Dock_EnumerateByTenant orders docks by newest creation time", TestTags.Positive, async () =>
            {
                TestDatabaseSetup setup = await SetupWithVesselAsync();
                using (setup.Database)
                {
                    DatabaseDriver db = setup.Database.Driver;
                    List<TenantMetadata> tenants = await db.Tenants.EnumerateAsync();
                    AssertTrue(tenants.Count > 0, "seeded tenant exists");
                    TenantMetadata tenant = tenants[0];

                    Dock older = new Dock(setup.Vessel.Id);
                    older.TenantId = tenant.Id;
                    older.CreatedUtc = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                    Dock newer = new Dock(setup.Vessel.Id);
                    newer.TenantId = tenant.Id;
                    newer.CreatedUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                    await db.Docks.CreateAsync(older);
                    await db.Docks.CreateAsync(newer);

                    List<Dock> docks = await db.Docks.EnumerateAsync(tenant.Id);

                    AssertEqual(2, docks.Count);
                    AssertEqual(newer.Id, docks[0].Id);
                    AssertEqual(older.Id, docks[1].Id);
                }
            }));

            cases.Add(CaseAsync("dock_enumerate_by_tenant_and_user_orders_created_descending", "Dock_EnumerateByTenantAndUser orders docks by newest creation time", TestTags.Positive, async () =>
            {
                TestDatabaseSetup setup = await SetupWithVesselAsync();
                using (setup.Database)
                {
                    DatabaseDriver db = setup.Database.Driver;
                    List<TenantMetadata> tenants = await db.Tenants.EnumerateAsync();
                    AssertTrue(tenants.Count > 0, "seeded tenant exists");
                    TenantMetadata tenant = tenants[0];
                    List<UserMaster> users = await db.Users.EnumerateAsync(tenant.Id);
                    AssertTrue(users.Count > 0, "seeded tenant user exists");
                    UserMaster user = users[0];

                    Dock older = new Dock(setup.Vessel.Id);
                    older.TenantId = tenant.Id;
                    older.UserId = user.Id;
                    older.CreatedUtc = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                    Dock newer = new Dock(setup.Vessel.Id);
                    newer.TenantId = tenant.Id;
                    newer.UserId = user.Id;
                    newer.CreatedUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                    await db.Docks.CreateAsync(older);
                    await db.Docks.CreateAsync(newer);

                    List<Dock> docks = await db.Docks.EnumerateAsync(tenant.Id, user.Id);

                    AssertEqual(2, docks.Count);
                    AssertEqual(newer.Id, docks[0].Id);
                    AssertEqual(older.Id, docks[1].Id);
                }
            }));

            cases.Add(CaseAsync("tenant_delete_cascades_owned_docks", "Tenant delete removes its dock through the cascade route", TestTags.Positive, async () =>
            {
                string dataDirectory = TestTemp.NewDirectory("dock_tenant_delete");
                using (IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("docktenant", dataDirectory).ConfigureAwait(false))
                using (InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDirectory, isolated.Settings).ConfigureAwait(false))
                {
                    LoggingModule logging = LocalLogging.Create();
                    using (DatabaseDriver db = DatabaseDriverFactory.Create(server.Settings.Database, logging))
                    {
                        await db.InitializeAsync().ConfigureAwait(false);
                        TenantMetadata tenant = new TenantMetadata("Test tenant " + Guid.NewGuid().ToString("N"));
                        await db.Tenants.CreateAsync(tenant).ConfigureAwait(false);

                        UserMaster user = new UserMaster();
                        user.TenantId = tenant.Id;
                        user.Email = "dock-" + Guid.NewGuid().ToString("N") + "@example.test";
                        user.PasswordSha256 = UserMaster.ComputePasswordHash("test-password");
                        await db.Users.CreateAsync(user).ConfigureAwait(false);

                        Fleet fleet = new Fleet("Test fleet " + Guid.NewGuid().ToString("N"));
                        fleet.TenantId = tenant.Id;
                        fleet.UserId = user.Id;
                        await db.Fleets.CreateAsync(fleet).ConfigureAwait(false);

                        Vessel vessel = new Vessel("Test vessel " + Guid.NewGuid().ToString("N"), "https://example.test/repository.git");
                        vessel.TenantId = tenant.Id;
                        vessel.UserId = user.Id;
                        vessel.FleetId = fleet.Id;
                        await db.Vessels.CreateAsync(vessel).ConfigureAwait(false);

                        Dock dock = new Dock(vessel.Id);
                        dock.TenantId = tenant.Id;
                        dock.UserId = user.Id;
                        await db.Docks.CreateAsync(dock).ConfigureAwait(false);

                        HttpResponseMessage response = await server.Client.DeleteAsync("/api/v1/tenants/" + tenant.Id).ConfigureAwait(false);
                        AssertEqual(HttpStatusCode.OK, response.StatusCode, "tenant delete response");
                        AssertNull(await db.Docks.ReadAsync(dock.Id).ConfigureAwait(false), "cascade removes tenant dock");
                    }
                }
            }));

            cases.Add(CaseAsync("dock_enumerate_paginated", "Dock_EnumeratePaginated", TestTags.Positive, async () =>
            {
                TestDatabaseSetup setup = await SetupWithVesselAsync();
                using (setup.Database)
                {
                    DatabaseDriver db = setup.Database.Driver;
                    for (int i = 0; i < 5; i++)
                    {
                        Dock dock = new Dock(setup.Vessel.Id);
                        await db.Docks.CreateAsync(dock);
                    }

                    EnumerationQuery query = new EnumerationQuery();
                    query.MaxResults = 2;

                    EnumerationResult<Dock> result = await db.Docks.EnumerateAsync(query);

                    AssertNotNull(result);
                    AssertTrue(result.Success);
                    AssertEqual(2, result.Objects.Count);
                    AssertEqual(5, (int)result.TotalRecords);
                    AssertEqual(0, result.Skip);
                    AssertEqual(2, result.MaxResults);

                    EnumerationQuery queryPage2 = new EnumerationQuery();
                    queryPage2.MaxResults = 2;
                    queryPage2.Skip = 2;

                    EnumerationResult<Dock> page2 = await db.Docks.EnumerateAsync(queryPage2);

                    AssertEqual(2, page2.Objects.Count);
                    AssertEqual(2, page2.Skip);
                }
            }));

            cases.Add(CaseAsync("dock_enumerate_by_vessel", "Dock_EnumerateByVessel", TestTags.Positive, async () =>
            {
                TestDatabaseSetup setup = await SetupWithVesselAsync();
                using (setup.Database)
                {
                    DatabaseDriver db = setup.Database.Driver;

                    Vessel otherVessel = new Vessel("OtherVessel", "https://github.com/test/other");
                    otherVessel.FleetId = setup.Vessel.FleetId;
                    await db.Vessels.CreateAsync(otherVessel);

                    Dock d1 = new Dock(setup.Vessel.Id);
                    Dock d2 = new Dock(setup.Vessel.Id);
                    Dock d3 = new Dock(otherVessel.Id);
                    await db.Docks.CreateAsync(d1);
                    await db.Docks.CreateAsync(d2);
                    await db.Docks.CreateAsync(d3);

                    List<Dock> docks = await db.Docks.EnumerateByVesselAsync(setup.Vessel.Id);

                    AssertEqual(2, docks.Count);
                    foreach (Dock d in docks)
                    {
                        AssertEqual(setup.Vessel.Id, d.VesselId);
                    }
                }
            }));

            cases.Add(CaseAsync("dock_find_available_found", "Dock_FindAvailable_Found", TestTags.Positive, async () =>
            {
                TestDatabaseSetup setup = await SetupWithVesselAsync();
                using (setup.Database)
                {
                    DatabaseDriver db = setup.Database.Driver;

                    Dock available = new Dock(setup.Vessel.Id);
                    available.Active = true;
                    await db.Docks.CreateAsync(available);

                    Captain captain = new Captain("test-captain");
                    await db.Captains.CreateAsync(captain);
                    Dock assigned = new Dock(setup.Vessel.Id);
                    assigned.CaptainId = captain.Id;
                    await db.Docks.CreateAsync(assigned);

                    Dock? found = await db.Docks.FindAvailableAsync(setup.Vessel.Id);

                    AssertNotNull(found);
                    AssertEqual(available.Id, found!.Id);
                    AssertNull(found.CaptainId);
                    AssertTrue(found.Active);
                }
            }));

            cases.Add(CaseAsync("dock_find_available_skips_pending_release_in_tenant", "Dock_FindAvailable_InTenant_SkipsADockThatIsBeingReleased", TestTags.Negative, async () =>
            {
                TestDatabaseSetup setup = await SetupWithVesselAsync();
                using (setup.Database)
                {
                    DatabaseDriver db = setup.Database.Driver;
                    Dock dock = await db.Docks.CreateAsync(new Dock(setup.Vessel.Id) { TenantId = Constants.DefaultTenantId });
                    AssertEqual(dock.Id, (await db.Docks.FindAvailableAsync(Constants.DefaultTenantId, setup.Vessel.Id))?.Id, "the query sees the dock while nothing is pending");

                    dock.State = DockStateEnum.Reclaiming;
                    await db.Docks.UpdateAsync(dock);
                    AssertNull(await db.Docks.FindAvailableAsync(Constants.DefaultTenantId, setup.Vessel.Id), "a dock that is being released");
                }
            }));

            cases.Add(CaseAsync("dock_find_available_none", "Dock_FindAvailable_None", TestTags.Negative, async () =>
            {
                TestDatabaseSetup setup = await SetupWithVesselAsync();
                using (setup.Database)
                {
                    DatabaseDriver db = setup.Database.Driver;

                    Captain captain = new Captain("test-captain");
                    await db.Captains.CreateAsync(captain);

                    Dock assigned1 = new Dock(setup.Vessel.Id);
                    assigned1.CaptainId = captain.Id;
                    await db.Docks.CreateAsync(assigned1);

                    Dock assigned2 = new Dock(setup.Vessel.Id);
                    assigned2.CaptainId = captain.Id;
                    await db.Docks.CreateAsync(assigned2);

                    Dock? found = await db.Docks.FindAvailableAsync(setup.Vessel.Id);

                    AssertNull(found);
                }
            }));

            cases.Add(CaseAsync("dock_delete", "Dock_Delete", TestTags.Positive, async () =>
            {
                TestDatabaseSetup setup = await SetupWithVesselAsync();
                using (setup.Database)
                {
                    DatabaseDriver db = setup.Database.Driver;
                    Dock dock = new Dock(setup.Vessel.Id);
                    await db.Docks.CreateAsync(dock);

                    await db.Docks.DeleteAsync(dock.Id);

                    Dock? result = await db.Docks.ReadAsync(dock.Id);
                    AssertNull(result);
                }
            }));

            cases.Add(CaseAsync("dock_read_not_found", "Dock_ReadNotFound", TestTags.Negative, async () =>
            {
                TestDatabaseSetup setup = await SetupWithVesselAsync();
                using (setup.Database)
                {
                    DatabaseDriver db = setup.Database.Driver;

                    Dock? result = await db.Docks.ReadAsync("dck_nonexistent");

                    AssertNull(result);
                }
            }));

            cases.Add(CaseAsync("dock_exists_not_found", "Dock_ExistsNotFound", TestTags.Negative, async () =>
            {
                TestDatabaseSetup setup = await SetupWithVesselAsync();
                using (setup.Database)
                {
                    DatabaseDriver db = setup.Database.Driver;

                    bool exists = await db.Docks.ExistsAsync("dck_nonexistent");

                    AssertFalse(exists);
                }
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Dock Database",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<TestDatabaseSetup> SetupWithVesselAsync()
        {
            TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
            DatabaseDriver db = testDb.Driver;

            Fleet fleet = new Fleet("TestFleet");
            await db.Fleets.CreateAsync(fleet);

            Vessel vessel = new Vessel("TestVessel", "https://github.com/test/repo");
            vessel.FleetId = fleet.Id;
            await db.Vessels.CreateAsync(vessel);

            return new TestDatabaseSetup(testDb, vessel);
        }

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

        #region Private-Classes

        /// <summary>
        /// Helper to hold test database and vessel references.
        /// </summary>
        private sealed class TestDatabaseSetup
        {
            /// <summary>
            /// The test database instance.
            /// </summary>
            public TestDatabase Database { get; }

            /// <summary>
            /// The vessel created for test setup.
            /// </summary>
            public Vessel Vessel { get; }

            /// <summary>
            /// Instantiate.
            /// </summary>
            /// <param name="database">Test database.</param>
            /// <param name="vessel">Vessel.</param>
            public TestDatabaseSetup(TestDatabase database, Vessel vessel)
            {
                Database = database ?? throw new ArgumentNullException(nameof(database));
                Vessel = vessel ?? throw new ArgumentNullException(nameof(vessel));
            }
        }

        #endregion
    }
}
