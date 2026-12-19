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
    using Armada.Core.Services.Routing;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The composition policy, verifier independence, composed pipelines and pipeline suggestions (AG-6.4, AG-6.6).
    /// </summary>
    public sealed class PipelineCompositionSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.PipelineCompositionPolicy";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Pipeline composition policy", new List<TestCaseDescriptor>
            {
                Case("rules", "Each rule refuses the list that breaks it and passes the one that does not", RulesAsync),
                Case("verifier_is_not_the_builder", "VerifierIndependence refuses the same employee by name, and by the employee a duty resolves to", IndependenceAsync),
                Case("compose_once", "A composed pipeline is not in the catalog, runs one voyage, and the voyage records it", ComposeAsync),
                Case("claimed_once", "Of several dispatches at once, one gets a composed pipeline and the others are refused", ClaimAsync),
                Case("save_into_catalog", "A person saves a composed pipeline into the catalog; an employee's run never does", SaveAsync),
                Case("authority", "compose_pipeline needs ChoosePipeline for any pipeline", AuthorityAsync),
                Case("suggest", "Suggestions rank by record on similar work, and an employee sees only the pipelines it may choose", SuggestAsync)
            });
        }

        private static Task RulesAsync(AuthorityFixture fx)
        {
            AssertEqual("", Rules(DutyEnum.Plan, DutyEnum.Build, DutyEnum.Test, DutyEnum.Judge));
            AssertEqual("Empty", Rules());
            AssertEqual("NoVerifierBeforeLanding", Rules(DutyEnum.Build));
            AssertEqual("NoVerifierBeforeLanding", Rules(DutyEnum.Build, DutyEnum.Judge, DutyEnum.Test));
            AssertEqual("DutyRepeats", Rules(DutyEnum.Build, DutyEnum.Judge, DutyEnum.Judge));
            AssertEqual("", Rules(DutyEnum.Build, DutyEnum.Judge, DutyEnum.Test, DutyEnum.Judge));
            AssertEqual("DutyNotAStage", Rules(DutyEnum.Manage, DutyEnum.Judge));
            List<DutyEnum> many = new List<DutyEnum>();
            for (int i = 0; i < 3; i++) many.AddRange(new[] { DutyEnum.Build, DutyEnum.Judge, DutyEnum.Test, DutyEnum.Judge });
            AssertEqual("", Rules(many.ToArray()), "12 stages are allowed");
            many.Insert(0, DutyEnum.Plan);
            AssertEqual("TooManyStages", Rules(many.ToArray()));
            return Task.CompletedTask;
        }

        private static async Task IndependenceAsync(AuthorityFixture fx)
        {
            AssertNotNull(VerifierIndependence.SliceFinding("Builder", "builder"));
            AssertNull(VerifierIndependence.SliceFinding("Builder", "Judge"));
            AssertNull(VerifierIndependence.SliceFinding("Builder", null));
            List<PipelineStage> same = new List<PipelineStage> { Stage(1, DutyEnum.Build, "Solo"), Stage(2, DutyEnum.Judge, "Solo") };
            AssertEqual(PipelineCompositionRuleEnum.VerifierNotIndependent, PipelineCompositionPolicy.Check(same).Single().Rule);

            // Both duties resolve to the one employee below the dispatcher that holds them.
            fx.Builder.Duties = new List<DutyEnum> { DutyEnum.Build, DutyEnum.Judge };
            await fx.Db.Employees.UpdateAsync(fx.Builder).ConfigureAwait(false);
            PipelineComposition preview = await new PipelineComposer(fx.Db).PreviewAsync(fx.RunOf(fx.Director), Request(DutyEnum.Build, DutyEnum.Judge)).ConfigureAwait(false);
            AssertFalse(preview.Valid, "the same employee resolves to both");
            AssertEqual(PipelineCompositionRuleEnum.VerifierNotIndependent, preview.Findings.Single().Rule, PipelineComposer.Describe(preview.Findings));
            AssertContains("Builder", preview.Findings.Single().Message);
            AssertFalse(preview.Stored, "a preview stores nothing");

            await SeedAsync(fx).ConfigureAwait(false);
            PipelineComposeRequest unknown = Request(DutyEnum.Build, DutyEnum.Judge);
            unknown.Stages[1].EmployeeName = "Strict Reviewer";
            preview = await new PipelineComposer(fx.Db).PreviewAsync(fx.Admin, unknown).ConfigureAwait(false);
            AssertContains("no employee is named Strict Reviewer", PipelineComposer.Describe(preview.Findings), "the built-in employee does not stand in for a misspelled one");
        }

        private static async Task ComposeAsync(AuthorityFixture fx)
        {
            await SeedAsync(fx).ConfigureAwait(false);
            PipelineComposer composer = new PipelineComposer(fx.Db);
            ArgumentException refused = await RefusedAsync(() => composer.ComposeAsync(fx.Admin, Request(DutyEnum.Build))).ConfigureAwait(false);
            AssertContains("nothing verifying it", refused.Message);

            // Hired employees with names of their own and no duty in the request, as the dashboard sends them.
            fx.Builder.Duties = new List<DutyEnum> { DutyEnum.Build };
            await fx.Db.Employees.UpdateAsync(fx.Builder).ConfigureAwait(false);
            PipelineComposeRequest hired = new PipelineComposeRequest { Stages = new List<PipelineStage> { new PipelineStage { Order = 1, EmployeeName = fx.Builder.Name, EmployeeId = fx.Builder.Id }, new PipelineStage { Order = 2, EmployeeName = "Judge" } } };
            PipelineComposition byName = await composer.PreviewAsync(fx.Admin, hired).ConfigureAwait(false);
            AssertTrue(byName.Valid, PipelineComposer.Describe(byName.Findings));
            AssertEqual(DutyEnum.Build, byName.Pipeline!.Stages[0].Duty);

            PipelineComposition composition = await composer.ComposeAsync(fx.RunOf(fx.Vp), Request(DutyEnum.Build, DutyEnum.Judge)).ConfigureAwait(false);
            AssertTrue(composition.Stored, "stored");
            Pipeline stored = (await fx.Db.Pipelines.ReadAsync(composition.Pipeline!.Id).ConfigureAwait(false))!;
            AssertTrue(stored.IsComposed, "composed");
            AssertEqual(fx.Vp.Id, stored.ComposedByEmployeeId);
            AssertEqual(2, stored.Stages.Count);
            AssertFalse((await fx.Db.Pipelines.EnumerateVisibleAsync(EmployeeFixture.TenantA, null, new EnumerationQuery()).ConfigureAwait(false)).Objects.Any(p => p.Id == stored.Id), "not in the catalog");

            AdmiralService admiral = Admiral(fx);
            Voyage voyage = await admiral.CreateVoyageAsync(fx.Admin, Voyage(fx, stored.Id)).ConfigureAwait(false);
            AssertEqual(stored.Id, (await fx.Db.Voyages.ReadAsync(voyage.Id).ConfigureAwait(false))!.PipelineId);
            AssertEqual(voyage.Id, (await fx.Db.Pipelines.ReadAsync(stored.Id).ConfigureAwait(false))!.ComposedForVoyageId);
            ArgumentException again = await RefusedAsync(() => admiral.CreateVoyageAsync(fx.Admin, Voyage(fx, stored.Id))).ConfigureAwait(false);
            AssertContains("already ran voyage " + voyage.Id, again.Message);
        }

        private static async Task ClaimAsync(AuthorityFixture fx)
        {
            await SeedAsync(fx).ConfigureAwait(false);
            Pipeline pipeline = (await new PipelineComposer(fx.Db).ComposeAsync(fx.Admin, Request(DutyEnum.Build, DutyEnum.Judge)).ConfigureAwait(false)).Pipeline!;
            bool[] claims = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => Task.Run(() => fx.Db.Pipelines.ClaimComposedAsync(pipeline.Id, "vyg_racer_" + i)))).ConfigureAwait(false);
            AssertEqual(1, claims.Count(c => c), "one claim wins");
            AssertEqual("vyg_racer_" + Array.IndexOf(claims, true), (await fx.Db.Pipelines.ReadAsync(pipeline.Id).ConfigureAwait(false))!.ComposedForVoyageId);

            // Both dispatches read the pipeline while it was free; the second finds it taken when it claims.
            Pipeline second = (await new PipelineComposer(fx.Db).ComposeAsync(fx.Admin, Request(DutyEnum.Build, DutyEnum.Judge)).ConfigureAwait(false)).Pipeline!;
            Pipeline stale = (await fx.Db.Pipelines.ReadAsync(second.Id).ConfigureAwait(false))!;
            await PipelineComposer.ClaimAsync(fx.Db, second, "vyg_first").ConfigureAwait(false);
            ArgumentException refused = await RefusedAsync(() => PipelineComposer.ClaimAsync(fx.Db, stale, "vyg_late")).ConfigureAwait(false);
            AssertContains("already ran voyage vyg_first", refused.Message);

            // Two Admirals on one database dispatch at once: one voyage is written, and the other is refused and writes none.
            Pipeline raced = (await new PipelineComposer(fx.Db).ComposeAsync(fx.Admin, Request(DutyEnum.Build, DutyEnum.Judge)).ConfigureAwait(false)).Pipeline!;
            AdmiralService[] dispatchers = new[] { Admiral(fx), Admiral(fx) };
            string[] results = await Task.WhenAll(dispatchers.Select(d => Task.Run(async () =>
            {
                try
                {
                    return (await d.CreateVoyageAsync(fx.Admin, Voyage(fx, raced.Id)).ConfigureAwait(false)).Id;
                }
                catch (ArgumentException ex)
                {
                    return ex.Message;
                }
            }))).ConfigureAwait(false);
            string won = results.Single(r => r.StartsWith("vyg_", StringComparison.Ordinal));
            AssertContains("already ran voyage " + won, results.Single(r => r != won));
            List<Voyage> written = (await fx.Db.Voyages.EnumerateAsync().ConfigureAwait(false)).Where(v => v.PipelineId == raced.Id).ToList();
            AssertEqual(won, written.Single().Id, "one voyage");
        }

        private static async Task SaveAsync(AuthorityFixture fx)
        {
            await SeedAsync(fx).ConfigureAwait(false);
            Pipeline pipeline = (await new PipelineComposer(fx.Db).ComposeAsync(fx.Admin, Request(DutyEnum.Build, DutyEnum.Judge)).ConfigureAwait(false)).Pipeline!;
            AssertFalse(PipelineComposer.SaveIntoCatalog(fx.RunOf(fx.Vp), pipeline, "Mine"), "a run");
            AssertTrue(pipeline.IsComposed, "unchanged");
            AssertTrue(PipelineComposer.SaveIntoCatalog(fx.Admin, pipeline, "Quick check"), "a person");
            await fx.Db.Pipelines.UpdateAsync(pipeline).ConfigureAwait(false);
            AssertTrue((await fx.Db.Pipelines.EnumerateVisibleAsync(EmployeeFixture.TenantA, null, new EnumerationQuery()).ConfigureAwait(false)).Objects.Any(p => p.Name == "Quick check"), "in the catalog");
        }

        private static async Task AuthorityAsync(AuthorityFixture fx)
        {
            const string json = "{\"stages\":[{\"duty\":\"Build\"},{\"duty\":\"Judge\"}]}";
            AssertNotEqual(AuthorityOutcomeEnum.Allowed, (await fx.EvaluateAsync(fx.Vp, "compose_pipeline", json).ConfigureAwait(false)).Outcome, "no authority");
            Pipeline one = await CatalogAsync(fx, "One").ConfigureAwait(false);
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.ChoosePipeline, null, new AuthorityScope(AuthorityScopeKindEnum.Pipeline, one.Id)).ConfigureAwait(false);
            AssertNotEqual(AuthorityOutcomeEnum.Allowed, (await fx.EvaluateAsync(fx.Vp, "compose_pipeline", json).ConfigureAwait(false)).Outcome, "one named pipeline is not any pipeline");
            await fx.GrantAsync(fx.Director, AuthorityKindEnum.ChoosePipeline, null, new AuthorityScope(AuthorityScopeKindEnum.Pipeline, "*")).ConfigureAwait(false);
            AssertEqual(AuthorityOutcomeEnum.Allowed, (await fx.EvaluateAsync(fx.Director, "compose_pipeline", json).ConfigureAwait(false)).Outcome, "any pipeline");
        }

        private static async Task SuggestAsync(AuthorityFixture fx)
        {
            Pipeline good = await CatalogAsync(fx, "Good").ConfigureAwait(false);
            Pipeline bad = await CatalogAsync(fx, "Bad").ConfigureAwait(false);
            Pipeline fresh = await CatalogAsync(fx, "Fresh").ConfigureAwait(false);
            for (int i = 0; i < 3; i++)
            {
                await FinishedAsync(fx, good, "Fix parser retry handling", VoyageStatusEnum.Complete).ConfigureAwait(false);
                await FinishedAsync(fx, bad, "Fix parser retry handling", VoyageStatusEnum.Failed).ConfigureAwait(false);
            }

            PipelineSuggester suggester = new PipelineSuggester(fx.Db);
            PipelineSuggestRequest work = new PipelineSuggestRequest { Title = "Parser retry handling", MaxResults = 50 };
            List<PipelineSuggestion> ranked = (await suggester.SuggestAsync(fx.Admin, work).ConfigureAwait(false)).Suggestions
                .Where(s => s.PipelineId == good.Id || s.PipelineId == bad.Id || s.PipelineId == fresh.Id).ToList();
            AssertEqual("Good,Fresh,Bad", String.Join(",", ranked.Select(s => s.PipelineName)));
            AssertEqual(3, ranked[0].SimilarCompleted);
            AssertEqual(0.5, ranked[1].Score, "no record is unknown, not bad");

            AssertEqual(0, (await suggester.SuggestAsync(fx.RunOf(fx.Vp), work).ConfigureAwait(false)).Suggestions.Count, "no authority, nothing to choose");
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.ChoosePipeline, null, new AuthorityScope(AuthorityScopeKindEnum.Pipeline, bad.Id)).ConfigureAwait(false);
            AssertEqual("Bad", (await suggester.SuggestAsync(fx.RunOf(fx.Vp), work).ConfigureAwait(false)).Suggestions.Single().PipelineName);
            await AssertThrowsAsync<ArgumentException>(() => suggester.SuggestAsync(fx.Admin, new PipelineSuggestRequest())).ConfigureAwait(false);
        }

        private static Task SeedAsync(AuthorityFixture fx)
        {
            return new EmployeeSeedService(fx.Db, fx.Employees.Employees, BlackBoxTestKit.Logging()).SeedAsync();
        }

        private static Task<Pipeline> CatalogAsync(AuthorityFixture fx, string name)
        {
            return fx.Db.Pipelines.CreateAsync(new Pipeline(name)
            {
                TenantId = EmployeeFixture.TenantA, UserId = fx.Admin.UserId, Scope = ScopeEnum.TenantWide,
                Stages = new List<PipelineStage> { new PipelineStage(1, "Worker") }
            });
        }

        private static Task<Voyage> FinishedAsync(AuthorityFixture fx, Pipeline pipeline, string title, VoyageStatusEnum status)
        {
            return fx.Db.Voyages.CreateAsync(new Voyage(title) { TenantId = EmployeeFixture.TenantA, UserId = fx.Admin.UserId, PipelineId = pipeline.Id, Status = status });
        }

        private static async Task<ArgumentException> RefusedAsync(Func<Task> action)
        {
            try
            {
                await action().ConfigureAwait(false);
            }
            catch (ArgumentException ex)
            {
                return ex;
            }

            throw new AssertionException("expected a refusal");
        }

        private static string Rules(params DutyEnum[] duties)
        {
            return String.Join(",", PipelineCompositionPolicy.Check(duties.Select((d, i) => Stage(i + 1, d, d + " employee")).ToList()).Select(f => f.Rule));
        }

        private static PipelineStage Stage(int order, DutyEnum duty, string employee)
        {
            return new PipelineStage(order, employee) { Duty = duty };
        }

        private static PipelineComposeRequest Request(params DutyEnum[] duties)
        {
            return new PipelineComposeRequest { Stages = duties.Select(d => new PipelineStage { Duty = d }).ToList() };
        }

        private static VoyageCreationRequest Voyage(AuthorityFixture fx, string pipelineId)
        {
            VoyageCreationRequest request = new VoyageCreationRequest { Title = "composed", VesselId = fx.Vessel1.Id, PipelineId = pipelineId };
            request.Missions.Add(new MissionDescription("one", "a"));
            return request;
        }

        private static AdmiralService Admiral(AuthorityFixture fx)
        {
            LoggingModule logging = BlackBoxTestKit.Logging();
            ArmadaSettings settings = new ArmadaSettings();
            StubGitService git = new StubGitService();
            DockService docks = new DockService(logging, fx.Db, settings, git);
            CaptainService captains = new CaptainService(logging, fx.Db, settings, git, docks);
            return new AdmiralService(logging, fx.Db, settings, captains, new MissionService(logging, fx.Db, settings, docks, captains), new VoyageService(logging, fx.Db), docks);
        }

        private static TestCaseDescriptor Case(string id, string name, Func<AuthorityFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                fx.Vessel1.UserId = fx.Admin.UserId;
                await fx.Db.Vessels.UpdateAsync(fx.Vessel1, ct).ConfigureAwait(false);
                await body(fx).ConfigureAwait(false);
            }, tags: new List<string> { TestTags.Positive });
        }
    }
}
