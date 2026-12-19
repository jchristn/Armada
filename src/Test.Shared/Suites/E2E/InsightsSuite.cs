namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Socket;
    using Armada.Core.Database;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Postgresql;
    using Armada.Core.Database.Postgresql.Implementations;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Database.Sqlite.Implementations;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Insights;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Insights on a running server (AG-9.26): a seeded organization, every route with the numbers that were seeded, the same
    /// numbers over the WebSocket, MCP and an export, and nothing for another tenant or above an employee's own subtree.
    /// </summary>
    public sealed class InsightsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.Insights";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Insights over REST, the client, WebSocket and MCP", new List<TestCaseDescriptor>
            {
                Case("numbers", "Every view answers through the client with the numbers of the seeded work, and an export has them too", TestTags.Positive, NumbersAsync),
                Case("other_surfaces", "The WebSocket and MCP give the numbers REST gives", TestTags.Positive, SurfacesAsync),
                Case("cli", "The CLI shows a view, usage by employee, a revision's effect and a CSV file, and says which view is unknown", TestTags.Positive, CliAsync),
                Case("employee_scope", "A run reads its own subtree, and nothing above or beside it", TestTags.Negative, EmployeeAsync),
                Case("other_tenant", "Another tenant is told nothing, and only an administrator counts again or sets the time zone", TestTags.Negative, TenantAsync)
            });
        }

        private static async Task NumbersAsync(E2EServerFixture fx)
        {
            World world = await World.SeedAsync(fx).ConfigureAwait(false);
            using ArmadaClient client = world.Client();
            foreach (InsightViewEnum view in Enum.GetValues<InsightViewEnum>())
            {
                InsightsReport any = (await client.Insights.GetAsync(view).ConfigureAwait(false))!;
                AssertTrue(any.View == view && any.Values.Count > 0 && any.Tables.Count > 0, view.ToString());
                AssertContains("View,Table,", (await client.Insights.ExportCsvAsync(view).ConfigureAwait(false))!);
            }

            InsightsReport attention = (await client.Insights.GetAttentionAsync().ConfigureAwait(false))!;
            InsightValue headline = attention.Values["attentionPerChange"];
            AssertEqual("3/6", headline.Numerator + "/" + headline.Denominator);
            AssertTrue(headline.Value == 0.5 && headline.Lower > 0 && headline.Upper > 0.5, headline.Text);
            AssertEqual(60000.0, attention.Values["attentionHandling"].Value);
            InsightsReport organization = (await client.Insights.GetOrganizationAsync(new InsightsQuery { ExecutiveId = world.Head.Id }).ConfigureAwait(false))!;
            AssertEqual("4/6", organization.Values["firstPassRate"].Numerator + "/" + organization.Values["firstPassRate"].Denominator);
            InsightsReport people = (await client.Insights.GetPeopleAsync(new InsightsQuery { SubtreeId = world.Lead.Id }).ConfigureAwait(false))!;
            AssertEqual(world.Builder.Id, people.Tables.Single(t => t.Id == "by_employee").Rows.Single(r => r.Values["missionsFinished"].Numerator > 0).Key);
            InsightsReport cost = (await client.Insights.GetCostAsync().ConfigureAwait(false))!;
            AssertEqual(1200L, cost.Values["tokens"].Numerator);
            AssertEqual(world.Builder.Id, cost.Tables.Single(t => t.Id == "by_employee").Rows[0].Key, "work without a price is not ranked as if it were free");

            string csv = (await client.Insights.ExportCsvAsync(InsightViewEnum.People).ConfigureAwait(false))!;
            AssertTrue(csv.Split("\r\n").Any(l => l.Contains(",by_employee,") && l.Contains(world.Builder.Id) && l.Contains("firstPassRate,0.666667,4,6,")), csv.Substring(0, Math.Min(600, csv.Length)));
            AssertEqual(world.Builder.Id, (await client.Insights.ExportAsync(InsightViewEnum.People, new InsightsQuery { EmployeeId = world.Builder.Id }).ConfigureAwait(false))!.Tables.Single(t => t.Id == "by_employee").Rows.Single().Key);
            AssertEqual(InsightsService.Definitions().Count, (await client.Insights.GetDefinitionsAsync().ConfigureAwait(false))!.Count);
            InsightsRollupStatus status = (await client.Insights.GetStatusAsync().ConfigureAwait(false))!;
            AssertEqual(3, status.Tables.Count);

            RevisionEffect effect = (await client.Employees.GetRevisionEffectAsync(world.Builder.Id, 1).ConfigureAwait(false))!;
            AssertTrue(effect.PreviousNumber == null && effect.Measures.Count > 0, "nothing to compare with");
            LineageSummary summary = (await client.Lineages.GetSummaryAsync(world.LineageId).ConfigureAwait(false))!;
            AssertEqual("6/6", summary.Missions + "/" + summary.Landed);
            EnumerationResult<LineageTimelineEntry> page = (await client.Lineages.EnumerateTimelineAsync(world.LineageId, new Armada.Client.Models.ArmadaPageQuery { MaxResults = 4 }).ConfigureAwait(false))!;
            AssertTrue(page.Objects.Count == 4 && page.TotalRecords >= 6, "a page of it");
            await ExpectAsync(400, () => client.Insights.GetPeopleAsync(new InsightsQuery { Range = "soon" })).ConfigureAwait(false);
            await ExpectAsync(400, () => client.Insights.GetPeopleAsync(new InsightsQuery { Table = "nothing" })).ConfigureAwait(false);
        }

        private static async Task SurfacesAsync(E2EServerFixture fx)
        {
            World world = await World.SeedAsync(fx).ConfigureAwait(false);
            using ArmadaSocket socket = await ConnectAsync(fx, world.Admin.BearerToken).ConfigureAwait(false);
            InsightsReport people = (await socket.CommandAsync<InsightsReport>("get_insights_people", new ArmadaSocketCommand { Query = new { employeeId = world.Builder.Id, table = "by_employee" } }).ConfigureAwait(false))!;
            AssertEqual("4 of 6 (67%, 30 to 90)", people.Tables.Single().Rows.Single().Values["firstPassRate"].Text);
            AssertEqual(6L, (await socket.CommandAsync<LineageSummary>("get_lineage_summary", new ArmadaSocketCommand(world.LineageId)).ConfigureAwait(false))!.Missions);

            using HttpClient mcp = Mcp(fx, world.Admin.BearerToken);
            string view = await McpTestCalls.CallToolAsync(mcp, "get_insights", new { view = "People", employeeId = world.Builder.Id }).ConfigureAwait(false);
            AssertContains("4 of 6 (67%, 30 to 90)", view);
            AssertTrue(view.Length < 12000, "it fits a prompt: " + view.Length);
            AssertContains("3 for 6", await McpTestCalls.CallToolAsync(mcp, "get_attention_summary", new { range = "7d" }).ConfigureAwait(false));
            AssertContains(world.Builder.Name, await McpTestCalls.CallToolAsync(mcp, "get_team_performance", new { employeeId = world.Lead.Id }).ConfigureAwait(false));
            AssertContains(world.Builder.Id, await McpTestCalls.CallToolAsync(mcp, "compare_revisions", new { employeeId = world.Builder.Id, revision = 1 }).ConfigureAwait(false));
            AssertContains(world.LineageId, await McpTestCalls.CallToolAsync(mcp, "get_lineage_summary", new { lineageId = world.LineageId }).ConfigureAwait(false));
            AssertContains("missing required property", await McpTestCalls.CallToolAsync(mcp, "get_insights", new { }).ConfigureAwait(false));
        }

        private static async Task CliAsync(E2EServerFixture fx)
        {
            World world = await World.SeedAsync(fx).ConfigureAwait(false);
            Func<string[], Task<HelmCliRun>> run = args => HelmCliHarness.RunHandledAsync(args.Concat(new[] { "--server", fx.BaseUrl, "--token", world.Admin.BearerToken }).ToArray());
            HelmCliRun people = await run(new[] { "insights", "people", "--json" }).ConfigureAwait(false);
            AssertEqual(0, people.ExitCode, people.Output);
            AssertContains("4 of 6 (67%, 30 to 90)", people.StandardOutput);
            HelmCliRun usage = await run(new[] { "usage", "--by", "employee" }).ConfigureAwait(false);
            AssertEqual(0, usage.ExitCode, usage.Output);
            AssertContains("1,200", usage.Output);
            AssertEqual(0, (await run(new[] { "insights", "status" }).ConfigureAwait(false)).ExitCode);
            HelmCliRun effect = await run(new[] { "employee", "revisions", world.Builder.Id, "--effect" }).ConfigureAwait(false);
            AssertEqual(0, effect.ExitCode, effect.Output);
            string file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "armada-insights-" + Guid.NewGuid().ToString("N") + ".csv");
            try
            {
                HelmCliRun csv = await run(new[] { "insights", "people", "--csv", file }).ConfigureAwait(false);
                AssertEqual(0, csv.ExitCode, csv.Output);
                AssertContains("firstPassRate,0.666667,4,6,", await System.IO.File.ReadAllTextAsync(file).ConfigureAwait(false));
            }
            finally
            {
                System.IO.File.Delete(file);
            }

            AssertNotEqual(0, (await run(new[] { "insights", "people", "--range", "soon" }).ConfigureAwait(false)).ExitCode, "a range that does not read");
        }

        private static async Task EmployeeAsync(E2EServerFixture fx)
        {
            World world = await World.SeedAsync(fx).ConfigureAwait(false);
            string token = await world.RunTokenAsync(world.Lead).ConfigureAwait(false);
            using (ArmadaClient run = Client(fx, token)) await ExpectAsync(401, () => run.Insights.GetPeopleAsync()).ConfigureAwait(false);
            using HttpClient mcp = Mcp(fx, token);
            string own = await McpTestCalls.CallToolAsync(mcp, "get_insights", new { view = "People" }).ConfigureAwait(false);
            AssertContains("4 of 6 (67%, 30 to 90)", own);
            foreach (Employee hidden in new[] { world.Head, world.Peer })
                AssertFalse(own.Contains(hidden.Name, StringComparison.Ordinal) || own.Contains(hidden.Id, StringComparison.Ordinal), "neither its manager nor its peer: " + hidden.Name);
            AssertContains("NotFound", await McpTestCalls.CallToolAsync(mcp, "get_insights", new { view = "People", subtreeId = world.Head.Id }).ConfigureAwait(false));

            string team = await McpTestCalls.CallToolAsync(mcp, "get_team_performance", new { }).ConfigureAwait(false);
            AssertContains(world.Builder.Name, team);
            AssertFalse(team.Contains(world.Peer.Name, StringComparison.Ordinal));
            AssertContains("NotFound", await McpTestCalls.CallToolAsync(mcp, "get_insights", new { view = "People", employeeId = world.Peer.Id }).ConfigureAwait(false));
            AssertContains("NotFound", await McpTestCalls.CallToolAsync(mcp, "compare_revisions", new { employeeId = world.Peer.Id, revision = 1 }).ConfigureAwait(false));
        }

        private static async Task TenantAsync(E2EServerFixture fx)
        {
            World world = await World.SeedAsync(fx).ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "ins-b").ConfigureAwait(false);
            using ArmadaClient other = Client(fx, stranger.BearerToken);
            foreach (InsightViewEnum view in Enum.GetValues<InsightViewEnum>())
            {
                string seen = System.Text.Json.JsonSerializer.Serialize(await other.Insights.ExportAsync(view).ConfigureAwait(false));
                foreach (string secret in new[] { world.Builder.Id, world.Builder.Name, world.Lead.Id, world.Head.Name }) AssertFalse(seen.Contains(secret, StringComparison.Ordinal), view + " names " + secret);
            }

            InsightValue none = (await other.Insights.GetAttentionAsync().ConfigureAwait(false))!.Values["attentionPerChange"];
            AssertTrue(none.Value == null, "no number: " + none.Text);
            await ExpectAsync(404, () => other.Insights.GetPeopleAsync(new InsightsQuery { EmployeeId = world.Builder.Id })).ConfigureAwait(false);
            await ExpectAsync(404, () => other.Employees.GetRevisionEffectAsync(world.Builder.Id, 1)).ConfigureAwait(false);
            await ExpectAsync(404, () => other.Lineages.GetSummaryAsync(world.LineageId)).ConfigureAwait(false);
            await ExpectAsync(404, () => other.Lineages.EnumerateTimelineAsync(world.LineageId)).ConfigureAwait(false);

            E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "ins-m", false, world.Admin.TenantId).ConfigureAwait(false);
            using ArmadaClient person = Client(fx, member.BearerToken);
            await ExpectAsync(403, () => person.Insights.RollUpAsync(new InsightsRollupRequest { From = world.Day, To = world.Day })).ConfigureAwait(false);
            await ExpectAsync(403, () => person.Insights.SetTimeZoneAsync("UTC")).ConfigureAwait(false);
            using ArmadaClient admin = world.Client();
            AssertEqual("Europe/Berlin", (await admin.Insights.SetTimeZoneAsync("Europe/Berlin").ConfigureAwait(false))!.TimeZone);
            AssertEqual("Europe/Berlin", (await admin.Insights.GetPeopleAsync().ConfigureAwait(false))!.TimeZone);
            AssertEqual("UTC", (await other.Insights.GetPeopleAsync().ConfigureAwait(false))!.TimeZone, "a time zone is the tenant's own");
            await ExpectAsync(400, () => admin.Insights.SetTimeZoneAsync("Mars/Base")).ConfigureAwait(false);
        }

        private static ArmadaClient Client(E2EServerFixture fx, string token)
        {
            return new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = token });
        }

        private static HttpClient Mcp(E2EServerFixture fx, string token)
        {
            HttpClient mcp = new HttpClient { BaseAddress = fx.McpClient.BaseAddress };
            mcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return mcp;
        }

        private static async Task<ArmadaSocket> ConnectAsync(E2EServerFixture fx, string token)
        {
            ArmadaSocket socket = new ArmadaSocket(new ArmadaSocketOptions(fx.BaseUrl, () => token));
            TaskCompletionSource snapshot = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            socket.MessageReceived += (sender, message) => { if (message.Type == ArmadaEventTypes.StatusSnapshot) snapshot.TrySetResult(); };
            socket.Start();
            AssertTrue(await Task.WhenAny(snapshot.Task, Task.Delay(15000)).ConfigureAwait(false) == snapshot.Task, "the socket is connected and subscribed");
            return socket;
        }

        private static async Task ExpectAsync(int status, Func<Task> call)
        {
            try
            {
                await call().ConfigureAwait(false);
            }
            catch (ArmadaApiException ex)
            {
                AssertEqual(status, ex.StatusCode, ex.Method + " " + ex.Path + ": " + ex.Message);
                return;
            }

            throw new AssertionException("expected HTTP " + status);
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct => await body(await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false)).ConfigureAwait(false), tags: new List<string> { TestTags.EndToEnd, tag });
        }

        // A tenant with Head over Lead and Peer, and Builder under Lead, who did six reviewed changes yesterday.
        private sealed class World
        {
            internal E2ETenantUser Admin { get; private set; } = null!;

            internal Employee Head { get; private set; } = null!;

            internal Employee Lead { get; private set; } = null!;

            internal Employee Peer { get; private set; } = null!;

            internal Employee Builder { get; private set; } = null!;

            internal string LineageId { get; private set; } = "";

            internal string Day { get; private set; } = "";

            private E2EServerFixture _Fixture = null!;
            private Captain _Captain = null!;

            internal static async Task<World> SeedAsync(E2EServerFixture fx)
            {
                World world = new World { _Fixture = fx, Admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "ins").ConfigureAwait(false) };
                DatabaseDriver db = fx.Server.Components.Database;
                string tenant = world.Admin.TenantId;
                // A day before the tenant existed is never counted.
                BlackBoxSqlDialect sql = db is PostgresqlDatabaseDriver postgresql ? new PostgresqlBlackBoxSqlDialect(postgresql) : new SqliteBlackBoxSqlDialect((SqliteDatabaseDriver)db);
                await sql.WriteAsync((conn, tx) => sql.ExecuteAsync(conn, tx, "UPDATE tenants SET created_utc = @at WHERE id = @id;", cmd =>
                {
                    sql.AddDate(cmd, "@at", DateTime.UtcNow.AddDays(-40));
                    sql.Add(cmd, "@id", tenant);
                }, CancellationToken.None), CancellationToken.None).ConfigureAwait(false);
                using HttpClient session = world.Admin.CreateSessionClient(fx);
                world.Head = await HireAsync(session, "Insights Head", null).ConfigureAwait(false);
                world.Lead = await HireAsync(session, "Insights Lead", world.Head.Id).ConfigureAwait(false);
                world.Peer = await HireAsync(session, "Insights Peer", world.Head.Id).ConfigureAwait(false);
                world.Builder = await HireAsync(session, "Insights Builder", world.Lead.Id).ConfigureAwait(false);
                world._Captain = await db.Captains.CreateAsync(new Captain("ins-" + Guid.NewGuid().ToString("N").Substring(0, 8)) { TenantId = tenant, UserId = world.Admin.UserId }).ConfigureAwait(false);
                Vessel vessel = await db.Vessels.CreateAsync(new Vessel("ins-vessel-" + world._Captain.Id, "https://example.com/" + world._Captain.Id + ".git") { TenantId = tenant, UserId = world.Admin.UserId }).ConfigureAwait(false);
                Lineage lineage = await db.Lineages.CreateAsync(new Lineage { TenantId = tenant, RootEmployeeId = world.Head.Id }).ConfigureAwait(false);
                world.LineageId = lineage.Id;
                DateTime noon = DateTime.UtcNow.Date.AddDays(-1).AddHours(12);
                world.Day = noon.ToString("yyyy-MM-dd");
                for (int i = 0; i < 6; i++)
                {
                    DateTime at = noon.AddMinutes(i);
                    Mission mission = await db.Missions.CreateAsync(new Mission("change " + i, "d")
                    {
                        TenantId = tenant, UserId = world.Admin.UserId, Status = MissionStatusEnum.Complete, EmployeeId = world.Builder.Id, Duty = DutyEnum.Build, CaptainId = world._Captain.Id, VesselId = vessel.Id,
                        BranchName = "armada/ins-" + i, CommitHash = "c" + i, LineageId = lineage.Id, CreatedUtc = at.AddMinutes(-30), StartedUtc = at.AddMinutes(-20), CompletedUtc = at
                    }).ConfigureAwait(false);
                    await db.StageOutcomes.CreateAsync(Outcome(tenant, mission.Id, world.Builder.Id, world._Captain.Id, at)).ConfigureAwait(false);
                    StageOutcome review = Outcome(tenant, "msn_ins_review_" + mission.Id, world.Peer.Id, world._Captain.Id, at.AddMinutes(1));
                    review.ReviewedMissionId = mission.Id;
                    review.JudgeVerdict = i < 4 ? "Pass" : "NeedsRevision";
                    await db.StageOutcomes.CreateAsync(review).ConfigureAwait(false);
                }

                for (int i = 0; i < 3; i++)
                    await db.AttentionEvents.CreateAsync(new AttentionEvent { TenantId = tenant, UserId = world.Admin.UserId, EmployeeId = world.Builder.Id, ExecutiveId = world.Head.Id, ItemKind = AttentionItemKindEnum.Mission, ItemId = "item" + i, CountsAsAttention = true, CreatedUtc = noon.AddMinutes(i), OpenMs = 60000, Client = AttentionClientEnum.Dashboard }).ConfigureAwait(false);
                await db.TokenUsage.CreateAsync(new TokenUsageRecord { TenantId = tenant, Model = "test-model", Source = "mission", SourceId = "x", TotalTokens = 1200, EmployeeId = world.Builder.Id, ExecutiveId = world.Head.Id, CreatedUtc = noon }).ConfigureAwait(false);
                using ArmadaClient client = world.Client();
                InsightsRollupResult rolled = (await client.Insights.RollUpAsync(new InsightsRollupRequest { From = world.Day, To = world.Day }).ConfigureAwait(false))!;
                AssertEqual(1, rolled.Days);
                return world;
            }

            internal ArmadaClient Client()
            {
                return InsightsSuite.Client(_Fixture, Admin.BearerToken);
            }

            // What a mission of this employee holds while it runs.
            internal async Task<string> RunTokenAsync(Employee employee)
            {
                DatabaseDriver db = _Fixture.Server.Components.Database;
                Mission mission = await db.Missions.CreateAsync(new Mission("running", "d") { TenantId = Admin.TenantId, UserId = Admin.UserId, Status = MissionStatusEnum.InProgress, EmployeeId = employee.Id, CaptainId = _Captain.Id, LineageId = LineageId }).ConfigureAwait(false);
                LoggingModule quiet = new LoggingModule();
                quiet.Settings.EnableConsole = false;
                return (await new RunTokenService(db, quiet).MintForMissionAsync(mission, _Captain, TimeSpan.FromMinutes(10)).ConfigureAwait(false))!.Value;
            }

            private static async Task<Employee> HireAsync(HttpClient session, string name, string? manager)
            {
                using HttpResponseMessage response = await session.PostAsync("/api/v1/employees", JsonHelper.ToJsonContent(new { Name = name, ParentEmployeeId = manager, Duties = new[] { "Manage" } })).ConfigureAwait(false);
                AssertEqual(201, (int)response.StatusCode, await response.Content.ReadAsStringAsync().ConfigureAwait(false));
                return await JsonHelper.DeserializeAsync<Employee>(response).ConfigureAwait(false);
            }

            private static StageOutcome Outcome(string tenant, string missionId, string employeeId, string captainId, DateTime at)
            {
                return new StageOutcome { TenantId = tenant, MissionId = missionId, EmployeeId = employeeId, CaptainId = captainId, Duty = DutyEnum.Build, DurationMs = 60000, StartedUtc = at.AddMinutes(-10), EndedUtc = at, CreatedUtc = at };
            }
        }
    }
}
