namespace Test.Shared.Infrastructure
{
    using System;
    using System.Net;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Publishing;
    using Armada.Core.Services.Publishing.GitHub;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// A vessel on GitHub, with GitHub answered by a stub. Nothing here opens a connection.
    /// </summary>
    public sealed class PublishingFixture : IReleaseApprovalReader, IDisposable
    {
        private FleetActionRunner? _Runner = null;

        /// <summary>The commit that was approved.</summary>
        public const string Commit = "1111111111111111111111111111111111111111";

        /// <summary>Path of the repository on the stub.</summary>
        public const string Repo = "/repos/Acme/Widgets";

        /// <summary>A token that opens nothing.</summary>
        public const string Canary = "canary-github-token-opens-nothing";

        /// <summary>Employees and authorities.</summary>
        public AuthorityFixture Authority { get; private set; } = null!;

        /// <summary>GitHub.</summary>
        public StubHttpHandler GitHub { get; } = new StubHttpHandler();

        /// <summary>Settings.</summary>
        public ArmadaSettings Settings { get; } = new ArmadaSettings { GitHubToken = Canary };

        /// <summary>Quiet log.</summary>
        public LoggingModule Logging { get; } = LocalLogging.Create(true);

        /// <summary>Calls.</summary>
        public GitHubApi Api { get; private set; } = null!;

        /// <summary>Posts.</summary>
        public OutwardPostService Posts { get; private set; } = null!;

        /// <summary>Protection.</summary>
        public RemoteProtectionService Protection { get; private set; } = null!;

        /// <summary>Workflows.</summary>
        public WorkflowReleaseService Workflows { get; private set; } = null!;

        /// <summary>Audit.</summary>
        public ReleaseAuditService Audit { get; private set; } = null!;

        /// <summary>The vessel.</summary>
        public Vessel Vessel { get; private set; } = null!;

        /// <summary>What a person approved, or null.</summary>
        public ReleaseApprovalFacts? Approval { get; set; } = null;

        /// <summary>Database.</summary>
        public DatabaseDriver Db => Authority.Db;

        /// <summary>
        /// Create.
        /// </summary>
        /// <returns>The fixture.</returns>
        public static async Task<PublishingFixture> CreateAsync()
        {
            PublishingFixture fx = new PublishingFixture();
            fx.Logging.Settings.EnableConsole = false;
            fx.Authority = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
            fx.Api = new GitHubApi(fx.Settings, fx.GitHub);
            fx.Posts = new OutwardPostService(fx.Db, fx.Settings, fx.Logging, fx.Authority.Authority, fx.Api);
            fx.Protection = new RemoteProtectionService(fx.Api, fx.Db);
            fx._Runner = new FleetActionRunner(fx.Db, fx.Settings, fx.Logging, new StubFleetActionMissionDispatcher(), new LocalHostCommandExecutor(), null);
            FleetActionService actions = new FleetActionService(fx.Db, fx.Settings, fx._Runner, new FleetActionSeedService(fx.Db, fx.Logging), fx.Logging);
            PropagationService updates = new PropagationService(fx.Db, fx.Settings, fx.Logging, new LineageContext(fx.Db, fx.Settings, fx.Logging), new FleetDependencyService(fx.Db, new StubManifestReader(), fx.Logging), actions);
            fx.Workflows = new WorkflowReleaseService(fx.Db, fx.Logging, fx.Api, fx.Protection, updates) { Approvals = fx };
            fx.Audit = new ReleaseAuditService(fx.Db, fx.Logging) { Approvals = fx };
            fx.Vessel = await fx.Db.Vessels.CreateAsync(new Vessel("widgets", "https://github.com/Acme/Widgets.git") { TenantId = EmployeeFixture.TenantA, DefaultBranch = "main" }).ConfigureAwait(false);
            return fx;
        }

        /// <summary>
        /// Answer for an issue, or a pull request, and for comments on it.
        /// </summary>
        /// <param name="number">Number.</param>
        /// <param name="pull">Whether it is a pull request.</param>
        public void Issue(int number, bool pull = false)
        {
            GitHub.Json("GET", Repo + "/issues/" + number, pull ? "{\"number\":" + number + ",\"pull_request\":{\"url\":\"x\"}}" : "{\"number\":" + number + "}");
            GitHub.Json("POST", Repo + "/issues/" + number + "/comments", "{\"id\":9,\"html_url\":\"https://github.example/acme/widgets/issues/" + number + "#c9\"}", HttpStatusCode.Created);
        }

        /// <summary>
        /// Answer with a protected, or an open, branch and tags.
        /// </summary>
        /// <param name="sha">Commit at the head of the branch.</param>
        /// <param name="branchRules">Rules of the branch.</param>
        /// <param name="tagRules">Rules of the tag ruleset, or null for no ruleset.</param>
        /// <param name="exclude">Tags the ruleset leaves out.</param>
        public void Remote(string sha, string branchRules, string? tagRules, string exclude = "")
        {
            GitHub.Json("GET", Repo + "/branches/main", "{\"name\":\"main\",\"protected\":false,\"commit\":{\"sha\":\"" + sha + "\"}}");
            GitHub.Json("GET", Repo + "/rules/branches/main", branchRules);
            GitHub.Json("GET", Repo + "/rulesets", tagRules == null ? "[]" : "[{\"id\":7,\"name\":\"releases\",\"target\":\"tag\",\"enforcement\":\"active\"}]");
            GitHub.Json("GET", Repo + "/rulesets/7", "{\"id\":7,\"name\":\"releases\",\"target\":\"tag\",\"enforcement\":\"active\",\"conditions\":{\"ref_name\":{\"include\":[\"refs/tags/v*\"],\"exclude\":[" + exclude + "]}},\"rules\":" + (tagRules ?? "[]") + "}");
        }

        /// <summary>
        /// A draft release of the vessel, with the approval of a person.
        /// </summary>
        /// <param name="publisher">Who publishes.</param>
        /// <returns>The release.</returns>
        public async Task<Release> ReleaseAsync(ReleasePublisherEnum publisher)
        {
            Vessel.ReleasePublisher = publisher;
            Vessel.ReleaseWorkflow = "release.yml";
            await Db.Vessels.UpdateAsync(Vessel).ConfigureAwait(false);
            Release release = await Db.Releases.CreateAsync(new Release { TenantId = EmployeeFixture.TenantA, UserId = Authority.Admin.UserId, VesselId = Vessel.Id, Title = "Widgets 2.0.0", Version = "2.0.0", Status = ReleaseStatusEnum.Draft }).ConfigureAwait(false);
            Approval = new ReleaseApprovalFacts { Id = "rla_test", TenantId = EmployeeFixture.TenantA, VesselId = Vessel.Id, Version = "2.0.0", Commit = Commit, ApprovedByUserId = Authority.Admin.UserId, ApprovedByName = "Ada" };
            return release;
        }

        /// <inheritdoc />
        public Task<ReleaseApprovalFacts?> FindAsync(string tenantId, string releaseId, CancellationToken token = default)
        {
            return Task.FromResult(Approval);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _Runner?.Dispose();
            Workflows.Dispose();
            Posts.Dispose();
            Api.Dispose();
            GitHub.Dispose();
            Authority.Dispose();
        }
    }
}
