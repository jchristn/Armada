namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Trials and shadow runs of draft revisions (AG-3.7). A trial gives the revision a share of the employee's real
    /// missions, chosen by a hash of the mission id, until a window of finished missions or a time limit. A shadow run
    /// replays finished missions of the employee against the revision in an evaluation voyage that lands nothing, with the
    /// command policy Refuse, the harness's read-only mode and every writing tool refused. Each ends Better, Worse or
    /// Inconclusive under the number rules (95% Wilson intervals that do not overlap, nothing judged under five runs).
    /// Better promotes the revision and Worse rolls it back; Inconclusive keeps the revision in use for a self-initiated
    /// retune and lets one a person made or directed stand.
    /// </summary>
    public class TrialService : IRetuneTrialRouter
    {
        #region Public-Members

        /// <summary>
        /// Creates the voyages of shadow runs. Without it a shadow run is refused.
        /// </summary>
        public IAdmiralService? Admiral { get; set; } = null;

        /// <summary>
        /// Called when a trial starts, counts or ends (trial.changed).
        /// </summary>
        public Action<OrganizationChangeEvent>? OnTrialChanged { get; set; } = null;

        /// <summary>
        /// Runtimes whose harness has a read-only mode Armada turns on. Default Claude Code and Codex.
        /// </summary>
        public HashSet<AgentRuntimeEnum> ReadOnlyRuntimes { get; } = new HashSet<AgentRuntimeEnum> { AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex };

        /// <summary>
        /// Share a trial an agent starts may have at most, in percent. A person may set up to 100.
        /// </summary>
        public const int AgentMaxSharePercent = 20;

        /// <summary>
        /// Fewest runs on each side before a trial is judged.
        /// </summary>
        public const int MinimumRuns = 5;

        /// <summary>
        /// The guards. The Admiral sets its own, which tells clients of a trip; without it the service keeps one of its own.
        /// </summary>
        public LoopGuard Guard { get; set; }

        #endregion

        #region Private-Members

        private const int DefaultReplays = 10;
        private const int MissionScan = 1000;
        private static readonly JsonSerializerOptions _Copy = new JsonSerializerOptions();
        private static readonly TimeSpan _RouteLifetime = TimeSpan.FromSeconds(30);
        private readonly DatabaseDriver _Database;
        private readonly EmployeeService _Employees;
        private readonly ArmadaSettings _Settings;
        private readonly Func<DateTime> _UtcNow;
        private readonly SemaphoreSlim _RoutesLock = new SemaphoreSlim(1, 1);
        private Dictionary<string, TrialRoute> _Routes = new Dictionary<string, TrialRoute>(StringComparer.Ordinal);
        private DateTime _RoutesReadUtc = DateTime.MinValue;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="employees">Employee service, which promotes revisions.</param>
        /// <param name="settings">Settings: guards and hosted mode.</param>
        /// <param name="utcNow">Clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public TrialService(DatabaseDriver database, EmployeeService employees, ArmadaSettings settings, Func<DateTime>? utcNow = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Employees = employees ?? throw new ArgumentNullException(nameof(employees));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _UtcNow = utcNow ?? (() => DateTime.UtcNow);
            LoggingModule quiet = new LoggingModule();
            quiet.Settings.EnableConsole = false;
            Guard = new LoopGuard(database, settings, quiet, new FreezeRegistry(database, quiet), _UtcNow);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Why a trial or shadow run of an employee would be refused. Empty when it may start.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employee">Employee.</param>
        /// <param name="options">Kind and size.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The refusals.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<List<OrganizationRefusal>> CheckAsync(AuthContext caller, Employee employee, RetuneTrialOptions options, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            if (options == null) throw new ArgumentNullException(nameof(options));
            List<OrganizationRefusal> refusals = new List<OrganizationRefusal>();
            bool person = String.IsNullOrEmpty(caller.EmployeeId);
            EnumerationResult<RetuneTrial> running = await _Database.RetuneTrials.EnumerateAsync(employee.TenantId!, new[] { employee.Id }, null, RetuneTrialStateEnum.Running, new EnumerationQuery { MaxResults = 1 }, token).ConfigureAwait(false);
            if (running.Objects.Count > 0) refusals.Add(Refusal("TrialRunning", employee.Name + " has trial " + running.Objects[0].Id + " running. Wait for it to end, or stop it."));
            if (!Enum.IsDefined(options.Kind)) refusals.Add(Refusal("InvalidRequest", "Kind must be Trial or Shadow."));
            if (options.Kind == RetuneTrialKindEnum.Trial)
            {
                int share = options.SharePercent ?? 20;
                if (share < 1 || share > 100) refusals.Add(Refusal("InvalidRequest", "SharePercent must be 1 to 100."));
                else if (!person && share > AgentMaxSharePercent) refusals.Add(Refusal("InvalidRequest", "An employee may give a trial at most " + AgentMaxSharePercent + "% of the missions; a person may give more."));
                if (options.WindowMissions < 1 || options.WindowMissions > 200) refusals.Add(Refusal("InvalidRequest", "WindowMissions must be 1 to 200."));
                if (options.MaxHours < 1 || options.MaxHours > 720) refusals.Add(Refusal("InvalidRequest", "MaxHours must be 1 to 720."));
                return refusals;
            }

            if (Admiral == null) refusals.Add(Refusal("ShadowUnsupported", "Shadow runs are not available on this server."));
            if (!String.IsNullOrEmpty(options.PackId))
            {
                await CheckPackAsync(employee, options.PackId, refusals, token).ConfigureAwait(false);
                return refusals;
            }

            List<Mission> sources = await SourcesAsync(employee, options, refusals, token).ConfigureAwait(false);
            GuardLimitSettings cap = (await Guard.Policy.EffectiveAsync(employee.TenantId, employee.Id, null, token).ConfigureAwait(false)).ShadowReplays;
            if (cap.Enabled && sources.Count > cap.Limit)
                refusals.Add(Refusal(GuardTrippedException.ErrorCode, "A shadow run replays at most " + cap.Limit + " missions and this one asks for " + sources.Count + "."));
            await CheckRuntimesAsync(employee, refusals, token).ConfigureAwait(false);
            return refusals;
        }

        /// <summary>
        /// Start a trial or shadow run of a stored draft revision. RetuneService calls it after it stored the revision.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employee">Employee.</param>
        /// <param name="revision">Revision under trial, stored.</param>
        /// <param name="options">Kind and size.</param>
        /// <param name="reason">Why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trial.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="OrganizationRefusedException">Thrown when it is refused.</exception>
        /// <exception cref="GuardTrippedException">Thrown when the shadow run would replay more than the ShadowReplays guard allows.</exception>
        /// <exception cref="TenantLimitExceededException">Thrown when the tenant's MaxShadowReplaysPerDay would be passed.</exception>
        public async Task<RetuneTrial> StartForRevisionAsync(AuthContext caller, Employee employee, EmployeeRevision revision, RetuneTrialOptions options, string? reason, CancellationToken token = default)
        {
            if (revision == null) throw new ArgumentNullException(nameof(revision));
            List<OrganizationRefusal> refusals = await CheckAsync(caller, employee, options, token).ConfigureAwait(false);
            await RefuseAsync(employee, options, refusals, token).ConfigureAwait(false);
            DateTime now = _UtcNow();
            RetuneTrial trial = new RetuneTrial
            {
                TenantId = employee.TenantId,
                EmployeeId = employee.Id,
                Kind = options.Kind,
                RevisionId = revision.Id,
                RevisionNumber = revision.Number,
                BaselineRevisionId = employee.CurrentRevisionId,
                Origin = revision.Origin,
                SharePercent = options.Kind == RetuneTrialKindEnum.Trial ? options.SharePercent ?? 20 : 100,
                WindowMissions = options.WindowMissions ?? 10,
                DeadlineUtc = now.AddHours(options.MaxHours ?? 168),
                PackId = String.IsNullOrWhiteSpace(options.PackId) ? null : options.PackId.Trim(),
                StartedByUserId = String.IsNullOrEmpty(caller.EmployeeId) ? caller.UserId : null,
                StartedByEmployeeId = caller.EmployeeId,
                LineageId = caller.LineageId,
                ExecutiveId = await ExecutiveOfAsync(employee, token).ConfigureAwait(false),
                Reason = String.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
                CreatedUtc = now,
                LastUpdateUtc = now
            };
            if (options.Kind == RetuneTrialKindEnum.Shadow)
            {
                List<Mission> sources = await SourcesAsync(employee, options, new List<OrganizationRefusal>(), token).ConfigureAwait(false);
                await RequireReplayAllowanceAsync(employee.TenantId!, sources.Count, token).ConfigureAwait(false);
                trial.SourceMissionIds = sources.Select(m => m.Id).ToList();
                trial.WindowMissions = sources.Count;
                trial.BaselineRuns = sources.Count;
                trial.BaselinePassed = sources.Count(m => m.Status == MissionStatusEnum.Complete);
                await _Database.RetuneTrials.CreateAsync(trial, token).ConfigureAwait(false);
                await _Database.EmployeeRevisions.SetDraftStateAsync(employee.TenantId!, revision.Id, EmployeeRevisionStateEnum.Trial, token).ConfigureAwait(false);
                Forget();
                Voyage voyage = await Admiral!.CreateVoyageAsync(null, new VoyageCreationRequest
                {
                    Title = ShadowRuns.TitlePrefix + employee.Name + " revision " + revision.Number.ToString(CultureInfo.InvariantCulture),
                    Description = "Replays " + sources.Count + " finished missions of " + employee.Name + " against revision " + revision.Number + ", read only. Nothing lands.",
                    VesselId = sources[0].VesselId,
                    Missions = sources.Select(m => new MissionDescription(m.Title, m.Description ?? m.Title) { Employee = employee.Id }).ToList(),
                    LandingMode = LandingModeEnum.None,
                    IsEvaluation = true
                }, token).ConfigureAwait(false);
                trial.VoyageId = voyage.Id;
                await _Database.RetuneTrials.UpdateAsync(trial, token).ConfigureAwait(false);
            }
            else
            {
                await _Database.RetuneTrials.CreateAsync(trial, token).ConfigureAwait(false);
                await _Database.EmployeeRevisions.SetDraftStateAsync(employee.TenantId!, revision.Id, EmployeeRevisionStateEnum.Trial, token).ConfigureAwait(false);
            }

            Forget();
            Raise(trial, employee.UserId);
            return trial;
        }

        /// <summary>
        /// Start a trial or shadow run of a draft revision a person or manager already stored.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="request">Revision number and options.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trial.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the employee or revision is not found.</exception>
        /// <exception cref="OrganizationRefusedException">Thrown when it is refused.</exception>
        public async Task<RetuneTrial> StartAsync(AuthContext caller, string employeeId, TrialStartRequest request, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (request == null) throw new ArgumentNullException(nameof(request));
            Employee employee = await ReadEmployeeAsync(caller, employeeId, token).ConfigureAwait(false);
            await RequireManagerAsync(caller, employee, "start a trial of", token).ConfigureAwait(false);
            EmployeeRevision revision = await _Database.EmployeeRevisions.ReadByNumberAsync(employee.TenantId!, employee.Id, request.RevisionNumber, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException(employee.Name + " has no revision " + request.RevisionNumber + ". List its revisions to see the numbers.");
            if (revision.State != EmployeeRevisionStateEnum.Draft)
                throw new ArgumentException("Revision " + revision.Number + " is " + revision.State + ". Only a draft is tried; retune with a trial to write one.");
            return await StartForRevisionAsync(caller, employee, revision, request.Options ?? new RetuneTrialOptions(), request.Reason, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Stop a trial or shadow run early. Its revision is rolled back; the revision in use stays.
        /// </summary>
        /// <param name="caller">Caller: a person, or a manager above the employee.</param>
        /// <param name="trialId">Trial id.</param>
        /// <param name="request">Why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trial.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the trial is not found.</exception>
        /// <exception cref="InvalidOperationException">Thrown when it has ended already.</exception>
        public async Task<RetuneTrial> StopAsync(AuthContext caller, string trialId, TrialStopRequest? request, CancellationToken token = default)
        {
            RetuneTrial trial = await ReadAsync(caller, trialId, token).ConfigureAwait(false);
            Employee employee = await ReadEmployeeAsync(caller, trial.EmployeeId, token).ConfigureAwait(false);
            await RequireManagerAsync(caller, employee, "stop a trial of", token).ConfigureAwait(false);
            if (trial.State != RetuneTrialStateEnum.Running) throw new InvalidOperationException("Trial " + trial.Id + " has ended already (" + trial.State + ").");
            trial.StoppedByUserId = String.IsNullOrEmpty(caller.EmployeeId) ? caller.UserId : null;
            trial.StoppedByEmployeeId = caller.EmployeeId;
            if (!String.IsNullOrWhiteSpace(request?.Reason)) trial.Reason = request!.Reason!.Trim();
            if (trial.VoyageId != null && Admiral != null)
            {
                foreach (Mission open in (await _Database.Missions.EnumerateByVoyageAsync(trial.TenantId!, trial.VoyageId, token).ConfigureAwait(false)).Where(m => !MissionStateMachine.IsTerminal(m.Status)))
                    await Admiral.CancelMissionAsync(open, token).ConfigureAwait(false);
            }

            await EndAsync(trial, RetuneTrialStateEnum.Stopped, RetuneTrialOutcomeEnum.Stopped, employee.UserId, token).ConfigureAwait(false);
            return trial;
        }

        /// <summary>
        /// Read a trial the caller may see.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="trialId">Trial id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trial.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when there is no such trial the caller may see.</exception>
        public async Task<RetuneTrial> ReadAsync(AuthContext caller, string trialId, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (String.IsNullOrWhiteSpace(trialId)) throw new ArgumentException("A trial id is required.");
            RetuneTrial? trial = await _Database.RetuneTrials.ReadAsync(caller.TenantId ?? Constants.DefaultTenantId, trialId.Trim(), token).ConfigureAwait(false);
            if (trial == null || await _Employees.ReadAsync(caller, trial.EmployeeId, token).ConfigureAwait(false) == null)
                throw new KeyNotFoundException("Trial not found: " + trialId + ". List the trials to see their ids.");
            return trial;
        }

        /// <summary>
        /// A page of the trials of the employees the caller may see.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">Filters and paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<EnumerationResult<RetuneTrial>> EnumerateAsync(AuthContext caller, TrialEnumerateRequest request, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (request == null) throw new ArgumentNullException(nameof(request));
            string tenantId = caller.TenantId ?? Constants.DefaultTenantId;
            List<string>? ids = null;
            if (!String.IsNullOrWhiteSpace(request.EmployeeId))
            {
                Employee employee = await ReadEmployeeAsync(caller, request.EmployeeId, token).ConfigureAwait(false);
                ids = new List<string> { employee.Id };
            }
            else if (!caller.IsAdmin && !caller.IsTenantAdmin)
            {
                EnumerationResult<Employee> visible = await _Employees.EnumerateAsync(caller, new EnumerationQuery { MaxResults = CollectionLimits.MaxPageSize }, null, token).ConfigureAwait(false);
                ids = visible.Objects.Select(e => e.Id).ToList();
            }

            return await _Database.RetuneTrials.EnumerateAsync(tenantId, ids, request.Kind, request.State(), request, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Approve a battery pack as an evaluation set that may judge a retune. A signed-in person's act.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="packId">Battery pack id.</param>
        /// <param name="request">Who wrote it and why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The approval.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the caller is not a signed-in person.</exception>
        public async Task<EvaluationSetApproval> ApproveEvaluationSetAsync(AuthContext caller, string packId, EvaluationSetApprovalRequest? request, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (String.IsNullOrWhiteSpace(packId) || packId.Length > 200) throw new ArgumentException("A battery pack id of at most 200 characters is required.");
            Armada.Core.Authorization.PersonProof.Require(caller, "approve an evaluation set");
            string tenantId = caller.TenantId ?? Constants.DefaultTenantId;
            string? author = String.IsNullOrWhiteSpace(request?.AuthorEmployeeId) ? null : request!.AuthorEmployeeId!.Trim();
            if (author != null && await _Database.Employees.ReadAsync(tenantId, author, token).ConfigureAwait(false) == null)
                throw new KeyNotFoundException("Employee not found: " + author + ".");
            return await _Database.EmployeeLocks.ApproveAsync(new EvaluationSetApproval
            {
                TenantId = tenantId,
                PackId = packId.Trim(),
                ApprovedByUserId = caller.UserId,
                AuthorEmployeeId = author,
                Reason = String.IsNullOrWhiteSpace(request?.Reason) ? null : request!.Reason!.Trim(),
                CreatedUtc = _UtcNow()
            }, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Withdraw the approval of a battery pack. A signed-in person's act.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="packId">Battery pack id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the caller is not a signed-in person.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the pack is not approved.</exception>
        public async Task WithdrawEvaluationSetAsync(AuthContext caller, string packId, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            Armada.Core.Authorization.PersonProof.Require(caller, "withdraw an evaluation set");
            if (!await _Database.EmployeeLocks.WithdrawApprovalAsync(caller.TenantId ?? Constants.DefaultTenantId, packId ?? "", token).ConfigureAwait(false))
                throw new KeyNotFoundException("Battery pack " + packId + " is not an approved evaluation set.");
        }

        /// <summary>
        /// The approved evaluation sets of the caller's tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The approvals, newest first.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public Task<List<EvaluationSetApproval>> ListEvaluationSetsAsync(AuthContext caller, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            return _Database.EmployeeLocks.EnumerateApprovalsAsync(caller.TenantId ?? Constants.DefaultTenantId, token);
        }

        /// <summary>
        /// Count the runs of every running trial and end those whose window or time is up. The Admiral's health check calls it.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many trials ended.</returns>
        public async Task<int> EvaluateAsync(CancellationToken token = default)
        {
            int ended = 0;
            foreach (RetuneTrial trial in await _Database.RetuneTrials.EnumerateRunningAsync(token).ConfigureAwait(false))
            {
                if (await EvaluateOneAsync(trial, token).ConfigureAwait(false)) ended++;
            }

            if (ended > 0) Forget();
            return ended;
        }

        /// <inheritdoc />
        public async Task<Employee> ApplyAsync(Mission mission, Employee employee, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            Dictionary<string, TrialRoute> routes = await RoutesAsync(token).ConfigureAwait(false);
            if (!routes.TryGetValue(employee.Id, out TrialRoute? route)) return employee;
            if (!Chooses(route.Trial, mission)) return employee;
            Employee copy = JsonSerializer.Deserialize<Employee>(JsonSerializer.Serialize(employee, _Copy), _Copy)!;
            route.Definition.ApplyTo(copy);
            copy.CurrentRevisionId = route.Trial.RevisionId;
            return copy;
        }

        /// <summary>
        /// Which side of a trial a mission falls on: its share is a function of the mission id alone, so every caller and
        /// every relaunch sees the same choice.
        /// </summary>
        /// <param name="trial">Trial.</param>
        /// <param name="mission">Mission.</param>
        /// <returns>True when the mission runs under the revision under trial.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static bool Chooses(RetuneTrial trial, Mission mission)
        {
            if (trial == null) throw new ArgumentNullException(nameof(trial));
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (trial.State != RetuneTrialStateEnum.Running) return false;
            if (String.Equals(mission.RevisionId, trial.RevisionId, StringComparison.Ordinal)) return true;
            if (trial.Kind == RetuneTrialKindEnum.Shadow) return trial.VoyageId != null && String.Equals(mission.VoyageId, trial.VoyageId, StringComparison.Ordinal);
            if (mission.IsEvaluation || mission.CreatedUtc < trial.CreatedUtc) return false;
            return Bucket(mission.Id) < trial.SharePercent;
        }

        /// <summary>
        /// The bucket of a mission id, 0 to 99.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <returns>The bucket.</returns>
        public static int Bucket(string missionId)
        {
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(missionId ?? ""));
            return (int)(BitConverter.ToUInt32(hash, 0) % 100);
        }

        /// <summary>
        /// The outcome the number rules give two counts: Better or Worse only when the 95% Wilson intervals do not overlap
        /// and both sides have at least <see cref="MinimumRuns"/> runs.
        /// </summary>
        /// <param name="candidatePassed">Passed under the revision tried.</param>
        /// <param name="candidateRuns">Runs under the revision tried.</param>
        /// <param name="baselinePassed">Passed under the baseline.</param>
        /// <param name="baselineRuns">Runs under the baseline.</param>
        /// <returns>The outcome.</returns>
        public static RetuneTrialOutcomeEnum Judge(int candidatePassed, int candidateRuns, int baselinePassed, int baselineRuns)
        {
            if (candidateRuns < MinimumRuns || baselineRuns < MinimumRuns) return RetuneTrialOutcomeEnum.Inconclusive;
            if (WilsonScoreInterval.Lower(candidatePassed, candidateRuns) > WilsonScoreInterval.Upper(baselinePassed, baselineRuns)) return RetuneTrialOutcomeEnum.Better;
            if (WilsonScoreInterval.Upper(candidatePassed, candidateRuns) < WilsonScoreInterval.Lower(baselinePassed, baselineRuns)) return RetuneTrialOutcomeEnum.Worse;
            return RetuneTrialOutcomeEnum.Inconclusive;
        }

        #endregion

        #region Private-Methods

        private async Task<bool> EvaluateOneAsync(RetuneTrial trial, CancellationToken token)
        {
            DateTime now = _UtcNow();
            bool timeUp = trial.DeadlineUtc.HasValue && now >= trial.DeadlineUtc.Value;
            if (trial.Kind == RetuneTrialKindEnum.Shadow)
            {
                if (trial.VoyageId == null) return false;
                List<Mission> replays = await _Database.Missions.EnumerateByVoyageAsync(trial.TenantId!, trial.VoyageId, token).ConfigureAwait(false);
                // Nothing of a shadow run lands, so work produced is where a replay that passed stops.
                trial.CandidateRuns = replays.Count(m => Finished(m.Status) || m.Status == MissionStatusEnum.WorkProduced);
                trial.CandidatePassed = replays.Count(m => m.Status == MissionStatusEnum.Complete || m.Status == MissionStatusEnum.WorkProduced);
                bool done = replays.Count > 0 && replays.All(m => MissionStateMachine.IsTerminal(m.Status) || m.Status == MissionStatusEnum.WorkProduced);
                if (!done && !timeUp) return await CountedAsync(trial, token).ConfigureAwait(false);
            }
            else
            {
                EnumerationResult<Mission> missions = await _Database.Missions.EnumerateAsync(trial.TenantId!, new EnumerationQuery { Employee = trial.EmployeeId, CreatedAfter = trial.CreatedUtc.AddSeconds(-1), MaxResults = MissionScan }, token).ConfigureAwait(false);
                List<Mission> mine = missions.Objects.Where(m => m.EmployeeId == trial.EmployeeId && !m.IsEvaluation && Finished(m.Status)).ToList();
                List<Mission> candidate = mine.Where(m => m.RevisionId == trial.RevisionId).ToList();
                List<Mission> baseline = mine.Where(m => m.RevisionId != trial.RevisionId && (trial.BaselineRevisionId == null || m.RevisionId == trial.BaselineRevisionId)).ToList();
                trial.CandidateRuns = candidate.Count;
                trial.CandidatePassed = candidate.Count(m => m.Status == MissionStatusEnum.Complete);
                trial.BaselineRuns = baseline.Count;
                trial.BaselinePassed = baseline.Count(m => m.Status == MissionStatusEnum.Complete);
                if (trial.CandidateRuns < trial.WindowMissions && !timeUp) return await CountedAsync(trial, token).ConfigureAwait(false);
            }

            Employee? employee = await _Database.Employees.ReadAsync(trial.TenantId!, trial.EmployeeId, token).ConfigureAwait(false);
            RetuneTrialOutcomeEnum outcome = Judge(trial.CandidatePassed, trial.CandidateRuns, trial.BaselinePassed, trial.BaselineRuns);
            await EndAsync(trial, RetuneTrialStateEnum.Finished, outcome, employee?.UserId, token).ConfigureAwait(false);
            return true;
        }

        private async Task<bool> CountedAsync(RetuneTrial trial, CancellationToken token)
        {
            RetuneTrial? stored = await _Database.RetuneTrials.ReadAsync(trial.TenantId!, trial.Id, token).ConfigureAwait(false);
            bool changed = stored == null || stored.CandidateRuns != trial.CandidateRuns || stored.BaselineRuns != trial.BaselineRuns;
            if (changed)
            {
                trial.Summary = Summarize(trial, null);
                await _Database.RetuneTrials.UpdateAsync(trial, token).ConfigureAwait(false);
                Raise(trial, null);
            }

            return false;
        }

        // Better promotes; Worse and Stopped roll back; Inconclusive stands only for a revision a person made or directed.
        private async Task EndAsync(RetuneTrial trial, RetuneTrialStateEnum state, RetuneTrialOutcomeEnum outcome, string? userId, CancellationToken token)
        {
            DateTime now = _UtcNow();
            trial.State = state;
            trial.Outcome = outcome;
            trial.FinishedUtc = now;
            bool promote = outcome == RetuneTrialOutcomeEnum.Better
                || outcome == RetuneTrialOutcomeEnum.Inconclusive && trial.Origin != EmployeeRevisionOriginEnum.SelfInitiated;
            trial.Summary = Summarize(trial, promote);
            await _Database.RetuneTrials.UpdateAsync(trial, token).ConfigureAwait(false);
            if (promote)
            {
                EmployeeWriteResult written = await _Employees.ActivateStoredRevisionAsync(trial.TenantId!, trial.EmployeeId, trial.RevisionId, token).ConfigureAwait(false);
                if (written.Status != EmployeeWriteStatusEnum.Ok)
                {
                    trial.Summary += " The revision could not be made active: " + written.Message;
                    await _Database.RetuneTrials.UpdateAsync(trial, token).ConfigureAwait(false);
                }
            }
            else
            {
                await _Database.EmployeeRevisions.SetDraftStateAsync(trial.TenantId!, trial.RevisionId, EmployeeRevisionStateEnum.RolledBack, token).ConfigureAwait(false);
            }

            Forget();
            RetuneTelemetry.TrialEnded(trial.Kind, outcome);
            Raise(trial, userId);
        }

        private static string Summarize(RetuneTrial trial, bool? promoted)
        {
            string text = Side(trial.CandidatePassed, trial.CandidateRuns) + " under revision " + trial.RevisionNumber + " against " + Side(trial.BaselinePassed, trial.BaselineRuns)
                + (trial.Kind == RetuneTrialKindEnum.Shadow ? " in the originals" : " under the revision in use");
            if (!trial.Outcome.HasValue) return text + ". Running.";
            switch (trial.Outcome.Value)
            {
                case RetuneTrialOutcomeEnum.Better: return text + ": better. The revision is now in use.";
                case RetuneTrialOutcomeEnum.Worse: return text + ": worse. The revision was rolled back.";
                case RetuneTrialOutcomeEnum.Stopped: return text + ": stopped early. The revision was rolled back.";
                default:
                    return text + ": no measurable change" + (promoted == true
                        ? ". A person made or directed the retune, so it stands."
                        : ". The retune was self-initiated, so the revision in use stays.");
            }
        }

        private static string Side(int passed, int runs)
        {
            if (runs < MinimumRuns) return passed + " of " + runs + " passed";
            int percent = (int)Math.Round(100.0 * passed / runs);
            int low = (int)Math.Round(100 * WilsonScoreInterval.Lower(passed, runs));
            int high = (int)Math.Round(100 * WilsonScoreInterval.Upper(passed, runs));
            return passed + " of " + runs + " passed (" + percent + "%, " + low + " to " + high + ")";
        }

        private static bool Finished(MissionStatusEnum status)
        {
            return status == MissionStatusEnum.Complete || status == MissionStatusEnum.Failed;
        }

        private async Task<List<Mission>> SourcesAsync(Employee employee, RetuneTrialOptions options, List<OrganizationRefusal> refusals, CancellationToken token)
        {
            string tenantId = employee.TenantId!;
            List<Mission> sources = new List<Mission>();
            if (options.MissionIds != null && options.MissionIds.Count > 0)
            {
                foreach (string id in options.MissionIds.Distinct(StringComparer.Ordinal))
                {
                    Mission? mission = await _Database.Missions.ReadAsync(tenantId, id, token).ConfigureAwait(false);
                    if (mission == null || mission.EmployeeId != employee.Id || mission.IsEvaluation || !Finished(mission.Status))
                        refusals.Add(Refusal("InvalidRequest", "Mission " + id + " is not a finished mission of " + employee.Name + "."));
                    else sources.Add(mission);
                }
            }
            else
            {
                int count = options.ReplayCount ?? DefaultReplays;
                if (count < 1) refusals.Add(Refusal("InvalidRequest", "ReplayCount must be 1 or more."));
                EnumerationResult<Mission> page = await _Database.Missions.EnumerateAsync(tenantId, new EnumerationQuery { Employee = employee.Id, MaxResults = MissionScan }, token).ConfigureAwait(false);
                List<Mission> finished = page.Objects.Where(m => m.EmployeeId == employee.Id && !m.IsEvaluation && Finished(m.Status)).OrderByDescending(m => m.CreatedUtc).ToList();
                string? vesselId = finished.FirstOrDefault()?.VesselId;
                sources = finished.Where(m => m.VesselId == vesselId).Take(Math.Max(1, count)).ToList();
                if (count > 0 && options.ReplayCount.HasValue && count > sources.Count && sources.Count > 0) sources = finished.Where(m => m.VesselId == vesselId).Take(count).ToList();
            }

            if (sources.Count == 0 && refusals.Count == 0) refusals.Add(Refusal("InvalidRequest", employee.Name + " has no finished missions to replay. Use a trial, or wait for work."));
            if (sources.Select(m => m.VesselId).Distinct().Count() > 1) refusals.Add(Refusal("InvalidRequest", "A shadow run replays missions of one vessel. Name missions of one vessel."));
            return sources;
        }

        private async Task CheckPackAsync(Employee employee, string packId, List<OrganizationRefusal> refusals, CancellationToken token)
        {
            EvaluationSetApproval? approval = await _Database.EmployeeLocks.ReadApprovalAsync(employee.TenantId!, packId.Trim(), token).ConfigureAwait(false);
            if (approval == null) refusals.Add(Refusal("InvalidRequest", "Battery pack " + packId + " is not an approved evaluation set. A person approves packs that may judge a retune."));
            else if (String.Equals(approval.AuthorEmployeeId, employee.Id, StringComparison.Ordinal)) refusals.Add(Refusal("Forbidden", employee.Name + " wrote battery pack " + packId + ", and an employee is never evaluated on a pack it wrote."));
            refusals.Add(Refusal("ShadowUnsupported", "Replaying a battery pack in a shadow run is not available yet. Replay past missions, or run the pack with run_battery."));
        }

        // A shadow run needs a captain whose harness Armada can hold to reading; in hosted mode it runs on the tenant's Harbor.
        private async Task CheckRuntimesAsync(Employee employee, List<OrganizationRefusal> refusals, CancellationToken token)
        {
            List<Captain> captains = await _Database.Captains.EnumerateAsync(employee.TenantId!, token).ConfigureAwait(false);
            List<Captain> usable = captains.Where(c => ReadOnlyRuntimes.Contains(c.Runtime)).ToList();
            if (_Settings.HostedMode) usable = usable.Where(c => !c.LaunchesOnAdmiral).ToList();
            if (usable.Count == 0)
                refusals.Add(Refusal("ShadowUnsupported", "No captain can run " + employee.Name + " read only" + (_Settings.HostedMode ? " on your Harbor" : "") + ": a shadow run needs a "
                    + String.Join(" or ", ReadOnlyRuntimes.OrderBy(r => r)) + " captain" + (_Settings.HostedMode ? " on a Harbor" : "") + ". Use a trial."));
        }

        private async Task RequireReplayAllowanceAsync(string tenantId, int replays, CancellationToken token)
        {
            if (String.Equals(tenantId, Constants.SystemTenantId, StringComparison.Ordinal)) return;
            TenantEntitlements? entitlements = await _Database.Tenants.ReadEntitlementsAsync(tenantId, token).ConfigureAwait(false);
            int? limit = entitlements?.MaxShadowReplaysPerDay;
            if (!limit.HasValue) return;
            int used = await TenantEntitlementGuard.CountAsync(_Database, tenantId, TenantLimitKindEnum.ShadowReplays, token).ConfigureAwait(false);
            if (used + replays > limit.Value) throw new TenantLimitExceededException(tenantId, TenantLimitKindEnum.ShadowReplays, limit.Value);
        }

        internal async Task RefuseAsync(Employee employee, RetuneTrialOptions options, List<OrganizationRefusal> refusals, CancellationToken token)
        {
            OrganizationRefusal? guard = refusals.FirstOrDefault(r => r.Code == GuardTrippedException.ErrorCode);
            if (guard != null)
            {
                GuardLimitSettings cap = (await Guard.Policy.EffectiveAsync(employee.TenantId, employee.Id, null, token).ConfigureAwait(false)).ShadowReplays;
                GuardEvent trip = new GuardEvent
                {
                    TenantId = employee.TenantId, Guard = GuardEnum.ShadowReplays, Action = GuardDecisionTable.For(GuardEnum.ShadowReplays).Action, EmployeeId = employee.Id,
                    Limit = cap.Limit, Used = options.MissionIds?.Count ?? options.ReplayCount ?? 0, Detail = guard.Message, CreatedUtc = _UtcNow()
                };
                await Guard.RecordAsync(trip, token).ConfigureAwait(false);
                throw new GuardTrippedException(trip);
            }

            if (refusals.Count > 0) throw OrganizationWriteResults.Refused(refusals);
        }

        // A person, or an employee above the one tried.
        private async Task RequireManagerAsync(AuthContext caller, Employee employee, string act, CancellationToken token)
        {
            if (String.IsNullOrEmpty(caller.EmployeeId)) return;
            List<Employee> chain = await _Database.Employees.EnumerateChainAsync(employee.TenantId!, employee.Id, token).ConfigureAwait(false);
            if (employee.Id == caller.EmployeeId || !chain.Any(e => e.Id == caller.EmployeeId))
                throw new UnauthorizedAccessException("Only a person or a manager above " + employee.Name + " may " + act + " it.");
        }

        private async Task<Employee> ReadEmployeeAsync(AuthContext caller, string id, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentException("An employee id is required.");
            return await _Employees.ReadAsync(caller, id, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Employee not found: " + id + ". List the employees to see their names and ids.");
        }

        private async Task<string?> ExecutiveOfAsync(Employee employee, CancellationToken token)
        {
            List<Employee> chain = await _Database.Employees.EnumerateChainAsync(employee.TenantId!, employee.Id, token).ConfigureAwait(false);
            return chain.FirstOrDefault(e => e.ParentEmployeeId == null)?.Id;
        }

        private async Task<Dictionary<string, TrialRoute>> RoutesAsync(CancellationToken token)
        {
            DateTime now = _UtcNow();
            if (now - _RoutesReadUtc < _RouteLifetime) return _Routes;
            await _RoutesLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (now - _RoutesReadUtc < _RouteLifetime) return _Routes;
                Dictionary<string, TrialRoute> routes = new Dictionary<string, TrialRoute>(StringComparer.Ordinal);
                foreach (RetuneTrial trial in await _Database.RetuneTrials.EnumerateRunningAsync(token).ConfigureAwait(false))
                {
                    EmployeeRevision? revision = await _Database.EmployeeRevisions.ReadAsync(trial.TenantId!, trial.RevisionId, token).ConfigureAwait(false);
                    if (revision != null) routes[trial.EmployeeId] = new TrialRoute { Trial = trial, Definition = revision.Definition };
                }

                _Routes = routes;
                _RoutesReadUtc = now;
                return routes;
            }
            finally
            {
                _RoutesLock.Release();
            }
        }

        private void Forget()
        {
            _RoutesReadUtc = DateTime.MinValue;
        }

        private void Raise(RetuneTrial trial, string? userId)
        {
            OnTrialChanged?.Invoke(new OrganizationChangeEvent
            {
                EventType = OrganizationChangeEvent.TrialChangedEventType,
                TenantId = trial.TenantId,
                UserId = userId,
                EmployeeId = trial.EmployeeId,
                RevisionId = trial.RevisionId,
                Origin = trial.Origin,
                TrialId = trial.Id,
                TrialState = trial.State,
                Outcome = trial.Outcome,
                ChangedUtc = _UtcNow()
            });
        }

        private static OrganizationRefusal Refusal(string code, string message)
        {
            return OrganizationWriteResults.Refusal(code, message);
        }

        #endregion
    }
}
