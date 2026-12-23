namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.DemoSeed.StandIns;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The seed of the review environment (docs/REVIEW_2.0.md) leaves room for the work its tour starts: "Fix issue 7
    /// properly." and the stand-ins' small changes go to storefront, the release of step 10 to design-kit, and the
    /// director's hand-down and the release's dependent updates to help-center. A seeded branch that waits in the merge
    /// queue of the offline Harbor must not hold the only voyage slot of one of these.
    /// </summary>
    public sealed class ReviewSeedSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ReviewSeed";

        private static readonly string[] _TourRepositories = new[] { "storefront", "design-kit", "help-center" };

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "tour_work_finds_a_voyage_slot", "New work on storefront, design-kit and help-center is admitted at once in a freshly seeded review environment",
                    ct => TourWorkFindsSlotAsync(), tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "stand_in_without_the_repository", "A stand-in asked for work takes the named repository, else the first one, and with none it has an answer instead of an error",
                    ct => { StandInRepository(); return Task.CompletedTask; }, tags: new List<string> { TestTags.Negative })
            };
            return new TestSuiteDescriptor(SuiteId, "Review environment seed", cases);
        }

        private static void StandInRepository()
        {
            List<KeyValuePair<string, string>> seeded = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("help-center", "vsl_help"), new KeyValuePair<string, string>("storefront", "vsl_store")
            };
            AssertEqual("vsl_store", StandInTurn.ChooseRepository(seeded, "storefront"), "the named one");
            List<KeyValuePair<string, string>> own = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("my-app", "vsl_mine") };
            AssertEqual("vsl_mine", StandInTurn.ChooseRepository(own, "storefront"), "an organization of its own: its first repository");
            AssertNull(StandInTurn.ChooseRepository(new List<KeyValuePair<string, string>>(), "storefront"), "no repository at all");
            AssertFalse(StandInTurn.NoRepositoryAnswer.Contains('\u2014'), "no em-dash");
            AssertTrue(StandInTurn.NoRepositoryAnswer.Contains("repository", StringComparison.Ordinal), "it says what is missing");
            string waiting = "has finished. Results:\nMission \"Docs\" on storefront: finished and not merged yet, on branch armada/x.";
            AssertContains("lands when you approve it", StandInTurn.FinishedAnswer(waiting), "a landing that waits is not called landed");
            AssertContains("done and landed", StandInTurn.FinishedAnswer("has finished. Results:\nMission \"Docs\" on storefront: complete, landed."));
        }

        private static async Task TourWorkFindsSlotAsync()
        {
            string dir = Path.Combine(Path.GetTempPath(), "armada-review-seed-" + Guid.NewGuid().ToString("N"));
            try
            {
                int exit = await Armada.DemoSeed.Program.Main(new[]
                {
                    "--data-dir", dir, "--captains", "scripted", "--owner", "admin", "--admiral-port", "17990", "--mcp-port", "17991",
                    "--admin-password", "seed-test-a1", "--reviewer-password", "seed-test-r1"
                }).ConfigureAwait(false);
                AssertEqual(0, exit, "the seeder finished");

                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                DatabaseSettings settings = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dir, "db", Constants.DefaultDatabaseFilename) };
                using DatabaseDriver db = DatabaseDriverFactory.Create(settings, logging);
                await db.InitializeAsync().ConfigureAwait(false);
                foreach (string name in _TourRepositories)
                {
                    Vessel vessel = await db.Vessels.ReadByNameAsync(Constants.DefaultTenantId, name).ConfigureAwait(false)
                        ?? throw new AssertionException("the seed has no repository " + name);
                    List<MissionAdmissionSnapshot> snapshots = await db.Missions.EnumerateAdmissionSnapshotsAsync(vessel.Id).ConfigureAwait(false);
                    Mission candidate = new Mission("New work of the tour") { Id = "msn_tourcandidate", VesselId = vessel.Id, VoyageId = "vyg_tourcandidate", Status = MissionStatusEnum.Pending };
                    MissionAssignmentBlocker? blocker = VesselAdmission.EvaluateSnapshots(candidate, vessel, snapshots);
                    AssertNull(blocker, name + ": " + blocker?.Summary);
                }
            }
            finally
            {
                try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
    }
}
