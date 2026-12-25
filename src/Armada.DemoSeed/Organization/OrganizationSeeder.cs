namespace Armada.DemoSeed.Organization
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Organization;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Makes the reference organization VP of Product (examples/organizations/vp-of-product) as a person would: the fleet and
    /// its repositories, the captains, the login of the reviewer, the skills, and then the manifest with its authority.
    /// </summary>
    public sealed class OrganizationSeeder
    {
        private static readonly string[] _Skills = { "Code style", "Testing standard", "Documentation standard" };

        private readonly DatabaseDriver _Db;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly DemoPeople _People;
        private readonly DemoCaptainsEnum _Work;
        private readonly string _DataDirectory;
        private readonly DateTime _Started;

        /// <summary>
        /// Create the seeder.
        /// </summary>
        /// <param name="db">Database.</param>
        /// <param name="settings">Settings of the Admiral.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="people">People.</param>
        /// <param name="work">Who does new work.</param>
        /// <param name="dataDirectory">Data directory, as this process sees it.</param>
        /// <param name="started">When the organization began.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public OrganizationSeeder(DatabaseDriver db, ArmadaSettings settings, LoggingModule logging, DemoPeople people, DemoCaptainsEnum work, string dataDirectory, DateTime started)
        {
            _Db = db ?? throw new ArgumentNullException(nameof(db));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _People = people ?? throw new ArgumentNullException(nameof(people));
            _DataDirectory = dataDirectory ?? throw new ArgumentNullException(nameof(dataDirectory));
            _Work = work;
            _Started = started;
        }

        /// <summary>
        /// Make the organization.
        /// </summary>
        /// <returns>Task.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the manifest is not applied whole.</exception>
        public async Task SeedAsync()
        {
            EmployeeService employees = new EmployeeService(_Db, new OrganizationTreeService(_Db));
            await new PromptTemplateService(_Db, _Logging).SeedDefaultsAsync().ConfigureAwait(false);
            await new PipelineSeedService(_Db, _Logging).SeedAsync().ConfigureAwait(false);
            await new EmployeeSeedService(_Db, employees, _Logging).SeedAsync().ConfigureAwait(false);

            await SeedVesselsAsync().ConfigureAwait(false);
            await SeedCaptainsAsync().ConfigureAwait(false);
            foreach (string name in _Skills)
                await _Db.Skills.CreateAsync(new Skill { TenantId = Constants.DefaultTenantId, UserId = _People.AdministratorId, Name = name, Category = "Standards", Description = "The " + name.ToLowerInvariant() + " of the fleet Product.", Content = SkillText(name) }).ConfigureAwait(false);
            await ApplyAsync(employees).ConfigureAwait(false);

            // Six weeks into it, somebody gave the Local Engineer less time.
            Employee local = await _Db.Employees.ReadByNameAsync(Constants.DefaultTenantId, "Local Engineer").ConfigureAwait(false) ?? throw new InvalidOperationException("The organization has no Local Engineer.");
            await employees.UpdateAsync(_People.Administrator(), local.Id, new EmployeeUpdateRequest { StageBudgetMinutes = 25, StageBudgetMinutesPresent = true }, new EmployeeChangeNote { Reason = "Tasks that take longer come back from the Judge. It gets smaller ones." }).ConfigureAwait(false);
        }

        private async Task SeedVesselsAsync()
        {
            Fleet fleet = new Fleet("Product") { TenantId = Constants.DefaultTenantId, UserId = _People.OwnerId, Description = "The shop: what customers see, the API behind it and its help" };
            fleet = await _Db.Fleets.CreateAsync(fleet).ConfigureAwait(false);
            foreach (KeyValuePair<string, Dictionary<string, string>> repository in DemoRepositories.All)
            {
                Vessel vessel = new Vessel(repository.Key, "https://github.com/example/" + repository.Key + ".git")
                {
                    TenantId = Constants.DefaultTenantId, UserId = _People.OwnerId, FleetId = fleet.Id, DefaultBranch = "main", LandingMode = LandingModeEnum.LocalMerge,
                    ProjectContext = DemoRepositories.Context(repository.Key),
                    // A branch of the history waits in the merge queue of the offline Harbor on storefront and design-kit, and an
                    // unlanded mission holds a voyage slot. Three slots leave room for the work that the tour starts there.
                    MaxParallelVoyages = 3
                };
                if (_Work != DemoCaptainsEnum.None)
                {
                    DemoRepository made = DemoRepository.Create(Path.Combine(_DataDirectory, "git"), repository.Key, repository.Value, _Started);
                    if (repository.Key == "design-kit")
                    {
                        // Work that was never released, so that there is a next version.
                        made.Change("src/button.css", ".button { border-radius: 6px; padding: 8px 14px; }\n.button.wide { width: 100%; }\n", "feat: a button can be as wide as its place", DateTime.UtcNow.AddDays(-3), "v2.3.0");
                        made.Change("src/focus.css", ":focus-visible { outline: 3px solid #2f5d50; }\n", "fix: the focus ring is easy to see", DateTime.UtcNow.AddDays(-1));
                    }

                    vessel.RepoUrl = made.Remote;
                    vessel.WorkingDirectory = made.Checkout;
                }

                await _Db.Vessels.CreateAsync(vessel).ConfigureAwait(false);
            }
        }

        // The login is the host's own, so the seeder names no account directory and stores no credential.
        private async Task SeedCaptainsAsync()
        {
            RuntimeLogin login = new RuntimeLogin
            {
                TenantId = Constants.DefaultTenantId, UserId = _People.OwnerId, Name = "reviews", Runtime = AgentRuntimeEnum.ClaudeCode, Mode = RuntimeLoginModeEnum.HostDefault, HostPlatform = HostPlatformEnum.MacOs,
                Status = RuntimeLoginStatusEnum.SignedIn, LastVerifiedUtc = DateTime.UtcNow.AddMinutes(-25), Notes = "The reviewer's login, so that judging does not use up the allowance of the ones who build."
            };
            if (_Work != DemoCaptainsEnum.Real) login.AccountEmail = "reviews@example.com";
            login = await _Db.RuntimeLogins.CreateAsync(login).ConfigureAwait(false);

            await CaptainAsync("claude-1", AgentRuntimeEnum.ClaudeCode, "claude-opus-5-5", CaptainTierEnum.Premium).ConfigureAwait(false);
            await CaptainAsync("claude-2", AgentRuntimeEnum.ClaudeCode, "claude-sonnet-5-5", CaptainTierEnum.Standard).ConfigureAwait(false);
            await CaptainAsync("judge-1", AgentRuntimeEnum.ClaudeCode, "claude-opus-5-5", CaptainTierEnum.Premium, login.Id).ConfigureAwait(false);
            await CaptainAsync("codex-1", AgentRuntimeEnum.Codex, "gpt-6.1", CaptainTierEnum.Premium).ConfigureAwait(false);
            await CaptainAsync("local-1", AgentRuntimeEnum.Mux, "qwen3.8-coder", CaptainTierEnum.Economy).ConfigureAwait(false);
            await CaptainAsync("agy-1", AgentRuntimeEnum.Antigravity, "gemini-4-neon-high", CaptainTierEnum.Standard).ConfigureAwait(false);
        }

        private async Task CaptainAsync(string name, AgentRuntimeEnum runtime, string model, CaptainTierEnum tier, string? loginId = null)
        {
            Captain captain = new Captain(name, runtime)
            {
                // A real CLI decides its own model.
                TenantId = Constants.DefaultTenantId, UserId = _People.OwnerId, Model = _Work == DemoCaptainsEnum.Real ? null : model, Tier = tier, LoginId = loginId, State = CaptainStateEnum.Idle, LastHeartbeatUtc = DateTime.UtcNow.AddMinutes(-2)
            };
            if (runtime == AgentRuntimeEnum.Mux) captain.RuntimeOptionsJson = "{\"endpoint\":\"local\"}";
            // The stand-ins work in folders of their own and need no permission of a harness.
            await _Db.Captains.CreateAsync(captain).ConfigureAwait(false);
        }

        private async Task ApplyAsync(EmployeeService employees)
        {
            AuthorityService authority = new AuthorityService(_Db);
            OrganizationManifestService manifests = new OrganizationManifestService(_Db, employees, new AuthorityGrantService(_Db, authority), authority)
            {
                StandingOrders = new StandingOrderService(_Db, _Settings, _Logging, new SeededWakes())
            };
            AuthContext person = _People.Administrator();
            using Stream file = typeof(OrganizationSeeder).Assembly.GetManifestResourceStream("vp-of-product.yaml") ?? throw new InvalidOperationException("The manifest is missing from this build.");
            using StreamReader reader = new StreamReader(file);
            ManifestApply apply = await manifests.ApplyAsync(person, new ManifestApplyRequest { Manifest = await reader.ReadToEndAsync().ConfigureAwait(false), GrantAuthority = true, Reason = "Try the VP of Product organization." }).ConfigureAwait(false);
            if (apply.Status != ManifestApplyStatusEnum.Applied)
                throw new InvalidOperationException("The manifest was not applied: " + String.Join(" | ", apply.Steps.Where(s => s.Outcome != ManifestStepOutcomeEnum.Applied).Select(s => s.Kind + " " + s.EmployeeName + ": " + s.Message)));
        }

        private static string SkillText(string name)
        {
            return name switch
            {
                "Code style" => "# Code style\n\n- Names say what a thing is. No abbreviations.\n- One function does one thing and fits on a screen.\n- Comments say why, never what.\n- No new dependency without a reason in the pull request.\n",
                "Testing standard" => "# Testing standard\n\n- Every change of behavior has a test that fails without it.\n- Test what a customer sees before what a class does.\n- A test never waits for time to pass.\n",
                _ => "# Documentation standard\n\n- Change the page a reader would open, do not add another one beside it.\n- Short sentences, plain words, one command that works.\n- Say what the reader sees when it went well.\n"
            };
        }
    }
}
