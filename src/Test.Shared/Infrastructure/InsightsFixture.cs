namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Postgresql;
    using Armada.Core.Database.Postgresql.Implementations;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Database.Sqlite.Implementations;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Insights;

    /// <summary>
    /// An organization with ten days of work behind it, for the Insights suites. Every row is stamped in the past, so the
    /// numbers do not depend on the hour of the run.
    /// </summary>
    public sealed class InsightsFixture : IDisposable
    {
        /// <summary>Organization, services and database.</summary>
        public LineageFixture Org { get; private set; } = null!;

        /// <summary>Database.</summary>
        public DatabaseDriver Db => Org.Db;

        /// <summary>Time that the rollup sees.</summary>
        public DateTime Now { get; set; } = DateTime.UtcNow;

        /// <summary>The rollup job.</summary>
        public InsightsRollupService Rollup { get; private set; } = null!;

        /// <summary>Insights.</summary>
        public InsightsService Insights { get; private set; } = null!;

        /// <summary>An agent captain that every mission ran on.</summary>
        public Captain Captain { get; private set; } = null!;

        /// <summary>Vessel of the missions.</summary>
        public Vessel Vessel { get; private set; } = null!;

        /// <summary>Noon of yesterday, when the seeded work happened.</summary>
        public DateTime Noon { get; } = DateTime.UtcNow.Date.AddDays(-1).AddHours(12);

        private BlackBoxSqlDialect _Sql = null!;
        private int _Number = 0;

        /// <summary>
        /// Create the fixture. The tenant and its employees are forty days old.
        /// </summary>
        /// <returns>The fixture.</returns>
        public static async Task<InsightsFixture> CreateAsync()
        {
            InsightsFixture fx = new InsightsFixture { Org = await LineageFixture.CreateAsync().ConfigureAwait(false) };
            fx._Sql = fx.Db is PostgresqlDatabaseDriver postgresql ? new PostgresqlBlackBoxSqlDialect(postgresql) : new SqliteBlackBoxSqlDialect((SqliteDatabaseDriver)fx.Db);
            await fx.StampAsync("tenants", "created_utc", Constants.DefaultTenantId, fx.Noon.AddDays(-40)).ConfigureAwait(false);
            await fx.ExecuteAsync("UPDATE employees SET created_utc = @at", fx.Noon.AddDays(-40)).ConfigureAwait(false);
            fx.Captain = await fx.Db.Captains.CreateAsync(new Captain("insights-captain") { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false);
            fx.Vessel = await fx.Db.Vessels.CreateAsync(new Vessel("insights-vessel", "https://example.com/insights.git") { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false);
            fx.Rollup = new InsightsRollupService(fx.Db, fx.Org.Settings, fx.Org.Logging, new LineageRetrospectiveService(fx.Db, fx.Org.Logging, () => fx.Now), () => fx.Now);
            fx.Insights = new InsightsService(fx.Db, fx.Org.Settings, fx.Rollup, new AuthorityService(fx.Db));
            return fx;
        }

        /// <summary>
        /// The tenant.
        /// </summary>
        /// <returns>The tenant, as stored.</returns>
        public async Task<TenantMetadata> TenantAsync()
        {
            return (await Db.Tenants.ReadAsync(Constants.DefaultTenantId).ConfigureAwait(false))!;
        }

        /// <summary>
        /// Roll up the tenant.
        /// </summary>
        /// <returns>Days written.</returns>
        public async Task<int> RollAsync()
        {
            return await Rollup.RunTenantAsync(await TenantAsync().ConfigureAwait(false)).ConfigureAwait(false);
        }

        /// <summary>
        /// A finished mission with its first review.
        /// </summary>
        /// <param name="employee">Who did it, or null.</param>
        /// <param name="passed">Whether the first review passed; null for no review.</param>
        /// <param name="at">When it ended; null for noon of yesterday.</param>
        /// <param name="lineage">Lineage, or null.</param>
        /// <param name="revisionId">Revision, or null.</param>
        /// <param name="rounds">Rework rounds.</param>
        /// <returns>The mission.</returns>
        public async Task<Mission> WorkAsync(Employee? employee, bool? passed, DateTime? at = null, Lineage? lineage = null, string? revisionId = null, int rounds = 0)
        {
            DateTime when = (at ?? Noon).AddSeconds(++_Number);
            Mission mission = new Mission("work " + _Number, "do it")
            {
                TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, Status = MissionStatusEnum.Complete, EmployeeId = employee?.Id, RevisionId = revisionId, Duty = DutyEnum.Build,
                CaptainId = Captain.Id, VesselId = Vessel.Id, BranchName = "armada/" + _Number, CommitHash = "c" + _Number, LineageId = lineage?.Id, ReworkRound = rounds, CompletedUtc = when
            };
            await Db.Missions.CreateAsync(mission).ConfigureAwait(false);
            await StampAsync("missions", "created_utc", mission.Id, when.AddMinutes(-30)).ConfigureAwait(false);
            await StampAsync("missions", "completed_utc", mission.Id, when).ConfigureAwait(false);
            await ExecuteAsync("UPDATE missions SET trigger_kind = 'Person', executive_id = " + (employee == null ? "NULL" : "'" + RootOf(employee) + "'") + " WHERE id = @id", null, mission.Id).ConfigureAwait(false);
            await Db.StageOutcomes.CreateAsync(Outcome(mission, employee, when)).ConfigureAwait(false);
            if (passed.HasValue)
            {
                StageOutcome review = Outcome(mission, employee, when.AddMinutes(1));
                review.MissionId = "msn_review_" + _Number;
                review.EmployeeId = Org.Other.Id;
                review.ReviewedMissionId = mission.Id;
                review.JudgeVerdict = passed.Value ? "Pass" : "NeedsRevision";
                review.DurationMs = 1000;
                await Db.StageOutcomes.CreateAsync(review).ConfigureAwait(false);
            }

            return mission;
        }

        /// <summary>
        /// An act of a person.
        /// </summary>
        /// <param name="employee">Employee that caused it, or null.</param>
        /// <param name="kind">Kind of item.</param>
        /// <param name="counts">False for an approval a harness gave.</param>
        /// <param name="at">When; null for noon of yesterday.</param>
        /// <param name="openMs">Handling time, or null.</param>
        /// <param name="waitedMs">Waiting time, or null.</param>
        /// <returns>The event.</returns>
        public Task<AttentionEvent> ActAsync(Employee? employee, AttentionItemKindEnum kind = AttentionItemKindEnum.Mission, bool counts = true, DateTime? at = null, long? openMs = null, long? waitedMs = null)
        {
            return Db.AttentionEvents.CreateAsync(new AttentionEvent
            {
                TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, EmployeeId = employee?.Id, ExecutiveId = RootOf(employee), ItemKind = kind, ItemId = "item" + (++_Number), CountsAsAttention = counts,
                CreatedUtc = (at ?? Noon).AddSeconds(_Number), OpenMs = openMs, WaitedMs = waitedMs, Client = AttentionClientEnum.Dashboard
            });
        }

        /// <summary>
        /// Tokens that an employee used.
        /// </summary>
        /// <param name="employee">Employee, or null.</param>
        /// <param name="tokens">Tokens.</param>
        /// <param name="source">mission or turn.</param>
        /// <param name="loginId">Login, or null.</param>
        /// <param name="cost">Cost that the runtime reported in dollars, or null for no price.</param>
        /// <returns>The record.</returns>
        public async Task<TokenUsageRecord> SpendAsync(Employee? employee, long tokens, string source = "mission", string? loginId = null, double? cost = null)
        {
            TokenUsageRecord record = new TokenUsageRecord { TenantId = Constants.DefaultTenantId, Model = "test-model", Source = source, SourceId = "s" + (++_Number), TotalTokens = tokens, EmployeeId = employee?.Id, ExecutiveId = RootOf(employee), TriggerKind = WorkTriggerKindEnum.Person, LoginId = loginId, CreatedUtc = Noon.AddSeconds(_Number) };
            if (cost.HasValue)
            {
                record.ReportedCost = cost;
                record.CostCurrency = "USD";
            }

            return await Db.TokenUsage.CreateAsync(record).ConfigureAwait(false);
        }

        /// <summary>
        /// A finding that has been filed and perhaps answered.
        /// </summary>
        /// <param name="author">Reviewer.</param>
        /// <param name="addressee">Whose work it is about.</param>
        /// <param name="upheld">Whether it was upheld; null when it is open.</param>
        /// <returns>The finding.</returns>
        public async Task<Finding> FindAsync(Employee author, Employee addressee, bool? upheld)
        {
            Finding finding = new Finding
            {
                TenantId = Constants.DefaultTenantId, Scenario = "It breaks " + (++_Number), AuthorEmployeeId = author.Id, AddresseeEmployeeId = addressee.Id, VesselId = Vessel.Id, CreatedUtc = Noon.AddSeconds(_Number), LastUpdateUtc = Noon.AddSeconds(_Number),
                SourceKey = "key" + _Number
            };
            if (upheld.HasValue)
            {
                finding.State = FindingStateEnum.Closed;
                finding.Disposition = upheld.Value ? FindingDispositionEnum.Fixed : FindingDispositionEnum.Rejected;
                finding.Upheld = upheld;
                finding.DisposedUtc = finding.CreatedUtc.AddMinutes(10);
                finding.ClosedUtc = finding.DisposedUtc;
            }

            await Db.Findings.CreateAsync(finding, new FindingEvent { FindingId = finding.Id, TenantId = finding.TenantId, Act = FindingActEnum.Filed }).ConfigureAwait(false);
            return finding;
        }

        /// <summary>
        /// Write a time into a stored row.
        /// </summary>
        /// <param name="table">Table.</param>
        /// <param name="column">Column.</param>
        /// <param name="id">Row.</param>
        /// <param name="value">Time.</param>
        /// <returns>Task.</returns>
        public Task StampAsync(string table, string column, string id, DateTime value)
        {
            return ExecuteAsync("UPDATE " + table + " SET " + column + " = @at WHERE id = @id", value, id);
        }

        /// <summary>
        /// Run a statement that may take @at and @id.
        /// </summary>
        /// <param name="sql">Statement.</param>
        /// <param name="at">Time, or null.</param>
        /// <param name="id">Row, or null.</param>
        /// <returns>Task.</returns>
        public Task ExecuteAsync(string sql, DateTime? at = null, string? id = null)
        {
            return _Sql.WriteAsync((conn, tx) => _Sql.ExecuteAsync(conn, tx, sql, cmd =>
            {
                if (sql.Contains("@at", StringComparison.Ordinal)) _Sql.AddDate(cmd, "@at", at);
                if (sql.Contains("@id", StringComparison.Ordinal)) _Sql.Add(cmd, "@id", id);
            }, CancellationToken.None), CancellationToken.None);
        }

        /// <summary>
        /// Every row of a rollup table as text, in a stable order and without the time it was written.
        /// </summary>
        /// <param name="table">employee_daily_rollups or org_daily_rollups.</param>
        /// <returns>The rows.</returns>
        public Task<List<string>> RowsAsync(string table)
        {
            bool employees = table == EmployeeDailyRollupsSchema.Table;
            return _Sql.QueryAsync("SELECT day, " + (employees ? "employee_id, manager_chain" : "executive_id, time_zone") + ", measure, breakdown, amount FROM " + table + " ORDER BY 1, 2, 3, 4, 5, 6", null,
                reader => String.Join("|", Enumerable.Range(0, 6).Select(i => Convert.ToString(reader.GetValue(i), CultureInfo.InvariantCulture))), CancellationToken.None);
        }

        /// <summary>
        /// A person of the tenant who is no administrator.
        /// </summary>
        /// <param name="email">Address.</param>
        /// <returns>The caller.</returns>
        public async Task<AuthContext> PersonAsync(string email)
        {
            UserMaster user = await Db.Users.CreateAsync(new UserMaster(Constants.DefaultTenantId, email, "not-a-password") { IsAdmin = false, IsTenantAdmin = false }).ConfigureAwait(false);
            return new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = user.Id, AuthMethod = "Session", CredentialKind = CredentialKindEnum.Session };
        }

        /// <summary>
        /// The run of an employee.
        /// </summary>
        /// <param name="employee">Employee, or null for a run that has none.</param>
        /// <returns>The caller.</returns>
        public static AuthContext Run(Employee? employee)
        {
            return new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, IsTenantAdmin = true, AuthMethod = "Run", RunTokenId = "rtk_x", EmployeeId = employee?.Id };
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Org.Dispose();
        }

        private string? RootOf(Employee? employee)
        {
            return employee == null ? null : employee.Id == Org.Report.Id ? Org.Executive.Id : employee.Id;
        }

        private StageOutcome Outcome(Mission mission, Employee? employee, DateTime ended)
        {
            return new StageOutcome
            {
                TenantId = mission.TenantId, MissionId = mission.Id, VesselId = mission.VesselId, CaptainId = mission.CaptainId, EmployeeId = mission.EmployeeId, ExecutiveId = RootOf(employee), RevisionId = mission.RevisionId, Duty = mission.Duty, TriggerKind = WorkTriggerKindEnum.Person,
                StartedUtc = ended.AddSeconds(-60), EndedUtc = ended, DurationMs = 60000, CreatedUtc = ended, LastUpdateUtc = ended
            };
        }
    }
}
