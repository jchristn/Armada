namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// GET /api/v1/voyages/{id}/flow: every mission of a voyage with its stages, runs, reworks and rescues, nothing invented for
    /// what was not recorded, the limit, and the read rules of a voyage.
    /// </summary>
    public sealed class VoyageFlowApiSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.VoyageFlow";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("missions_and_rework", "Parallel missions, a child, a rework loop and an integration mission, with tokens per run and null for what was not recorded", async (fx, user) =>
            {
                DateTime t0 = DateTime.UtcNow.AddHours(-2);
                string voyageId, build, review, rework, second, parallel, child, last;
                using (DatabaseDriver db = await OpenDatabaseAsync(fx).ConfigureAwait(false))
                {
                    voyageId = (await db.Voyages.CreateAsync(new Voyage { TenantId = user.TenantId, UserId = user.UserId, Title = "Flow voyage", Description = "Add tables." }).ConfigureAwait(false)).Id;
                    build = await StageAsync(db, user, voyageId, "Add the table [Worker]", DutyEnum.Build, null, t0, m => { m.Description = "One table."; m.Status = MissionStatusEnum.WorkProduced; m.StartedUtc = t0.AddMinutes(20); m.CompletedUtc = t0.AddMinutes(30); }).ConfigureAwait(false);
                    review = await StageAsync(db, user, voyageId, "Add the table [Judge]", DutyEnum.Judge, build, t0.AddSeconds(1), m => { m.Status = MissionStatusEnum.Failed; m.FailureReason = "Rejected"; }).ConfigureAwait(false);
                    parallel = await StageAsync(db, user, voyageId, "Write the guide [Worker]", DutyEnum.Build, null, t0.AddSeconds(2), null).ConfigureAwait(false);
                    child = await StageAsync(db, user, voyageId, "Build on the table", DutyEnum.Build, null, t0.AddSeconds(3), m => { m.ParentMissionId = build; m.BranchStrategy = MissionBranchStrategyEnum.ContinueParent; m.Status = MissionStatusEnum.Pending; }).ConfigureAwait(false);
                    last = await StageAsync(db, user, voyageId, "Integrate", DutyEnum.Build, null, t0.AddSeconds(4), m => { m.WaitForVoyageWorkers = true; m.Status = MissionStatusEnum.Pending; }).ConfigureAwait(false);
                    rework = await StageAsync(db, user, voyageId, "Rework 1: Add the table [Worker]", DutyEnum.Build, review, t0.AddMinutes(40), m => { m.ReworkRound = 1; m.Status = MissionStatusEnum.WorkProduced; }).ConfigureAwait(false);
                    second = await StageAsync(db, user, voyageId, "[Judge] Review rework 1: Add the table", DutyEnum.Judge, rework, t0.AddMinutes(41), m => m.Status = MissionStatusEnum.Pending).ConfigureAwait(false);
                    await OutcomeAsync(db, user, build, 1, StageDispositionEnum.TieredUp, "model-a", t0, t0.AddMinutes(10)).ConfigureAwait(false);
                    await OutcomeAsync(db, user, build, 2, StageDispositionEnum.Completed, "model-b", t0.AddMinutes(20), t0.AddMinutes(30)).ConfigureAwait(false);
                    await UsageAsync(db, user, build, "model-a", 100, 10, t0.AddMinutes(10), 0.25).ConfigureAwait(false);
                    await UsageAsync(db, user, build, "model-b", 200, 20, t0.AddMinutes(30), 0.5).ConfigureAwait(false);
                }

                using HttpClient client = user.CreateClient(fx.BaseUrl);
                VoyageFlow flow = await GetAsync(client, voyageId).ConfigureAwait(false);
                AssertEqual(voyageId, flow.VoyageId, "voyage");
                AssertEqual("Flow voyage", flow.Title, "title");
                AssertEqual("Add tables.", flow.Request.Brief, "brief of the voyage");
                AssertEqual("Add tables.".Length, flow.Request.BriefLength, "length of the same text");
                AssertEqual(user.UserId, flow.Request.UserId, "who asked");
                AssertNull(flow.Request.EmployeeId, "no employee asked");
                AssertNull(flow.VesselId, "no vessel");
                AssertFalse(flow.Truncated, "whole");
                AssertEqual(4, flow.MissionCount, "logical missions");
                AssertEqual(String.Join(",", build, parallel, child, last), String.Join(",", flow.Missions.Select(m => m.MissionId)), "oldest first");

                VoyageFlowMission table = flow.Missions[0];
                AssertEqual("Add the table", table.Title, "title without the employee");
                AssertEqual(String.Join(",", build, review, rework, second), Stages(table), "the rework loop in order");
                AssertEqual(1, table.Stages[2].ReworkRound, "rework round");
                AssertEqual(2, table.Stages[0].RunCount, "a tier-up is a second run");
                AssertEqual(100L, table.Stages[0].Runs[0].Usage!.InputTokens, "tokens of the first run");
                AssertEqual(200L, table.Stages[0].Runs[1].Usage!.InputTokens, "tokens of the second run");
                AssertEqual(0.75m, table.Stages[0].Usage!.Cost!.Amount, "reported cost");
                AssertNull(table.Stages[3].Usage, "no tokens is null, not zero");
                AssertNull(table.Stages[3].Runs.Single().StartedUtc, "not started");
                AssertNull(table.ParentMissionId, "no parent");

                AssertEqual(build, flow.Missions[2].ParentMissionId, "the child names its parent");
                AssertEqual(MissionBranchStrategyEnum.ContinueParent, flow.Missions[2].BranchStrategy, "and its branch strategy");
                AssertFalse(flow.Missions[2].WaitForVoyageWorkers, "not an integration mission");
                AssertTrue(flow.Missions[3].WaitForVoyageWorkers, "integration mission");
            }));

            cases.Add(CaseAsync("rescues", "A rescue stands with the mission it rescues, with its stages, inside and outside the voyage, with and without an incident", async (fx, user) =>
            {
                DateTime t0 = DateTime.UtcNow.AddHours(-1);
                E2ETenantUser other = await E2ETenantUser.CreateAsync(fx.AuthClient, "vflow-rescuer", false, user.TenantId).ConfigureAwait(false);
                string voyageId, login, loginReview, rescue, rescueReview, outside, again, menu, menuRescue, hidden;
                using (DatabaseDriver db = await OpenDatabaseAsync(fx).ConfigureAwait(false))
                {
                    voyageId = (await db.Voyages.CreateAsync(new Voyage { TenantId = user.TenantId, UserId = user.UserId, Title = "Rescues" }).ConfigureAwait(false)).Id;
                    login = await StageAsync(db, user, voyageId, "Fix the login [Worker]", DutyEnum.Build, null, t0, m => m.Status = MissionStatusEnum.Failed).ConfigureAwait(false);
                    loginReview = await StageAsync(db, user, voyageId, "Fix the login [Judge]", DutyEnum.Judge, login, t0.AddSeconds(1), m => m.Status = MissionStatusEnum.Cancelled).ConfigureAwait(false);
                    menu = await StageAsync(db, user, voyageId, "Fix the menu", DutyEnum.Build, null, t0.AddSeconds(2), m => m.Status = MissionStatusEnum.Failed).ConfigureAwait(false);
                    rescue = await StageAsync(db, user, voyageId, "Recover the login", DutyEnum.Build, null, t0.AddMinutes(10), m => { m.IsRescue = true; m.RescueOfMissionId = login; }).ConfigureAwait(false);
                    rescueReview = await StageAsync(db, user, voyageId, "Review the recovery", DutyEnum.Judge, rescue, t0.AddMinutes(11), null).ConfigureAwait(false);
                    outside = await StageAsync(db, user, null, "[Rescue] Fix the login", DutyEnum.Build, null, t0.AddMinutes(20), m => { m.IsRescue = true; m.RescueOfMissionId = login; }).ConfigureAwait(false);
                    again = await StageAsync(db, user, null, "[Rescue] [Rescue] Fix the login", DutyEnum.Build, null, t0.AddMinutes(30), m => { m.IsRescue = true; m.RescueOfMissionId = outside; }).ConfigureAwait(false);
                    hidden = await StageAsync(db, other, null, "[Rescue] Fix the login", DutyEnum.Build, null, t0.AddMinutes(40), m => { m.IsRescue = true; m.RescueOfMissionId = login; }).ConfigureAwait(false);
                    menuRescue = await StageAsync(db, user, voyageId, "[Rescue] Fix the menu", DutyEnum.Build, null, t0.AddMinutes(50), m => { m.IsRescue = true; m.RescueOfMissionId = menu; }).ConfigureAwait(false);
                    await db.Incidents.CreateAsync(new Incident { TenantId = user.TenantId, UserId = user.UserId, Title = "Failed", MissionId = login, VoyageId = voyageId, RescueMissionIds = new List<string> { rescue, outside, hidden } }).ConfigureAwait(false);
                    await db.Incidents.CreateAsync(new Incident { TenantId = user.TenantId, UserId = user.UserId, Title = "Failed again", MissionId = outside, RescueMissionIds = new List<string> { again } }).ConfigureAwait(false);
                }

                using HttpClient client = user.CreateClient(fx.BaseUrl);
                VoyageFlow flow = await GetAsync(client, voyageId).ConfigureAwait(false);
                AssertEqual(2, flow.MissionCount, "rescues are not missions of their own");
                AssertEqual(2, flow.Missions.Count, "both missions");
                AssertEqual(String.Join(",", login, loginReview, rescue, rescueReview, outside, again), Stages(flow.Missions[0]), "stages, then rescues oldest first; another person's rescue is left out");
                AssertEqual(login, flow.Missions[0].Stages[2].RescueOfMissionId, "rescue of");
                AssertEqual("Fix the login", flow.Missions[0].Title, "title of the mission");
                AssertEqual(menu + "," + menuRescue, Stages(flow.Missions[1]), "a rescue whose incident is gone");
                AssertNull(flow.Request.Brief, "no description");
                AssertEqual(0, flow.Request.BriefLength, "so no length");
                AssertContains(hidden, Stages((await GetAsync(fx.AuthClient, voyageId).ConfigureAwait(false)).Missions[0]), "a global admin sees every rescue");
            }));

            cases.Add(CaseAsync("rescue_renamed", "A rescue stays with the mission it rescues after it is renamed and its incident is deleted, also a rescue of that rescue", async (fx, user) =>
            {
                DateTime t0 = DateTime.UtcNow.AddHours(-1);
                E2ETenantUser other = await E2ETenantUser.CreateAsync(fx.AuthClient, "vflow-renamer", false, user.TenantId).ConfigureAwait(false);
                string voyageId, original, rescue, again, hidden, lone, incident;
                using (DatabaseDriver db = await OpenDatabaseAsync(fx).ConfigureAwait(false))
                {
                    voyageId = (await db.Voyages.CreateAsync(new Voyage { TenantId = user.TenantId, UserId = user.UserId, Title = "Renamed" }).ConfigureAwait(false)).Id;
                    original = await StageAsync(db, user, voyageId, "Fix the login", DutyEnum.Build, null, t0, m => m.Status = MissionStatusEnum.Failed).ConfigureAwait(false);
                    lone = await StageAsync(db, user, voyageId, "Fix the menu", DutyEnum.Build, null, t0.AddSeconds(1), null).ConfigureAwait(false);
                    rescue = await StageAsync(db, user, voyageId, "[Rescue] Fix the login", DutyEnum.Build, null, t0.AddMinutes(10), m => { m.IsRescue = true; m.RescueOfMissionId = original; }).ConfigureAwait(false);
                    again = await StageAsync(db, user, voyageId, "[Rescue] Second try", DutyEnum.Build, null, t0.AddMinutes(20), m => { m.IsRescue = true; m.RescueOfMissionId = rescue; }).ConfigureAwait(false);
                    hidden = await StageAsync(db, other, voyageId, "Not yours", DutyEnum.Build, null, t0.AddMinutes(30), m => { m.IsRescue = true; m.RescueOfMissionId = original; }).ConfigureAwait(false);
                    incident = (await db.Incidents.CreateAsync(new Incident { TenantId = user.TenantId, UserId = user.UserId, Title = "Failed", MissionId = original, VoyageId = voyageId, RescueMissionIds = new List<string> { rescue } }).ConfigureAwait(false)).Id;
                }

                using HttpClient client = user.CreateClient(fx.BaseUrl);
                string stages = String.Join(",", original, rescue, again);
                AssertEqual(stages, Stages((await GetAsync(client, voyageId).ConfigureAwait(false)).Missions[0]), "before");

                Mission renamed = await JsonHelper.DeserializeAsync<Mission>(await client.GetAsync("/api/v1/missions/" + rescue).ConfigureAwait(false)).ConfigureAwait(false);
                renamed.Title = "Recover the login";
                AssertStatusCode(HttpStatusCode.OK, await fx.AuthClient.PutAsync("/api/v1/missions/" + rescue, JsonHelper.ToJsonContent(renamed)).ConfigureAwait(false), "rename");
                AssertStatusCode(HttpStatusCode.NoContent, await fx.AuthClient.DeleteAsync("/api/v1/incidents/" + incident).ConfigureAwait(false), "delete the incident");
                using (DatabaseDriver db = await OpenDatabaseAsync(fx).ConfigureAwait(false))
                {
                    Mission? stored = await db.Missions.ReadAsync(rescue).ConfigureAwait(false);
                    AssertEqual("Recover the login", stored!.Title, "renamed");
                    AssertEqual(original, stored.RescueOfMissionId, "the link is kept");
                    AssertNull(await db.Incidents.ReadAsync(incident).ConfigureAwait(false), "no incident");
                    Dictionary<string, string> oldest = await db.Missions.EnumerateRescuesByVoyageAsync(voyageId, 2).ConfigureAwait(false);
                    AssertEqual(rescue + "," + again, String.Join(",", oldest.Keys.OrderBy(id => id == rescue ? 0 : 1)), "bounded, oldest first");
                }

                VoyageFlow flow = await GetAsync(client, voyageId).ConfigureAwait(false);
                AssertEqual(2, flow.MissionCount, "the rescues are not missions of their own");
                AssertEqual(stages, Stages(flow.Missions[0]), "after; another person's rescue is left out");
                AssertEqual(lone, Stages(flow.Missions[1]), "the other mission alone");
                AssertContains(hidden, Stages((await GetAsync(fx.AuthClient, voyageId).ConfigureAwait(false)).Missions[0]), "a global admin sees every rescue");
                foreach (string id in new[] { original, rescue, again })
                {
                    HttpResponseMessage response = await client.GetAsync("/api/v1/missions/" + id + "/flow").ConfigureAwait(false);
                    AssertStatusCode(HttpStatusCode.OK, response, "flow of the mission");
                    MissionFlow own = await JsonHelper.DeserializeAsync<MissionFlow>(response).ConfigureAwait(false);
                    AssertEqual(stages, String.Join(",", own.Stages.Select(s => s.MissionId)), "the same stages on the mission's own page, from " + id);
                }
            }));

            cases.Add(CaseAsync("empty_and_single", "A voyage without missions is empty, not missing; a voyage of one mission shows that mission's brief", async (fx, user) =>
            {
                string empty, single;
                using (DatabaseDriver db = await OpenDatabaseAsync(fx).ConfigureAwait(false))
                {
                    empty = (await db.Voyages.CreateAsync(new Voyage { TenantId = user.TenantId, UserId = user.UserId, Title = "Empty" }).ConfigureAwait(false)).Id;
                    single = (await db.Voyages.CreateAsync(new Voyage { TenantId = user.TenantId, UserId = user.UserId, Title = "Single" }).ConfigureAwait(false)).Id;
                    await StageAsync(db, user, single, "Alone", DutyEnum.Build, null, DateTime.UtcNow, m => m.Description = "Do this one thing.").ConfigureAwait(false);
                }

                using HttpClient client = user.CreateClient(fx.BaseUrl);
                VoyageFlow none = await GetAsync(client, empty).ConfigureAwait(false);
                AssertEqual(0, none.Missions.Count, "no missions");
                AssertEqual(0, none.MissionCount, "none counted");
                AssertFalse(none.Truncated, "nothing left out");
                AssertNull(none.Request.Brief, "no brief");
                VoyageFlow one = await GetAsync(client, single).ConfigureAwait(false);
                AssertEqual("Do this one thing.", one.Request.Brief, "brief of the only mission");
                AssertEqual("Do this one thing.".Length, one.Request.BriefLength, "its length");
            }));

            cases.Add(CaseAsync("truncation", "Whole missions are kept, oldest first; only a first mission longer than the limit is cut", async (fx, user) =>
            {
                DateTime t0 = DateTime.UtcNow.AddHours(-1);
                using DatabaseDriver db = await OpenDatabaseAsync(fx).ConfigureAwait(false);
                string voyageId = (await db.Voyages.CreateAsync(new Voyage { TenantId = user.TenantId, UserId = user.UserId, Title = "Large" }).ConfigureAwait(false)).Id;
                List<string> roots = new List<string>();
                for (int i = 0; i < 3; i++)
                {
                    string build = await StageAsync(db, user, voyageId, "Part " + i + " [Worker]", DutyEnum.Build, null, t0.AddMinutes(i), null).ConfigureAwait(false);
                    await StageAsync(db, user, voyageId, "Part " + i + " [Judge]", DutyEnum.Judge, build, t0.AddMinutes(i).AddSeconds(1), null).ConfigureAwait(false);
                    roots.Add(build);
                }

                AuthContext caller = AuthContext.Authenticated(user.TenantId, user.UserId, false, false, "test");
                VoyageFlow whole = (await new VoyageFlowService(db, null, 6).ReadAsync(caller, voyageId).ConfigureAwait(false))!;
                AssertFalse(whole.Truncated, "exactly at the limit");
                AssertEqual(3, whole.Missions.Count, "all missions");
                VoyageFlow part = (await new VoyageFlowService(db, null, 5).ReadAsync(caller, voyageId).ConfigureAwait(false))!;
                AssertTrue(part.Truncated, "one stage too many");
                AssertEqual(roots[0] + "," + roots[1], String.Join(",", part.Missions.Select(m => m.MissionId)), "the oldest missions");
                AssertTrue(part.Missions.All(m => m.Stages.Count == 2), "whole");
                AssertEqual(3, part.MissionCount, "the full count");
                VoyageFlow cut = (await new VoyageFlowService(db, null, 1).ReadAsync(caller, voyageId).ConfigureAwait(false))!;
                AssertTrue(cut.Truncated, "cut");
                AssertEqual(roots[0], Stages(cut.Missions.Single()), "the start of the first mission");
            }));

            cases.Add(CaseAsync("scoping", "The journey follows the read rules of the voyage, and leaves out missions the caller may not read", async (fx, user) =>
            {
                E2ETenantUser other = await E2ETenantUser.CreateAsync(fx.AuthClient, "vflow-other", false, user.TenantId).ConfigureAwait(false);
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "vflow-admin", true, user.TenantId).ConfigureAwait(false);
                E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "vflow-stranger", true).ConfigureAwait(false);
                string voyageId;
                using (DatabaseDriver db = await OpenDatabaseAsync(fx).ConfigureAwait(false))
                {
                    voyageId = (await db.Voyages.CreateAsync(new Voyage { TenantId = user.TenantId, UserId = user.UserId, Title = "Shared" }).ConfigureAwait(false)).Id;
                    await StageAsync(db, user, voyageId, "Mine", DutyEnum.Build, null, DateTime.UtcNow, null).ConfigureAwait(false);
                    await StageAsync(db, other, voyageId, "Theirs", DutyEnum.Build, null, DateTime.UtcNow, null).ConfigureAwait(false);
                }

                using HttpClient owner = user.CreateClient(fx.BaseUrl);
                using HttpClient colleague = other.CreateClient(fx.BaseUrl);
                using HttpClient tenantAdmin = admin.CreateClient(fx.BaseUrl);
                using HttpClient outsider = stranger.CreateClient(fx.BaseUrl);
                AssertEqual("Mine", (await GetAsync(owner, voyageId).ConfigureAwait(false)).Missions.Single().Title, "the owner does not see the other person's mission");
                AssertEqual(2, (await GetAsync(tenantAdmin, voyageId).ConfigureAwait(false)).MissionCount, "a tenant admin sees both");
                AssertEqual(2, (await GetAsync(fx.AuthClient, voyageId).ConfigureAwait(false)).MissionCount, "a global admin sees both");
                foreach (string path in new[] { "/api/v1/voyages/" + voyageId, "/api/v1/voyages/" + voyageId + "/flow" })
                {
                    AssertStatusCode(HttpStatusCode.NotFound, await colleague.GetAsync(path).ConfigureAwait(false), "another user of the tenant: " + path);
                    AssertStatusCode(HttpStatusCode.NotFound, await outsider.GetAsync(path).ConfigureAwait(false), "another tenant: " + path);
                    AssertStatusCode(HttpStatusCode.Unauthorized, await fx.UnauthClient.GetAsync(path).ConfigureAwait(false), "anonymous: " + path);
                }
                AssertStatusCode(HttpStatusCode.NotFound, await owner.GetAsync("/api/v1/voyages/vyg_missing/flow").ConfigureAwait(false), "unknown voyage");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "E2E Voyage Flow", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static string Stages(VoyageFlowMission mission)
        {
            return String.Join(",", mission.Stages.Select(s => s.MissionId));
        }

        private static async Task<string> StageAsync(DatabaseDriver db, E2ETenantUser user, string? voyageId, string title, DutyEnum? duty, string? dependsOn, DateTime createdUtc, Action<Mission>? change)
        {
            Mission mission = new Mission { TenantId = user.TenantId, UserId = user.UserId, VoyageId = voyageId, Title = title, Duty = duty, EmployeeName = duty?.ToString(), DependsOnMissionId = dependsOn, CreatedUtc = createdUtc, Status = MissionStatusEnum.Complete };
            change?.Invoke(mission);
            return (await db.Missions.CreateAsync(mission).ConfigureAwait(false)).Id;
        }

        private static async Task OutcomeAsync(DatabaseDriver db, E2ETenantUser user, string missionId, int attempt, StageDispositionEnum disposition, string model, DateTime start, DateTime end)
        {
            await db.StageOutcomes.CreateAsync(new StageOutcome { TenantId = user.TenantId, UserId = user.UserId, MissionId = missionId, EmployeeName = "Worker", Model = model, Attempt = attempt, Disposition = disposition, StartedUtc = start, EndedUtc = end }).ConfigureAwait(false);
        }

        private static async Task UsageAsync(DatabaseDriver db, E2ETenantUser user, string missionId, string model, long input, long output, DateTime createdUtc, double cost)
        {
            await db.TokenUsage.CreateAsync(new TokenUsageRecord { TenantId = user.TenantId, UserId = user.UserId, Source = "mission", SourceId = missionId, Model = model, InputTokens = input, OutputTokens = output, TotalTokens = input + output, CreatedUtc = createdUtc, ReportedCost = cost, CostCurrency = "USD" }).ConfigureAwait(false);
        }

        private static async Task<VoyageFlow> GetAsync(HttpClient client, string voyageId)
        {
            HttpResponseMessage response = await client.GetAsync("/api/v1/voyages/" + voyageId + "/flow").ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.OK, response, "flow of " + voyageId);
            return await JsonHelper.DeserializeAsync<VoyageFlow>(response).ConfigureAwait(false);
        }

        private static async Task<DatabaseDriver> OpenDatabaseAsync(E2EServerFixture fx)
        {
            LoggingModule quiet = LocalLogging.Create();
            DatabaseSettings settings = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(fx.TempDir, "armada.db") };
            DatabaseDriver db = DatabaseDriverFactory.Create(settings, quiet);
            await db.InitializeAsync().ConfigureAwait(false);
            return db;
        }

        private TestCaseDescriptor CaseAsync(string caseId, string displayName, Func<E2EServerFixture, E2ETenantUser, Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: async (CancellationToken ct) =>
                {
                    E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                    E2ETenantUser user = await E2ETenantUser.CreateAsync(fx.AuthClient, "vflow-" + caseId.Replace('_', '-'), false).ConfigureAwait(false);
                    await body(fx, user).ConfigureAwait(false);
                },
                tags: new List<string> { TestTags.EndToEnd });
        }

        #endregion
    }
}
