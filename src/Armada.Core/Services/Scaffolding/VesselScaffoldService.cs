namespace Armada.Core.Services.Scaffolding
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// New repositories (AG-6.16). The repository is scaffolded in a directory on the Admiral, from a template directory or
    /// from nothing, optionally by a mission. The Admiral then creates the remote under the account and with the visibility
    /// asked for, using its own credential so that no token reaches a captain, pushes the first commit, and registers the
    /// result as a vessel. An employee needs CreateVessel for the account and the visibility (a public repository needs an
    /// item that names Public) and Dispatch to the fleet; without them the same request becomes a proposal for a person.
    /// </summary>
    public sealed class VesselScaffoldService
    {
        #region Public-Members

        /// <summary>
        /// The MCP tool, which is also the tool a proposal names.
        /// </summary>
        public const string Tool = "scaffold_vessel";

        /// <summary>
        /// Conversations, where a proposal is shown in the asking run's conversation. Null stores it alone.
        /// </summary>
        public ConversationService? Conversations { get; set; } = null;

        /// <summary>
        /// Dispatches the mission that writes a repository before it is pushed. Null scaffolds only from a template or from
        /// nothing, and refuses instructions.
        /// </summary>
        public IScaffoldMissions? Missions { get; set; } = null;

        /// <summary>
        /// The host repositories are created on. Null chooses from the settings: the local repository root when one is set,
        /// otherwise GitHub with the Admiral's token.
        /// </summary>
        public IRepositoryHost? Host { get; set; } = null;

        /// <summary>
        /// Called with every vessel a scaffold registered, or null.
        /// </summary>
        public Action<Vessel>? OnRegistered { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[VesselScaffoldService] ";
        private const int MaxPerSweep = 50;
        private static readonly TimeSpan SweepGrace = TimeSpan.FromMinutes(1);
        private static readonly Regex _RepositoryName = new Regex("^[A-Za-z0-9._-]{1,100}$", RegexOptions.CultureInvariant);
        private static readonly Regex _AccountName = new Regex("^[A-Za-z0-9](?:[A-Za-z0-9-]{0,38})$", RegexOptions.CultureInvariant);
        private static readonly Regex _BranchName = new Regex("^[A-Za-z0-9][A-Za-z0-9._/-]{0,99}$", RegexOptions.CultureInvariant);
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Converters = { new JsonStringEnumConverter() } };
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly AuthorityService _Authority;
        private readonly IVesselService _Vessels;
        private readonly IHostCommandExecutor _Commands;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings: the data directory, templates, the local repository root and the GitHub token.</param>
        /// <param name="authority">Authority, which decides an employee's request.</param>
        /// <param name="vessels">Registers the vessel.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="commands">Runs git, or null for local processes.</param>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
        public VesselScaffoldService(DatabaseDriver database, ArmadaSettings settings, AuthorityService authority, IVesselService vessels, LoggingModule logging, IHostCommandExecutor? commands = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Authority = authority ?? throw new ArgumentNullException(nameof(authority));
            _Vessels = vessels ?? throw new ArgumentNullException(nameof(vessels));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Commands = commands ?? new LocalHostCommandExecutor();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// What scaffolding would do, without doing it.
        /// </summary>
        /// <param name="caller">A person, or an employee's run.</param>
        /// <param name="request">The repository.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preview.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<VesselScaffoldPreview> PreviewAsync(AuthContext caller, VesselScaffoldRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            ScaffoldPlan plan = await PlanAsync(caller, request, token).ConfigureAwait(false);
            return new VesselScaffoldPreview
            {
                Outcome = plan.Outcome, Request = plan.Request, Host = plan.Host?.Name, RemoteUrl = plan.RemoteUrl, AuthorityItemId = plan.ItemId, Decision = plan.Decision,
                Problems = plan.Problems, Message = MessageOf(plan)
            };
        }

        /// <summary>
        /// Scaffold the repository: register it now, start the mission that writes it, file a proposal, or refuse.
        /// </summary>
        /// <param name="caller">A person, or an employee's run.</param>
        /// <param name="request">The repository.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What happened.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<VesselScaffoldResult> ScaffoldAsync(AuthContext caller, VesselScaffoldRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            ScaffoldPlan plan = await PlanAsync(caller, request, token).ConfigureAwait(false);
            VesselScaffoldResult result = new VesselScaffoldResult { Outcome = plan.Outcome, Decision = plan.Decision, Problems = plan.Problems, Message = MessageOf(plan) };
            if (plan.Outcome == VesselScaffoldOutcomeEnum.Refused)
            {
                ScaffoldTelemetry.Count(plan.Outcome);
                return result;
            }

            if (plan.Outcome == VesselScaffoldOutcomeEnum.Proposed)
            {
                Proposal proposal = await ProposeAsync(caller, plan, token).ConfigureAwait(false);
                AgentActScope.Proposed(proposal.Id);
                ScaffoldTelemetry.Count(plan.Outcome);
                result.ProposalId = proposal.Id;
                result.Message = MessageOf(plan) + " Filed as proposal " + proposal.Id + ".";
                return result;
            }

            if (plan.ItemId != null) AgentActScope.Allowed(plan.ItemId);
            VesselScaffold scaffold = new VesselScaffold
            {
                TenantId = TenantOf(caller), UserId = caller.UserId, EmployeeId = String.IsNullOrEmpty(caller.EmployeeId) ? null : caller.EmployeeId, LineageId = caller.LineageId,
                Name = plan.Request.Name, Account = plan.Request.Account, Visibility = plan.Request.Visibility, FleetId = plan.Request.FleetId, Template = plan.Request.Template,
                Description = plan.Request.Description, Instructions = plan.Request.Instructions, DefaultBranch = plan.Request.DefaultBranch!, AuthorityItemId = plan.ItemId,
                State = VesselScaffoldStateEnum.Scaffolding
            };
            scaffold.Directory = Path.Combine(_Settings.DataDirectory, "scaffolds", scaffold.Id);
            await _Database.VesselScaffolds.CreateAsync(scaffold, token).ConfigureAwait(false);
            try
            {
                Seed(scaffold.Directory, plan.TemplatePath, scaffold);
                if (plan.Outcome == VesselScaffoldOutcomeEnum.Scaffolding)
                {
                    // The dispatcher names the mission before it starts it. Written again here only when it did not.
                    string missionId = await Missions!.DispatchAsync(caller, scaffold, token).ConfigureAwait(false);
                    if (!String.Equals(scaffold.MissionId, missionId, StringComparison.Ordinal))
                    {
                        scaffold.MissionId = missionId;
                        await _Database.VesselScaffolds.UpdateAsync(scaffold, token).ConfigureAwait(false);
                    }

                    _Logging.Info(_Header + scaffold.Id + " waits for mission " + scaffold.MissionId + " to write " + scaffold.Account + "/" + scaffold.Name);
                    ScaffoldTelemetry.Count(plan.Outcome);
                    result.Scaffold = scaffold;
                    return result;
                }
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                await FailAsync(scaffold, "The repository could not be scaffolded: " + ex.Message, token).ConfigureAwait(false);
                result.Outcome = VesselScaffoldOutcomeEnum.Refused;
                result.Scaffold = scaffold;
                result.Message = scaffold.ErrorText!;
                ScaffoldTelemetry.Count(result.Outcome);
                return result;
            }

            Vessel? vessel = await PublishAsync(scaffold, plan.Host!, scaffold.Directory, token).ConfigureAwait(false);
            result.Scaffold = scaffold;
            result.Vessel = vessel;
            result.Outcome = vessel != null ? VesselScaffoldOutcomeEnum.Registered : VesselScaffoldOutcomeEnum.Refused;
            result.Message = vessel != null ? "Created " + scaffold.RemoteUrl + " and registered it as vessel " + vessel.Id + "." : scaffold.ErrorText ?? "The repository could not be created.";
            ScaffoldTelemetry.Count(result.Outcome);
            return result;
        }

        /// <summary>
        /// Finish every scaffold whose mission ended while nobody heard of it, such as across an Admiral restart.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task SweepAsync(CancellationToken token = default)
        {
            foreach (string missionId in await _Database.VesselScaffolds.EnumerateWaitingMissionsAsync(DateTime.UtcNow - SweepGrace, MaxPerSweep, token).ConfigureAwait(false))
            {
                try
                {
                    await OnMissionEndedAsync(missionId, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _Logging.Warn(_Header + "finishing the scaffold of mission " + missionId + " failed: " + ex.Message);
                }
            }
        }

        /// <summary>
        /// Finish the scaffold a mission wrote, when the mission ends: push and register it when it completed, or fail it.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The vessel when one was registered, otherwise null.</returns>
        public async Task<Vessel?> OnMissionEndedAsync(string? missionId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) return null;
            VesselScaffold? scaffold = await _Database.VesselScaffolds.ReadByMissionAsync(missionId, token).ConfigureAwait(false);
            if (scaffold == null || scaffold.State != VesselScaffoldStateEnum.Scaffolding) return null;
            Mission? mission = await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            if (mission == null)
            {
                await FailAsync(scaffold, "The scaffolding mission is gone.", token).ConfigureAwait(false);
                return null;
            }

            if (!MissionStateMachine.IsTerminal(mission.Status)) return null;
            if (mission.Status != MissionStatusEnum.Complete)
            {
                await FailAsync(scaffold, "The scaffolding mission ended " + mission.Status + ", so nothing was created.", token).ConfigureAwait(false);
                return null;
            }

            IRepositoryHost? host = ResolveHost();
            if (host == null)
            {
                await FailAsync(scaffold, NoHostText, token).ConfigureAwait(false);
                return null;
            }

            string directory;
            try
            {
                directory = (Missions == null ? null : await Missions.ResultDirectoryAsync(scaffold, mission, token).ConfigureAwait(false)) ?? scaffold.Directory!;
            }
            catch (InvalidOperationException ex)
            {
                await FailAsync(scaffold, ex.Message, token).ConfigureAwait(false);
                return null;
            }

            return await PublishAsync(scaffold, host, directory, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private async Task<ScaffoldPlan> PlanAsync(AuthContext caller, VesselScaffoldRequest asked, CancellationToken token)
        {
            ScaffoldPlan plan = new ScaffoldPlan();
            VesselScaffoldRequest request = plan.Request;
            request.Name = (asked.Name ?? String.Empty).Trim();
            request.Account = (asked.Account ?? String.Empty).Trim();
            request.Visibility = asked.Visibility;
            request.FleetId = (asked.FleetId ?? String.Empty).Trim();
            request.Template = String.IsNullOrWhiteSpace(asked.Template) ? null : asked.Template.Trim();
            request.Description = String.IsNullOrWhiteSpace(asked.Description) ? null : asked.Description.Trim();
            request.Instructions = String.IsNullOrWhiteSpace(asked.Instructions) ? null : asked.Instructions.Trim();
            request.DefaultBranch = String.IsNullOrWhiteSpace(asked.DefaultBranch) ? "main" : asked.DefaultBranch.Trim();
            string tenantId = TenantOf(caller);
            bool byEmployee = !String.IsNullOrEmpty(caller.EmployeeId);

            if (!_RepositoryName.IsMatch(request.Name) || request.Name == "." || request.Name == ".." || request.Name.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
                plan.Problems.Add("name must be 1 to 100 letters, digits, dots, dashes or underscores, and must not end in .git.");
            if (!_AccountName.IsMatch(request.Account)) plan.Problems.Add("account must be the user or organization that owns the repository: letters, digits and dashes.");
            if (!Enum.IsDefined(request.Visibility)) plan.Problems.Add("visibility must be one of " + String.Join(", ", Enum.GetNames<RepositoryVisibilityEnum>()) + ".");
            if (!_BranchName.IsMatch(request.DefaultBranch) || request.DefaultBranch.Contains("..", StringComparison.Ordinal) || request.DefaultBranch.EndsWith("/", StringComparison.Ordinal))
                plan.Problems.Add("defaultBranch is not a valid branch name.");
            if (String.IsNullOrEmpty(request.FleetId)) plan.Problems.Add("fleetId is required: the fleet the new vessel joins.");
            else if (await _Database.Fleets.ReadAsync(tenantId, request.FleetId, token).ConfigureAwait(false) == null) plan.Problems.Add("Fleet not found: " + request.FleetId + ".");

            if (request.Template != null) plan.TemplatePath = FindTemplate(request.Template, plan.Problems);
            if (request.Instructions != null && Missions == null)
                plan.Problems.Add("This Admiral cannot run a scaffolding mission: it is hosted, so missions run on Harbors and their files stay there. Leave instructions out to start from the template or from nothing.");
            if (request.Name.Length > 0 && await _Database.Vessels.ReadByNameAsync(tenantId, request.Name, token).ConfigureAwait(false) != null)
                plan.Problems.Add("A vessel named " + request.Name + " exists already.");

            plan.Host = ResolveHost();
            if (plan.Host == null) plan.Problems.Add(NoHostText);
            else if (plan.Problems.Count == 0) plan.RemoteUrl = plan.Host.RemoteOf(request.Account, request.Name);

            if (!byEmployee && !caller.IsAdmin && !caller.IsTenantAdmin) plan.Problems.Add("Creating a repository needs a tenant admin.");
            if (plan.Problems.Count > 0)
            {
                plan.Outcome = VesselScaffoldOutcomeEnum.Refused;
                return plan;
            }

            plan.Outcome = request.Instructions != null ? VesselScaffoldOutcomeEnum.Scaffolding : VesselScaffoldOutcomeEnum.Registered;
            if (!byEmployee)
            {
                await RefuseExistingAsync(plan, token).ConfigureAwait(false);
                return plan;
            }

            AuthorityDecision decision = await _Authority.EvaluateAsync(caller, AuthorityAct.ForTool(Tool, ArgumentsOf(request)), token).ConfigureAwait(false);
            plan.Decision = decision;
            if (!decision.IsAllowed && decision.Outcome != AuthorityOutcomeEnum.NeedsApproval)
            {
                plan.Problems.Add(decision.Message);
                plan.Outcome = VesselScaffoldOutcomeEnum.Refused;
                return plan;
            }

            if (!decision.IsAllowed) plan.Reasons.Add(decision.Message);
            else plan.ItemId = decision.ItemIds.FirstOrDefault();

            // The new vessel joins a fleet the employee may dispatch to, or a person decides where it goes.
            AuthorityActor actor = await _Authority.ReadActorAsync(caller, null, token).ConfigureAwait(false);
            AuthorityDemand fleet = new AuthorityDemand(AuthorityKindEnum.Dispatch) { AddsWork = false }
                .With(AuthorityScopeKindEnum.Fleet, request.FleetId).With(AuthorityScopeKindEnum.WorkspaceKind, WorkspaceKindEnum.Dock.ToString());
            if (!await _Authority.HoldsAsync(caller, actor, new List<AuthorityDemand> { fleet }, token).ConfigureAwait(false))
                plan.Reasons.Add("Your Dispatch authority does not reach fleet " + request.FleetId + ", so a person decides whether the vessel joins it.");
            if (plan.Reasons.Count > 0)
            {
                plan.Outcome = VesselScaffoldOutcomeEnum.Proposed;
                plan.ItemId = null;
                return plan;
            }

            await RefuseExistingAsync(plan, token).ConfigureAwait(false);
            return plan;
        }

        // The host is asked with the Admiral's credential, so only for a caller who may create the repository: anyone else would
        // learn which private repositories exist.
        private async Task RefuseExistingAsync(ScaffoldPlan plan, CancellationToken token)
        {
            try
            {
                if (!await plan.Host!.ExistsAsync(plan.Request.Account, plan.Request.Name, token).ConfigureAwait(false)) return;
                plan.Problems.Add("The repository " + plan.Request.Account + "/" + plan.Request.Name + " exists already on " + plan.Host.Name + ".");
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                plan.Problems.Add(ex.Message);
            }

            plan.Outcome = VesselScaffoldOutcomeEnum.Refused;
        }

        private string? FindTemplate(string name, List<string> problems)
        {
            string? root = _Settings.Scaffolding.TemplateDirectory;
            if (String.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
            {
                problems.Add("This Admiral offers no templates (Scaffolding.TemplateDirectory is not set). Leave template out to start from nothing.");
                return null;
            }

            List<string> offered = Directory.GetDirectories(root).Select(d => Path.GetFileName(d)).Where(n => !n.StartsWith(".", StringComparison.Ordinal)).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
            string? match = offered.FirstOrDefault(n => String.Equals(n, name, StringComparison.OrdinalIgnoreCase));
            if (match == null || !_RepositoryName.IsMatch(name))
            {
                problems.Add("No template is named " + name + ". " + (offered.Count == 0 ? "The template directory is empty." : "The templates are " + String.Join(", ", offered) + "."));
                return null;
            }

            return Path.Combine(root, match);
        }

        private IRepositoryHost? ResolveHost()
        {
            if (Host != null) return Host;
            if (!String.IsNullOrWhiteSpace(_Settings.Scaffolding.LocalRepositoryRoot)) return new LocalRepositoryHost(_Settings.Scaffolding.LocalRepositoryRoot, _Commands);
            string? token = _Settings.ResolveGitHubToken();
            return String.IsNullOrWhiteSpace(token) ? null : new GitHubRepositoryHost(token);
        }

        private const string NoHostText = "This Admiral has nowhere to create a repository: set its GitHub token, or Scaffolding.LocalRepositoryRoot for bare repositories on the Admiral.";

        private static void Seed(string directory, string? templatePath, VesselScaffold scaffold)
        {
            Directory.CreateDirectory(directory);
            if (templatePath != null) Copy(templatePath, directory);
            if (Directory.EnumerateFileSystemEntries(directory).Any()) return;
            File.WriteAllText(Path.Combine(directory, "README.md"), "# " + scaffold.Name + "\n" + (scaffold.Description == null ? "" : "\n" + scaffold.Description + "\n"));
        }

        // Copies files and links without any .git, so that no hook or git setting in the source runs here. A link stays a link:
        // following it would publish whatever it points at on the Admiral.
        private static void Copy(string from, string to)
        {
            foreach (FileSystemInfo entry in new DirectoryInfo(from).EnumerateFileSystemInfos())
            {
                if (String.Equals(entry.Name, ".git", StringComparison.OrdinalIgnoreCase)) continue;
                string target = Path.Combine(to, entry.Name);
                if (entry.LinkTarget != null)
                {
                    File.CreateSymbolicLink(target, entry.LinkTarget);
                }
                else if (entry is DirectoryInfo)
                {
                    Directory.CreateDirectory(target);
                    Copy(entry.FullName, target);
                }
                else
                {
                    File.Copy(entry.FullName, target, true);
                }
            }
        }

        private async Task<Vessel?> PublishAsync(VesselScaffold scaffold, IRepositoryHost host, string directory, CancellationToken token)
        {
            // Two changes of one mission can arrive together; the one that claims the scaffold publishes it.
            if (!await _Database.VesselScaffolds.TryStartPublishingAsync(scaffold.Id, token).ConfigureAwait(false)) return null;
            scaffold.State = VesselScaffoldStateEnum.Publishing;
            string? clean = scaffold.MissionId == null ? null : scaffold.Directory + "-publish";
            string step = "commit the first version";
            try
            {
                if (clean != null)
                {
                    // A captain wrote this directory. Git runs with the Admiral's credential only in a copy without the captain's .git.
                    Directory.CreateDirectory(clean);
                    Copy(directory, clean);
                    directory = clean;
                }

                await GitAsync(directory, null, token, "init", "--quiet").ConfigureAwait(false);
                await GitAsync(directory, null, token, "symbolic-ref", "HEAD", "refs/heads/" + scaffold.DefaultBranch).ConfigureAwait(false);
                await GitAsync(directory, null, token, "add", "-A").ConfigureAwait(false);
                await GitAsync(directory, null, token, "-c", "user.name=Armada", "-c", "user.email=armada@localhost", "-c", "commit.gpgsign=false", "commit", "--quiet", "--allow-empty", "-m", "Initial commit").ConfigureAwait(false);

                step = "create the repository on " + host.Name;
                RepositoryHostRepository created = await host.CreateAsync(scaffold.Account, scaffold.Name, scaffold.Visibility, scaffold.Description, token).ConfigureAwait(false);
                scaffold.RemoteUrl = created.RemoteUrl;
                scaffold.WebUrl = created.WebUrl;
                await _Database.VesselScaffolds.UpdateAsync(scaffold, token).ConfigureAwait(false);

                step = "push the first commit to " + created.RemoteUrl;
                await GitAsync(directory, host.PushEnvironment(), token, "push", "--quiet", created.RemoteUrl, "HEAD:refs/heads/" + scaffold.DefaultBranch).ConfigureAwait(false);

                step = "register the vessel";
                Vessel vessel = new Vessel
                {
                    TenantId = scaffold.TenantId ?? Constants.DefaultTenantId, UserId = scaffold.UserId, Name = scaffold.Name, RepoUrl = created.RemoteUrl, FleetId = scaffold.FleetId,
                    DefaultBranch = scaffold.DefaultBranch, MaxParallelVoyages = _Settings.Concurrency.DefaultVesselMaxParallelVoyages,
                    MaxParallelMissionsPerVoyage = _Settings.Concurrency.DefaultVesselMaxParallelMissionsPerVoyage
                };
                vessel = await _Vessels.CreateAsync(vessel, false, token).ConfigureAwait(false);
                scaffold.VesselId = vessel.Id;
                scaffold.State = VesselScaffoldStateEnum.Registered;
                scaffold.ErrorText = null;
                await _Database.VesselScaffolds.UpdateAsync(scaffold, token).ConfigureAwait(false);
                _Logging.Info(_Header + scaffold.Id + " created " + created.RemoteUrl + " and registered vessel " + vessel.Id);
                RemoveDirectory(scaffold.Directory);
                RemoveDirectory(clean);
                try { OnRegistered?.Invoke(vessel); }
                catch (Exception ex) { _Logging.Debug(_Header + "registered callback of " + vessel.Id + " failed: " + ex.Message); }
                return vessel;
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                string created = scaffold.RemoteUrl == null ? "" : " The repository " + scaffold.RemoteUrl + " was created and is left as it is.";
                await FailAsync(scaffold, "Could not " + step + ": " + ex.Message + created, token).ConfigureAwait(false);
                return null;
            }
        }

        private async Task GitAsync(string directory, Dictionary<string, string>? environment, CancellationToken token, params string[] arguments)
        {
            HostCommandRequest request = new HostCommandRequest { Executable = "git", Arguments = new List<string>(arguments), WorkingDirectory = directory, TimeoutMs = 120000, Environment = environment };
            HostCommandResult result = await _Commands.RunAsync(request, token).ConfigureAwait(false);
            if (!result.Success) throw new InvalidOperationException("git " + arguments.FirstOrDefault(a => !a.StartsWith("-", StringComparison.Ordinal) && !a.Contains('=', StringComparison.Ordinal)) + " failed: " + (result.TimedOut ? "timed out" : result.StandardError.Trim()));
        }

        private async Task FailAsync(VesselScaffold scaffold, string error, CancellationToken token)
        {
            scaffold.State = VesselScaffoldStateEnum.Failed;
            scaffold.ErrorText = error;
            await _Database.VesselScaffolds.UpdateAsync(scaffold, token).ConfigureAwait(false);
            _Logging.Warn(_Header + scaffold.Id + " failed: " + error);
        }

        private void RemoveDirectory(string? directory)
        {
            if (String.IsNullOrEmpty(directory) || !Directory.Exists(directory)) return;
            try
            {
                foreach (string file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
                Directory.Delete(directory, true);
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "could not remove " + directory + ": " + ex.Message);
            }
        }

        private async Task<Proposal> ProposeAsync(AuthContext caller, ScaffoldPlan plan, CancellationToken token)
        {
            VesselScaffoldRequest request = plan.Request;
            string tenantId = TenantOf(caller);
            Proposal proposal = new Proposal
            {
                TenantId = tenantId,
                UserId = caller.UserId,
                ToolName = Tool,
                ArgumentsText = ArgumentsOf(request),
                SummaryText = SummaryOf(request),
                Source = ProposalSourceEnum.Captain,
                Status = ProposalStatusEnum.Pending,
                EmployeeId = caller.EmployeeId,
                TurnId = caller.TurnId,
                LineageId = caller.LineageId,
                MissionId = caller.MissionId,
                Reason = AuthorityReasonEnum.NotGranted,
                MissingKind = plan.Decision?.MissingKind ?? AuthorityKindEnum.CreateVessel,
                ReasonText = String.Join(" ", plan.Reasons)
            };
            ProposalRules rules = new ProposalRules(_Database, _Authority);
            proposal.ExecutiveId = await rules.FindExecutiveAsync(tenantId, caller.EmployeeId, token).ConfigureAwait(false);
            ConversationService? conversations = Conversations;
            if (conversations == null) return await _Database.Proposals.CreateAsync(proposal, token).ConfigureAwait(false);
            Conversation? conversation = String.IsNullOrEmpty(caller.ConversationId) ? null : await conversations.ReadConversationInternalAsync(caller.ConversationId, token).ConfigureAwait(false);
            return await conversations.CreateProposalAsync(conversation, proposal, true, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The words of a proposal: the name, the account, the visibility and the fleet.
        /// </summary>
        internal static string SummaryOf(VesselScaffoldRequest request)
        {
            return "Create the " + request.Visibility.ToString().ToLowerInvariant() + " repository " + request.Account + "/" + request.Name
                + (request.Template == null ? "" : " from template " + request.Template) + " and register it as a vessel in fleet " + request.FleetId;
        }

        private static string ArgumentsOf(VesselScaffoldRequest request)
        {
            return JsonSerializer.Serialize(request, _Json);
        }

        private static string MessageOf(ScaffoldPlan plan)
        {
            VesselScaffoldRequest request = plan.Request;
            string what = request.Visibility.ToString().ToLowerInvariant() + " repository " + request.Account + "/" + request.Name;
            switch (plan.Outcome)
            {
                case VesselScaffoldOutcomeEnum.Registered: return "Creates the " + what + " on " + plan.Host?.Name + ", pushes the first commit and registers it in fleet " + request.FleetId + ".";
                case VesselScaffoldOutcomeEnum.Scaffolding: return "A mission writes the " + what + " first; it is created on " + plan.Host?.Name + " and registered in fleet " + request.FleetId + " when the mission completes.";
                case VesselScaffoldOutcomeEnum.Proposed: return "Your authority does not cover the " + what + ", so a person decides. " + String.Join(" ", plan.Reasons);
                default: return String.Join(" ", plan.Problems);
            }
        }

        private static string TenantOf(AuthContext caller)
        {
            return String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
        }

        #endregion

        #region Private-Classes

        private sealed class ScaffoldPlan
        {
            internal VesselScaffoldRequest Request { get; } = new VesselScaffoldRequest();

            internal VesselScaffoldOutcomeEnum Outcome { get; set; } = VesselScaffoldOutcomeEnum.Refused;

            internal List<string> Problems { get; } = new List<string>();

            internal List<string> Reasons { get; } = new List<string>();

            internal IRepositoryHost? Host { get; set; } = null;

            internal string? RemoteUrl { get; set; } = null;

            internal string? TemplatePath { get; set; } = null;

            internal string? ItemId { get; set; } = null;

            internal AuthorityDecision? Decision { get; set; } = null;
        }

        #endregion
    }
}
