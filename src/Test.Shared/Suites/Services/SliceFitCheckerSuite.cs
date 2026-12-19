namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-6.3: a table of estimates against limits and model profiles, the order of results, envelope scopes and the
    /// measured envelope (AG-6.1).
    /// </summary>
    public sealed class SliceFitCheckerSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.SliceFitChecker";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("estimate_table", "Each estimate answers Fits, TooLarge or Unknown against the employee's envelope", TestTags.Positive, EstimateTable),
                Case("smallest_limit_wins", "The limit is the smallest of the employee's, the vessel's and the mission's, and names where it came from", TestTags.Positive, SmallestLimitWins),
                Case("captain_profiles", "A captain whose profile serves too little context, too few files or no tools is no candidate", TestTags.Negative, CaptainProfiles),
                Case("worst_result", "TooLarge outranks NoCandidate, Unknown and Fits, and only the first two block", TestTags.Positive, WorstResult),
                Case("scope_choice", "A captain target outranks a tier, a tier a duty, and an envelope for another scope never applies", TestTags.Positive, ScopeChoice),
                Case("measured_envelope", "The measured envelope is the largest band passed first time in eight of the last ten attempts", TestTags.Positive, Measured)
            };
            return new TestSuiteDescriptor(SuiteId, "The fit check of slices (AG-6.3)", cases);
        }

        private static void EstimateTable()
        {
            EmployeeEnvelope envelope = new EmployeeEnvelope { MaxFiles = 3, MaxSteps = 12, MaxContextTokens = 32000 };
            Expect(SliceFitResultEnum.Fits, envelope, 3, 12, 32000, "at every limit");
            Expect(SliceFitResultEnum.Fits, envelope, 1, null, null, "one number is enough");
            Expect(SliceFitResultEnum.TooLarge, envelope, 4, 12, 32000, "one file over");
            Expect(SliceFitResultEnum.TooLarge, envelope, 3, 13, 32000, "one step over");
            Expect(SliceFitResultEnum.TooLarge, envelope, 3, 12, 32001, "one token over");
            Expect(SliceFitResultEnum.Unknown, envelope, null, null, null, "no estimate");
            Expect(SliceFitResultEnum.Unknown, null, 3, 12, 32000, "no envelope");
            SliceFit fit = Check(envelope, 9, 12, null);
            AssertContains("Estimated 9 files, over the limit of 3.", String.Join(" ", fit.Reasons));
        }

        private static void SmallestLimitWins()
        {
            SliceFitInput input = new SliceFitInput
            {
                Estimate = new SliceEstimate { Files = 4 },
                EmployeeEnvelope = new EmployeeEnvelope { MaxFiles = 6, MaxSteps = 10, Capabilities = new List<string> { "tools" } },
                VesselEnvelope = new WorkerEnvelope { MaxFiles = 5, MaxSteps = 20 },
                MissionEnvelope = new WorkerEnvelope { MaxFiles = 3, RequiredTools = new List<string> { "mcp" } }
            };
            SliceFit fit = new SliceFit();
            SliceFitChecker.Check(input, fit);
            AssertEqual(3, fit.Limit.MaxFiles, "the mission's");
            AssertEqual(10, fit.Limit.MaxSteps, "the employee's");
            AssertEqual("mcp,tools", String.Join(",", fit.Limit.Capabilities));
            AssertContains("maxFiles: mission worker envelope", String.Join("; ", fit.Limit.Sources));
            AssertEqual(SliceFitResultEnum.TooLarge, fit.Result);
        }

        private static void CaptainProfiles()
        {
            EmployeeEnvelope envelope = new EmployeeEnvelope { MaxFiles = 8 };
            SliceFitCandidate small = Candidate("small", 16000, null, true);
            SliceFitCandidate large = Candidate("large", 200000, null, true);
            SliceFitCandidate twoFiles = Candidate("two files", 200000, 2, true);
            SliceFitCandidate noProfile = new SliceFitCandidate { Captain = new Captain("no profile") };
            AssertEqual(SliceFitResultEnum.NoCandidate, With(envelope, 4, 40000, small).Result, "too little context");
            SliceFit mixed = With(envelope, 4, 40000, small, large);
            AssertEqual(SliceFitResultEnum.Fits, mixed.Result, "one that can take it is enough");
            AssertEqual(large.Captain.Id, mixed.CandidateCaptainIds.Single());
            AssertEqual(SliceFitResultEnum.NoCandidate, With(envelope, 4, null, twoFiles).Result, "a profile's file cap");
            AssertEqual(SliceFitResultEnum.Unknown, With(envelope, 4, 40000, noProfile).Result, "a captain without a profile is not refused");
            AssertEqual(SliceFitResultEnum.Unknown, With(envelope, 4, 40000, small, noProfile).Result, "an unknown captain is not ruled out");
            AssertEqual(SliceFitResultEnum.NoCandidate, With(envelope, 4, null).Result, "no captain at all");
            envelope.Capabilities = new List<string> { "tools" };
            AssertEqual(SliceFitResultEnum.NoCandidate, With(envelope, 4, null, Candidate("no tools", 200000, null, false)).Result, "a capability the model lacks");
        }

        private static void WorstResult()
        {
            AssertEqual(SliceFitResultEnum.TooLarge, SliceFitChecker.Worst(SliceFitResultEnum.NoCandidate, SliceFitResultEnum.TooLarge));
            AssertEqual(SliceFitResultEnum.NoCandidate, SliceFitChecker.Worst(SliceFitResultEnum.NoCandidate, SliceFitResultEnum.Unknown));
            AssertEqual(SliceFitResultEnum.Unknown, SliceFitChecker.Worst(SliceFitResultEnum.Fits, SliceFitResultEnum.Unknown));
            AssertEqual("TooLarge,NoCandidate", String.Join(",", Enum.GetValues<SliceFitResultEnum>().Where(SliceFitChecker.Blocks)));
        }

        private static void ScopeChoice()
        {
            CaptainTarget local = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.Mux };
            EmployeeEnvelope any = new EmployeeEnvelope { MaxFiles = 20 };
            EmployeeEnvelope build = new EmployeeEnvelope { Duty = DutyEnum.Build, MaxFiles = 10 };
            EmployeeEnvelope economy = new EmployeeEnvelope { Tier = CaptainTierEnum.Economy, MaxFiles = 5 };
            EmployeeEnvelope mux = new EmployeeEnvelope { CaptainTarget = local, MaxFiles = 2 };
            List<EmployeeEnvelope> all = new List<EmployeeEnvelope> { any, build, economy, mux };
            AssertEqual(2, EnvelopeScopes.Choose(all, DutyEnum.Build, CaptainTierEnum.Economy, local)!.MaxFiles, "target first");
            AssertEqual(5, EnvelopeScopes.Choose(all, DutyEnum.Build, CaptainTierEnum.Economy, null)!.MaxFiles, "then tier");
            AssertEqual(10, EnvelopeScopes.Choose(all, DutyEnum.Build, CaptainTierEnum.Premium, null)!.MaxFiles, "then duty");
            AssertEqual(20, EnvelopeScopes.Choose(all, DutyEnum.Judge, null, null)!.MaxFiles, "then the one for everything");
            AssertNull(EnvelopeScopes.Choose(new List<EmployeeEnvelope> { economy }, DutyEnum.Build, CaptainTierEnum.Premium, null), "another tier's");
        }

        private static void Measured()
        {
            List<EnvelopeAttempt> attempts = new List<EnvelopeAttempt>();
            Add(attempts, SizeBandEnum.Small, 10, 10);
            Add(attempts, SizeBandEnum.Medium, 10, 8);
            Add(attempts, SizeBandEnum.Large, 10, 7);
            EnvelopeMeasurement measured = EnvelopeMeasurer.Measure(attempts).Single();
            AssertEqual(SizeBandEnum.Medium, measured.SizeBand, measured.Summary);
            AssertEqual(8, measured.MaxFiles, "the limit of the band");
            AssertEqual(10, measured.SampleCount);
            AssertEqual(8, measured.FirstPassCount);
            attempts.Clear();
            Add(attempts, SizeBandEnum.Small, 7, 7);
            AssertNull(EnvelopeMeasurer.Measure(attempts).Single().SizeBand, "seven attempts prove nothing yet");
        }

        private static void Add(List<EnvelopeAttempt> attempts, SizeBandEnum band, int count, int passed)
        {
            for (int i = 0; i < count; i++)
            {
                attempts.Add(new EnvelopeAttempt
                {
                    MissionId = "msn_" + band + i, Duty = DutyEnum.Build, Tier = CaptainTierEnum.Economy, SizeBand = band, FirstPass = i < passed,
                    EndedUtc = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMinutes(i)
                });
            }
        }

        private static void Expect(SliceFitResultEnum expected, EmployeeEnvelope? envelope, int? files, int? steps, int? context, string why)
        {
            AssertEqual(expected, Check(envelope, files, steps, context).Result, why);
        }

        private static SliceFit Check(EmployeeEnvelope? envelope, int? files, int? steps, int? context)
        {
            SliceFit fit = new SliceFit();
            SliceFitChecker.Check(new SliceFitInput { Estimate = new SliceEstimate { Files = files, Steps = steps, ContextTokens = context }, EmployeeEnvelope = envelope }, fit);
            return fit;
        }

        private static SliceFit With(EmployeeEnvelope envelope, int files, int? context, params SliceFitCandidate[] candidates)
        {
            SliceFit fit = new SliceFit();
            SliceFitChecker.Check(new SliceFitInput { Estimate = new SliceEstimate { Files = files, ContextTokens = context }, EmployeeEnvelope = envelope, Candidates = candidates.ToList() }, fit);
            return fit;
        }

        private static SliceFitCandidate Candidate(string name, int context, int? files, bool tools)
        {
            ModelProfile profile = new ModelProfile();
            profile.Identity.ServedContextTokens = context;
            profile.Rendering.MaxFilesPerMission = files;
            profile.Capabilities.ToolsAvailable = tools;
            return new SliceFitCandidate { Captain = new Captain(name), Profile = profile };
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Action body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, ct => { body(); return Task.CompletedTask; }, tags: new List<string> { tag });
        }
    }
}
