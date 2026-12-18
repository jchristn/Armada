namespace Test.Shared.Suites.Services
{
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>Host discovery never picks a representative assignment or borrows another session's dock.</summary>
    public sealed class CaptainContextResolverSuite : IArmadaTestSuite
    {
        public TestSuiteDescriptor Build()
        {
            const string suite = "Services.CaptainContextResolver";
            List<TestCaseDescriptor> cases = new();
            foreach (bool sameHost in new[] { true, false })
                cases.Add(new(suite, sameHost ? "common_host" : "ambiguous_hosts", "Captain host discovery: " + (sameHost ? "common host without a guessed worktree" : "explicit Harbor required for different hosts"), async ct =>
                {
                    using TestDatabase f = await TestDatabaseHelper.CreateDatabaseAsync(); var db = f.Driver;
                    Vessel vessel = await db.Vessels.CreateAsync(new Vessel("context", "https://example.invalid/repo"), ct);
                    Captain captain = await db.Captains.CreateAsync(new Captain("context", AgentRuntimeEnum.Mux), ct);
                    Dock first = await db.Docks.CreateAsync(new Dock(vessel.Id) { HarborId = "hbr_first", WorktreePath = "/first" }, ct);
                    Dock second = await db.Docks.CreateAsync(new Dock(vessel.Id) { HarborId = sameHost ? first.HarborId : "hbr_second", WorktreePath = "/second" }, ct);
                    Mission mission = await db.Missions.CreateAsync(new Mission("first") { VesselId = vessel.Id, CaptainId = captain.Id, DockId = first.Id, Status = MissionStatusEnum.InProgress }, ct);
                    await db.Missions.CreateAsync(new Mission("second") { VesselId = vessel.Id, CaptainId = captain.Id, DockId = second.Id, Status = MissionStatusEnum.InProgress }, ct);
                    if (sameHost)
                    {
                        Dock common = (await CaptainContextResolver.ReadDockAsync(db, captain, ct))!;
                        AssertEqual(first.HarborId, common.HarborId); AssertNull(common.WorktreePath);
                    }
                    else await AssertThrowsAsync<InvalidOperationException>(() => CaptainContextResolver.ReadDockAsync(db, captain, ct));
                    AssertEqual(first.Id, (await CaptainContextResolver.ReadDockAsync(db, captain.ForMission(mission), ct))!.Id);
                }));
            cases.Add(new(suite, "exclusive_session_has_no_dock", "A captain held by an exclusive session borrows no mission worktree", async ct =>
            {
                using TestDatabase f = await TestDatabaseHelper.CreateDatabaseAsync(); var db = f.Driver;
                Captain captain = await db.Captains.CreateAsync(new Captain("session"), ct);
                captain.CurrentSessionId = "session-held";
                AssertNull(await CaptainContextResolver.ReadDockAsync(db, captain, ct));
            }));
            return new(suite, "Captain execution context", cases);
        }
    }
}
