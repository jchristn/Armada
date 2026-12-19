namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A v5 plan routed across two tiers (AG-6.31): nobody names a captain, a tier or an employee for its slices, so each goes to
    /// the cheapest tier whose envelope fits its estimate, on a running server.
    /// </summary>
    public sealed class MixedTiersSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.MixedTiers";
        private readonly StubCaptainBehavior _Behavior = new StubCaptainBehavior();

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "A v5 plan across two tiers", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "small_slice_goes_cheap", "A small slice runs at Economy and a large one on the Premium captain, and the assignment says the planner chose", PlanAsync,
                    tags: new List<string> { TestTags.Positive, TestTags.EndToEnd })
            });
        }

        private async Task PlanAsync(CancellationToken token)
        {
            E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            string answer = "```armada-plan\n" + JsonSerializer.Serialize(PlanFitHarness.PlanOf(2, 9)) + "\n```\n[ARMADA:RESULT] COMPLETE";
            _Behavior.OnMission = launch => launch.Prompt.Contains("armada-plan", StringComparison.Ordinal)
                ? new StubMissionScript { Commit = false, Lines = answer.Split('\n').ToList(), FinalMessage = answer } : new StubMissionScript();
            StubCaptainRuntime.Install(fx.Server, _Behavior);
            using ArmadaClient admin = LiveServerSetup.Admin(fx);
            Captain economy = await CaptainAsync(fx, admin, "tier-economy", CaptainTierEnum.Economy).ConfigureAwait(false);
            Captain premium = await CaptainAsync(fx, admin, "tier-premium", CaptainTierEnum.Premium).ConfigureAwait(false);
            Employee worker = (await admin.Employees.GetByNameAsync("Worker").ConfigureAwait(false))!;
            await admin.Envelopes.SetAsync(worker.Id, new EmployeeEnvelopeRequest { Duty = DutyEnum.Build, Tier = CaptainTierEnum.Economy, MaxFiles = 3 }).ConfigureAwait(false);
            await admin.Envelopes.SetAsync(worker.Id, new EmployeeEnvelopeRequest { Duty = DutyEnum.Build, Tier = CaptainTierEnum.Premium, MaxFiles = 12 }).ConfigureAwait(false);

            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(admin, "mixed-tiers").ConfigureAwait(false);
            Pipeline pipeline = (await admin.Pipelines.CreateAsync(new Pipeline
            {
                Name = "MixedTiers" + Guid.NewGuid().ToString("N").Substring(0, 8),
                Stages = new List<PipelineStage> { new PipelineStage { EmployeeName = "Architect", Order = 1 }, new PipelineStage { EmployeeName = "Worker", Order = 2 } }
            }).ConfigureAwait(false))!;
            VoyageCreateRequest request = new VoyageCreateRequest { Title = "Mixed tiers", VesselId = setup.Vessel.Id, Pipeline = pipeline.Name };
            request.Missions.Add(new DispatchRequest { Title = "Plan it", Description = "Plan it" });
            Voyage voyage = (await admin.Voyages.CreateAsync(request).ConfigureAwait(false))!;

            List<Mission> built = new List<Mission>();
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                built = (await fx.Server.Database.Missions.EnumerateByVoyageAsync(voyage.Id, token).ConfigureAwait(false)).Where(m => m.EmployeeName == "Worker").ToList();
                return built.Count == 2 && built.All(m => m.StartedUtc.HasValue);
            }, 90000).ConfigureAwait(false);
            string state = String.Join("; ", (await fx.Server.Database.Missions.EnumerateByVoyageAsync(voyage.Id, token).ConfigureAwait(false)).Select(m => m.Title + " " + m.Status + " " + m.FailureReason)) + String.Join("; ", _Behavior.Errors);
            AssertEqual(2, built.Count(m => m.StartedUtc.HasValue), "both slices ran: " + state);

            List<PlanSlice> slices = (await fx.Server.Database.PlanSlices.EnumerateByPlanAsync(built[0].ArchitectSourceMissionId!, token).ConfigureAwait(false)).OrderBy(s => s.SliceNumber).ToList();
            Mission small = built.Single(m => m.Id == slices[0].MissionId);
            Mission large = built.Single(m => m.Id == slices[1].MissionId);
            AssertEqual(CaptainTierEnum.Economy, small.Tier, "2 files fit the Economy envelope");
            AssertEqual(CaptainTierEnum.Premium, large.Tier, "9 files fit only the Premium one");
            AssertEqual(economy.Id, small.CaptainId, "the cheaper captain is free, so it is used");
            AssertEqual(premium.Id, large.CaptainId);
            AssertEqual(SliceFitResultEnum.Fits, slices[1].FitResult);
            AssertTrue((await AttributionCheck.AssertAsync(fx.Server.Database).ConfigureAwait(false)).Contains("plan_slices"), "every row says whose work it is (AG-9.1)");
        }

        private static async Task<Captain> CaptainAsync(E2EServerFixture fx, ArmadaClient admin, string name, CaptainTierEnum tier)
        {
            Captain captain = await LiveServerSetup.CreateCaptainAsync(admin, name).ConfigureAwait(false);
            captain = (await fx.Server.Database.Captains.ReadAsync(captain.Id).ConfigureAwait(false))!;
            captain.Tier = tier;
            return await fx.Server.Database.Captains.UpdateAsync(captain).ConfigureAwait(false);
        }
    }
}
