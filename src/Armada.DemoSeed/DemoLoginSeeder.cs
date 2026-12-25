namespace Armada.DemoSeed
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;

    /// <summary>
    /// Seeds the runtime login part of the demo: a Harbor record for the demo workstation, eight logins on the Admiral host (three Claude Code,
    /// two Codex with one on an API key, two Antigravity Google accounts, one signed-out Gemini), captains bound across
    /// them, usage per login, an employee with login priorities, a pipeline whose Judge stage targets the lowest-usage Codex
    /// login, and a voyage whose selection history shows each strategy and target kind.
    ///
    /// The logins are records with observed fields only (account, plan, status, usage). No login directory, token or key
    /// file is written anywhere: the API-key login carries only a four-character preview, the way the Admiral database
    /// always does. The demo settings turn off scheduled verification, renewal and usage capture
    /// (<c>RuntimeLogins.VerificationEnabled</c>, <c>RuntimeLogins.RenewalEnabled</c>, <c>UsageCapture.Enabled</c>), so the
    /// seeded signed-in and signed-out mix survives for screenshots and nothing probes the reviewer machine's own CLIs.
    /// </summary>
    public class DemoLoginSeeder
    {
        #region Private-Members

        private readonly DatabaseDriver _Db;
        private readonly string _Tenant;
        private readonly string _User;
        private readonly DateTime _Now;
        private readonly string _AdmiralHostId;
        private readonly Dictionary<string, RuntimeLogin> _Logins = new Dictionary<string, RuntimeLogin>(StringComparer.Ordinal);
        private readonly Dictionary<string, Captain> _Captains = new Dictionary<string, Captain>(StringComparer.Ordinal);
        private readonly Dictionary<string, double> _AvailablePercent = new Dictionary<string, double>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="db">Initialized database driver.</param>
        /// <param name="tenantId">Tenant that owns the rows.</param>
        /// <param name="userId">User that owns the rows.</param>
        /// <param name="now">Reference time for the seeded history.</param>
        /// <param name="admiralHostId">The Admiral's usage host id, which the logins' usage is keyed by.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public DemoLoginSeeder(DatabaseDriver db, string tenantId, string userId, DateTime now, string admiralHostId)
        {
            _AdmiralHostId = admiralHostId ?? throw new ArgumentNullException(nameof(admiralHostId));
            _Db = db ?? throw new ArgumentNullException(nameof(db));
            _Tenant = tenantId ?? throw new ArgumentNullException(nameof(tenantId));
            _User = userId ?? throw new ArgumentNullException(nameof(userId));
            _Now = now;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Seed the logins, their captains, usage, the employee, the pipeline and the selection history.
        /// </summary>
        /// <param name="vessel">Vessel the selection-history missions belong to.</param>
        /// <returns>The id of the foundation@example.org Claude Code login, for screenshots.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="vessel"/> is null.</exception>
        public async Task<string> SeedAsync(Vessel vessel)
        {
            if (vessel == null) throw new ArgumentNullException(nameof(vessel));

            await SeedHarborAsync().ConfigureAwait(false);
            await SeedLoginsAsync().ConfigureAwait(false);
            await SeedCaptainsAsync().ConfigureAwait(false);
            await SeedUsageAsync().ConfigureAwait(false);
            Employee employee = await SeedEmployeeAsync().ConfigureAwait(false);
            await SeedPipelineAsync(employee).ConfigureAwait(false);
            await SeedSelectionHistoryAsync(vessel, employee).ConfigureAwait(false);
            return _Logins["foundation"].Id;
        }

        #endregion

        #region Private-Methods

        private async Task SeedHarborAsync()
        {
            Harbor harbor = new Harbor();
            harbor.TenantId = _Tenant;
            harbor.UserId = _User;
            harbor.Name = "Demo workstation";
            harbor.ConnectionStatus = HarborConnectionStatusEnum.Disconnected;
            harbor.OsPlatform = "macOS";
            harbor.Architecture = "arm64";
            harbor.LastSeenUtc = _Now.AddMinutes(-20);
            harbor.LastConnectedUtc = _Now.AddHours(-9);
            harbor.Capabilities = new List<HarborCapability>
            {
                new HarborCapability { Name = HarborCapabilityFlags.RuntimeLogins, Available = true }
            };
            await _Db.Harbors.CreateAsync(harbor).ConfigureAwait(false);
        }

        private async Task SeedLoginsAsync()
        {
            await CreateLoginAsync("personal", "personal@example.com", AgentRuntimeEnum.ClaudeCode, RuntimeLoginModeEnum.ConfigDirectory,
                RuntimeLoginStatusEnum.SignedIn, "personal@example.com", null, "max", null).ConfigureAwait(false);
            await CreateLoginAsync("foundation", "foundation@example.org", AgentRuntimeEnum.ClaudeCode, RuntimeLoginModeEnum.ConfigDirectory,
                RuntimeLoginStatusEnum.SignedIn, "foundation@example.org", "Example Foundation", "team", null).ConfigureAwait(false);
            await CreateLoginAsync("work", "work@example.net", AgentRuntimeEnum.ClaudeCode, RuntimeLoginModeEnum.ConfigDirectory,
                RuntimeLoginStatusEnum.SignedIn, "work@example.net", "Example Works", "enterprise", null).ConfigureAwait(false);
            await CreateLoginAsync("codex-a", "codex-a@example.com", AgentRuntimeEnum.Codex, RuntimeLoginModeEnum.ConfigDirectory,
                RuntimeLoginStatusEnum.SignedIn, "codex-a@example.com", null, "pro", null).ConfigureAwait(false);
            await CreateLoginAsync("codex-key", "Codex API key", AgentRuntimeEnum.Codex, RuntimeLoginModeEnum.ApiKey,
                RuntimeLoginStatusEnum.SignedIn, null, null, null, "API key stored on the demo workstation").ConfigureAwait(false);
            await CreateLoginAsync("agy-a", "agy-a@example.com", AgentRuntimeEnum.Antigravity, RuntimeLoginModeEnum.ConfigDirectory,
                RuntimeLoginStatusEnum.SignedIn, "agy-a@example.com", null, null, null).ConfigureAwait(false);
            await CreateLoginAsync("agy-b", "agy-b@example.com", AgentRuntimeEnum.Antigravity, RuntimeLoginModeEnum.ConfigDirectory,
                RuntimeLoginStatusEnum.SignedIn, "agy-b@example.com", null, null, null).ConfigureAwait(false);
            await CreateLoginAsync("gemini", "gemini@example.com", AgentRuntimeEnum.Gemini, RuntimeLoginModeEnum.ConfigDirectory,
                RuntimeLoginStatusEnum.SignedOut, "gemini@example.com", null, null, "Not signed in. Run the sign-in command on the demo workstation, then choose Verify.").ConfigureAwait(false);

            RuntimeLogin key = _Logins["codex-key"];
            key.HasApiKey = true;
            key.ApiKeyPreview = "x7Qd";
            key.ApiKeyUpdatedUtc = _Now.AddDays(-3);
            _Logins["codex-key"] = await _Db.RuntimeLogins.UpdateAsync(key).ConfigureAwait(false);
        }

        private async Task CreateLoginAsync(string key, string name, AgentRuntimeEnum runtime, RuntimeLoginModeEnum mode, RuntimeLoginStatusEnum status,
            string? email, string? organization, string? plan, string? detail)
        {
            RuntimeLogin login = new RuntimeLogin();
            login.TenantId = _Tenant;
            login.UserId = _User;
            login.Name = name;
            login.Runtime = runtime;
            // On the Admiral host: with scheduled verification off its seeded status stays as it is.
            login.HarborId = null;
            login.HostPlatform = HostPlatformEnum.MacOs;
            login.Mode = mode;
            // A path as the host wrote it, under the managed root; nothing exists there on the Admiral or anywhere else.
            login.ConfigDirectory = "~/.armada/logins/" + login.Id;
            login.AccountEmail = email;
            login.AccountOrganization = organization;
            login.AccountPlan = plan;
            login.Status = status;
            login.StatusDetail = detail;
            login.LastVerifiedUtc = status == RuntimeLoginStatusEnum.SignedIn ? _Now.AddMinutes(-25) : _Now.AddDays(-2);
            login.LoginExpiresUtc = runtime == AgentRuntimeEnum.ClaudeCode ? _Now.AddHours(6) : (DateTime?)null;
            if (runtime == AgentRuntimeEnum.ClaudeCode)
            {
                login.LastRenewedUtc = _Now.AddHours(-2);
                login.LastRenewalAttemptUtc = _Now.AddHours(-2);
                login.LastRenewalOutcome = RuntimeLoginRenewalOutcomeEnum.Renewed;
            }
            if (key == "work") login.MaxConcurrentMissions = 2;
            login.Notes = "Demo login. No credential is stored for it.";
            login.CreatedUtc = _Now.AddDays(-12);
            login.LastUpdateUtc = _Now.AddMinutes(-25);
            _Logins[key] = await _Db.RuntimeLogins.CreateAsync(login).ConfigureAwait(false);
        }

        private async Task SeedCaptainsAsync()
        {
            await CreateCaptainAsync("claude-personal", "personal", AgentRuntimeEnum.ClaudeCode, "claude-sonnet-5-5", CaptainTierEnum.Standard).ConfigureAwait(false);
            await CreateCaptainAsync("claude-foundation", "foundation", AgentRuntimeEnum.ClaudeCode, "claude-sonnet-5-5", CaptainTierEnum.Standard).ConfigureAwait(false);
            await CreateCaptainAsync("claude-work", "work", AgentRuntimeEnum.ClaudeCode, "claude-opus-5-5", CaptainTierEnum.Premium).ConfigureAwait(false);
            await CreateCaptainAsync("claude-work-2", "work", AgentRuntimeEnum.ClaudeCode, "claude-opus-5-5", CaptainTierEnum.Premium).ConfigureAwait(false);
            await CreateCaptainAsync("codex-a-judge", "codex-a", AgentRuntimeEnum.Codex, "gpt-6.1", CaptainTierEnum.Premium).ConfigureAwait(false);
            await CreateCaptainAsync("codex-key-judge", "codex-key", AgentRuntimeEnum.Codex, "gpt-6.1", CaptainTierEnum.Premium).ConfigureAwait(false);
            await CreateCaptainAsync("agy-a-worker", "agy-a", AgentRuntimeEnum.Antigravity, "gemini-4-neon-high", CaptainTierEnum.Standard).ConfigureAwait(false);
            await CreateCaptainAsync("agy-b-worker", "agy-b", AgentRuntimeEnum.Antigravity, "gemini-4-neon-high", CaptainTierEnum.Standard).ConfigureAwait(false);
            await CreateCaptainAsync("gemini-worker", "gemini", AgentRuntimeEnum.Gemini, null, CaptainTierEnum.Standard).ConfigureAwait(false);

            // The Gemini login is signed out, so its captain is quarantined the way the login gate does it.
            Captain gemini = _Captains["gemini-worker"];
            gemini.State = CaptainStateEnum.Quarantined;
            gemini.QuarantineReason = RuntimeLoginCaptainGate.Reason;
            gemini.QuarantineUntilUtc = null;
            _Captains["gemini-worker"] = await _Db.Captains.UpdateAsync(gemini).ConfigureAwait(false);
        }

        private async Task CreateCaptainAsync(string name, string loginKey, AgentRuntimeEnum runtime, string? model, CaptainTierEnum tier)
        {
            Captain captain = new Captain(name, runtime);
            captain.TenantId = _Tenant;
            captain.UserId = _User;
            captain.Model = model;
            captain.Tier = tier;
            captain.State = CaptainStateEnum.Idle;
            captain.LastHeartbeatUtc = _Now.AddMinutes(-20);
            // A bound captain launches on its login's host, here the Admiral.
            captain.UsageCaptureHarborId = null;
            captain.LoginId = _Logins[loginKey].Id;
            _Captains[name] = await _Db.Captains.CreateAsync(captain).ConfigureAwait(false);
        }

        private async Task SeedUsageAsync()
        {
            // Binding window decides: remaining allowance is 100 minus the highest percent used across a login's windows.
            await AddUsageAsync("personal", "anthropic", "five_hour", 18, "seven_day", 31, new string[] { "claude-personal" }).ConfigureAwait(false);
            await AddUsageAsync("foundation", "anthropic", "five_hour", 12, "seven_day", 62, new string[] { "claude-foundation" }).ConfigureAwait(false);
            await AddUsageAsync("work", "anthropic", "five_hour", 71, "seven_day", 88, new string[] { "claude-work", "claude-work-2" }).ConfigureAwait(false);
            await AddUsageAsync("codex-a", "openai", "primary", 30, "secondary", 24, new string[] { "codex-a-judge" }).ConfigureAwait(false);
        }

        private async Task AddUsageAsync(string loginKey, string provider, string shortWindow, double shortUsed, string longWindow, double longUsed, string[] captainNames)
        {
            RuntimeLogin login = _Logins[loginKey];
            string accountKey = "demo-" + login.Id;
            DateTime captured = _Now.AddMinutes(-12);
            List<UsageWindow> windows = new List<UsageWindow>
            {
                new UsageWindow { Name = shortWindow, UsedPercent = shortUsed, Unit = "percent", WindowMinutes = 300, ResetsUtc = _Now.AddHours(3) },
                new UsageWindow { Name = longWindow, UsedPercent = longUsed, Unit = "percent", WindowMinutes = 10080, ResetsUtc = _Now.AddDays(4) }
            };
            _AvailablePercent[loginKey] = 100 - Math.Max(shortUsed, longUsed);

            UsageSnapshot snapshot = new UsageSnapshot
            {
                TenantId = _Tenant, HostId = _AdmiralHostId, HarborId = null, Runtime = login.Runtime, Provider = provider, AccountKey = accountKey, LoginId = login.Id,
                CapturedUtc = captured, ReceivedUtc = captured, Status = UsageSnapshotStatusEnum.Ok,
                Source = login.Runtime == AgentRuntimeEnum.Codex ? UsageCaptureSourceEnum.AppServer : UsageCaptureSourceEnum.OAuthEndpoint,
                WindowsJson = UsageWindowsJson.Serialize(windows)
            };
            // Stamp the readings the way a login refresh does (Auto mode, keyed by the login), so captain selection matches
            // them to the bound captains instead of treating every login as Unknown.
            string fingerprint = UsageAccountResolver.CaptureFingerprint(UsageCaptureModeEnum.Auto, null, login.Id)!;
            string revision = UsageAccountResolver.ConfigurationRevision(_AdmiralHostId, login.Runtime, fingerprint);
            string groupKey = UsageAccountResolver.GroupKey(_Tenant, _AdmiralHostId, login.Runtime, fingerprint);
            UsageLatestState state = new UsageLatestState
            {
                CaptureContextKey = UsageAccountResolver.CaptureContextKey(groupKey, revision),
                TenantId = _Tenant, HostId = _AdmiralHostId, Runtime = login.Runtime, Provider = provider, AccountKey = accountKey,
                LastGoodStatus = UsageSnapshotStatusEnum.Ok, LastGoodSnapshotId = snapshot.Id, LastGoodCapturedUtc = captured, LastGoodReceivedUtc = captured,
                LastGoodWindowsJson = snapshot.WindowsJson, RequestedIntervalSeconds = 900, EffectiveIntervalSeconds = 900
            };

            List<string> captainIds = new List<string>();
            foreach (string name in captainNames)
            {
                Captain captain = _Captains[name];
                captainIds.Add(captain.Id);
                await _Db.UsageMemberships.CreateAsync(new UsageAccountMembership
                {
                    TenantId = _Tenant, CaptainId = captain.Id, HostId = _AdmiralHostId, Runtime = login.Runtime, Provider = provider, AccountKey = accountKey,
                    ConfigurationRevision = revision, EffectiveFromUtc = _Now.AddDays(-12)
                }).ConfigureAwait(false);
            }
            await _Db.UsageSnapshots.CreateWithLatestStateAsync(snapshot, captainIds, state).ConfigureAwait(false);
        }

        private async Task<Employee> SeedEmployeeAsync()
        {
            Employee employee = new Employee("Subscription Engineer", "employee.worker");
            employee.TenantId = _Tenant;
            employee.UserId = _User;
            employee.Description = "A Build employee that prefers the foundation and personal Claude Code logins, then any Claude Code captain, by lowest usage.";
            employee.SelectionStrategy = CaptainSelectionStrategyEnum.MostRemainingAllowance;
            employee.CaptainPriorities = new List<EmployeeCaptainPriority>
            {
                new EmployeeCaptainPriority { LoginId = _Logins["foundation"].Id },
                new EmployeeCaptainPriority { LoginId = _Logins["personal"].Id },
                new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.ClaudeCode }
            };
            employee.Duties = new List<DutyEnum> { DutyEnum.Build };
            // The revision holds the text of the template. Without it, the first start of the Admiral would record a change.
            PromptTemplate? template = await _Db.PromptTemplates.ReadByNameAsync(employee.PromptTemplateName).ConfigureAwait(false);
            return await _Db.Employees.CreateAsync(employee, new EmployeeRevision(employee, EmployeeRevisionOriginEnum.Person, template?.Content), null).ConfigureAwait(false);
        }

        private async Task SeedPipelineAsync(Employee worker)
        {
            Pipeline pipeline = new Pipeline("Spread across logins");
            pipeline.TenantId = _Tenant;
            pipeline.UserId = _User;
            pipeline.Description = "Build on Claude Code captains chosen by login priority and lowest usage, then Judge on whichever Codex login has the most allowance left.";
            pipeline.Stages = new List<PipelineStage>
            {
                new PipelineStage(1, worker.Name) { EmployeeId = worker.Id, Duty = DutyEnum.Build, Description = "Implement on the preferred Claude Code logins" },
                new PipelineStage(2, BuiltInEmployeeNames.CodeReviewer)
                {
                    Description = "Review on the lowest-usage Codex login",
                    RequiresReview = true,
                    CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.Codex, Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance }
                }
            };
            await _Db.Pipelines.CreateAsync(pipeline).ConfigureAwait(false);
        }

        private async Task SeedSelectionHistoryAsync(Vessel vessel, Employee employee)
        {
            Voyage voyage = new Voyage("Spread work across Claude Code logins", "Each mission shows a different captain target or selection strategy.");
            voyage.TenantId = _Tenant;
            voyage.UserId = _User;
            voyage.Status = VoyageStatusEnum.Complete;
            voyage.CreatedUtc = _Now.AddHours(-8);
            voyage = await _Db.Voyages.CreateAsync(voyage).ConfigureAwait(false);

            string[] claude = new string[] { "claude-personal", "claude-foundation", "claude-work" };

            // Lowest usage of a runtime, asked for by the mission: the personal login has the most allowance left.
            await SeedDecisionAsync(voyage, vessel, "Rotate the API tokens in the payments client", BuiltInEmployeeNames.SoftwareEngineer, 470,
                new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.ClaudeCode, Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance },
                CaptainTargetSourceEnum.Mission, CaptainSelectionStrategyEnum.MostRemainingAllowance, CaptainTargetSourceEnum.Mission, "RequestedTarget", claude, "claude-personal").ConfigureAwait(false);

            // First available of a runtime, strategy from the server setting.
            await SeedDecisionAsync(voyage, vessel, "Fix the flaky inventory sync test", BuiltInEmployeeNames.SoftwareEngineer, 420,
                new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.ClaudeCode },
                CaptainTargetSourceEnum.Mission, CaptainSelectionStrategyEnum.FirstAvailable, CaptainTargetSourceEnum.Server, "RequestedTarget", claude, "claude-foundation").ConfigureAwait(false);

            // Drain: the voyage assignment uses up the login closest to its limit first.
            await SeedDecisionAsync(voyage, vessel, "Tidy the logging configuration", BuiltInEmployeeNames.SoftwareEngineer, 360,
                new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.ClaudeCode, Strategy = CaptainSelectionStrategyEnum.MostUsedAllowance },
                CaptainTargetSourceEnum.Voyage, CaptainSelectionStrategyEnum.MostUsedAllowance, CaptainTargetSourceEnum.Voyage, "RequestedTarget", claude, "claude-work").ConfigureAwait(false);

            // A specific login, strict: wait for it rather than fall back.
            await SeedDecisionAsync(voyage, vessel, "Update the foundation grant report export", BuiltInEmployeeNames.SoftwareEngineer, 300,
                new CaptainTarget { Kind = CaptainTargetKindEnum.Login, LoginId = _Logins["foundation"].Id, Strict = true },
                CaptainTargetSourceEnum.Mission, CaptainSelectionStrategyEnum.FirstAvailable, CaptainTargetSourceEnum.Server, "RequestedTarget", new string[] { "claude-foundation" }, "claude-foundation").ConfigureAwait(false);

            // Employee priorities with the employee's lowest-usage strategy: the first priority (foundation) wins.
            await SeedDecisionAsync(voyage, vessel, "Add pagination to the refunds list", employee.Name, 240,
                null, null, CaptainSelectionStrategyEnum.MostRemainingAllowance, CaptainTargetSourceEnum.Employee, "EmployeePriority1", claude, "claude-foundation").ConfigureAwait(false);

            // The pipeline's Judge stage: lowest-usage Codex, the subscription login ranks ahead of the API key.
            await SeedDecisionAsync(voyage, vessel, "Check the pagination of the refunds list", BuiltInEmployeeNames.CodeReviewer, 180,
                new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.Codex, Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance },
                CaptainTargetSourceEnum.Stage, CaptainSelectionStrategyEnum.MostRemainingAllowance, CaptainTargetSourceEnum.Stage, "RequestedTarget",
                new string[] { "codex-a-judge", "codex-key-judge" }, "codex-a-judge").ConfigureAwait(false);
        }

        private async Task SeedDecisionAsync(Voyage voyage, Vessel vessel, string title, string employee, int minutesAgo, CaptainTarget? target,
            CaptainTargetSourceEnum? targetSource, CaptainSelectionStrategyEnum strategy, CaptainTargetSourceEnum strategySource, string bucket,
            string[] candidateNames, string selectedName)
        {
            Captain selected = _Captains[selectedName];
            Mission mission = new Mission(title, title + ".");
            mission.TenantId = _Tenant;
            mission.UserId = _User;
            mission.VoyageId = voyage.Id;
            mission.VesselId = vessel.Id;
            mission.EmployeeName = employee;
            mission.CaptainId = selected.Id;
            mission.Tier = selected.Tier;
            if (targetSource == CaptainTargetSourceEnum.Mission || targetSource == CaptainTargetSourceEnum.Voyage || targetSource == CaptainTargetSourceEnum.Stage)
            {
                mission.CaptainTarget = target;
                mission.CaptainTargetSource = targetSource;
            }
            mission.Status = MissionStatusEnum.Complete;
            mission.CreatedUtc = _Now.AddMinutes(-minutesAgo - 2);
            mission.StartedUtc = _Now.AddMinutes(-minutesAgo);
            mission.CompletedUtc = _Now.AddMinutes(-minutesAgo + 40);
            mission.BranchName = "armada/demo/" + title.ToLowerInvariant().Replace(' ', '-').Replace(":", "");
            mission.LastUpdateUtc = mission.CompletedUtc.Value;
            mission = await _Db.Missions.CreateAsync(mission).ConfigureAwait(false);

            UsageSelectionSettings settings = new UsageSelectionSettings { Strategy = CaptainSelectionStrategyEnum.FirstAvailable };
            CaptainSelectionRecordSet records = new CaptainSelectionRecordSet();
            records.Policy = CaptainSelectionPolicyRevision.FromSettings(_Tenant, settings);
            CaptainSelectionDecision decision = records.Decision;
            DateTime evaluated = _Now.AddMinutes(-minutesAgo).AddSeconds(-5);
            string selectedLoginKey = LoginKeyOf(selected);
            double? selectedAvailable = _AvailablePercent.TryGetValue(selectedLoginKey, out double available) ? available : (double?)null;

            decision.TenantId = _Tenant;
            decision.UserId = _User;
            decision.MissionId = mission.Id;
            decision.VoyageId = voyage.Id;
            decision.Mode = UsageSelectionModeEnum.Observe;
            decision.PolicyRevisionId = records.Policy.Id;
            decision.Outcome = CaptainSelectionOutcomes.Admitted;
            decision.Trigger = "Dispatch";
            decision.ExecutionAttemptId = decision.Id;
            decision.SelectedCaptainId = selected.Id;
            decision.SelectedProvider = ProviderOf(selected);
            decision.SelectedModel = selected.Model;
            decision.HypotheticalCaptainId = selected.Id;
            decision.HypotheticalOutcome = CaptainSelectionOutcomes.Selected;
            decision.AlgorithmVersion = UsageSelectionPolicy.AlgorithmVersion;
            decision.EvidenceFingerprint = Guid.NewGuid().ToString("N");
            decision.EvaluatedUtc = evaluated;
            decision.PrimaryReasonCode = strategy == CaptainSelectionStrategyEnum.FirstAvailable ? UsageSelectionReasonCodes.SelectedByRouting : UsageSelectionReasonCodes.SelectedForHeadroom;
            decision.CandidateCount = candidateNames.Length;
            decision.Target = target;
            decision.TargetSource = targetSource;
            decision.EffectiveStrategy = strategy;
            decision.StrategySource = strategySource;
            decision.SelectedLoginId = selected.LoginId;
            decision.SelectedBand = Band(selectedAvailable);
            decision.SelectedAvailablePercent = selectedAvailable;
            decision.SelectedRoutingBucket = bucket;

            int rank = 2;
            foreach (string name in candidateNames)
            {
                Captain captain = _Captains[name];
                string loginKey = LoginKeyOf(captain);
                RuntimeLogin login = _Logins[loginKey];
                double? percent = _AvailablePercent.TryGetValue(loginKey, out double value) ? value : (double?)null;
                bool chosen = ReferenceEquals(captain, selected) || captain.Id == selected.Id;
                CaptainSelectionCandidateRecord candidate = new CaptainSelectionCandidateRecord
                {
                    TenantId = _Tenant, UserId = _User, DecisionId = decision.Id, CaptainId = captain.Id, CaptainName = captain.Name,
                    ConfiguredModel = captain.Model, Provider = ProviderOf(captain), Runtime = captain.Runtime.ToString(), HostId = _AdmiralHostId,
                    AccountKey = percent.HasValue ? "demo-" + login.Id : null, LoginId = login.Id, Rank = chosen ? 1 : rank++, Capacity = 1,
                    Eligible = true, Band = Band(percent), AvailablePercent = percent, EvidenceCapturedUtc = percent.HasValue ? evaluated.AddMinutes(-4) : (DateTime?)null,
                    PrimaryReasonCode = login.Mode == RuntimeLoginModeEnum.ApiKey ? UsageSelectionReasonCodes.ApiKeyLogin : UsageSelectionReasonCodes.SufficientHeadroom,
                    LossReasonCode = chosen ? null : LossReason(strategy, bucket, login, percent, selectedAvailable), CurrentCaptainExists = true
                };
                records.Candidates.Add(candidate);
                if (percent.HasValue)
                {
                    records.Windows.Add(new CaptainSelectionWindowRecord
                    {
                        TenantId = _Tenant, UserId = _User, DecisionId = decision.Id, CandidateId = candidate.Id, SnapshotId = "demo-snapshot",
                        WindowKey = "binding", WindowName = "binding", Generation = UsageBudgetIdentity.ContinuousGeneration, UsedPercent = 100 - percent.Value,
                        ReservePercent = settings.ReservePercent, Model = captain.Model, Applicable = true, CapturedUtc = evaluated.AddMinutes(-4)
                    });
                }
                records.Reasons.Add(new CaptainSelectionReason
                {
                    TenantId = _Tenant, UserId = _User, DecisionId = decision.Id, CandidateId = candidate.Id, ReasonCode = candidate.LossReasonCode ?? decision.PrimaryReasonCode,
                    AvailablePercent = percent
                });
            }
            await _Db.CaptainSelections.CreateDecisionAsync(records).ConfigureAwait(false);
        }

        private string LoginKeyOf(Captain captain)
        {
            foreach (KeyValuePair<string, RuntimeLogin> kvp in _Logins)
                if (kvp.Value.Id == captain.LoginId) return kvp.Key;
            throw new InvalidOperationException("Captain " + captain.Name + " is not bound to a demo login.");
        }

        private static string ProviderOf(Captain captain)
        {
            return captain.Runtime == AgentRuntimeEnum.Codex ? "openai" : (captain.Runtime == AgentRuntimeEnum.ClaudeCode ? "anthropic" : "google");
        }

        private static UsageSelectionBandEnum Band(double? available)
        {
            if (!available.HasValue) return UsageSelectionBandEnum.Unknown;
            if (available.Value >= 30) return UsageSelectionBandEnum.Comfortable;
            if (available.Value >= 5) return UsageSelectionBandEnum.Constrained;
            return UsageSelectionBandEnum.Blocked;
        }

        private static string LossReason(CaptainSelectionStrategyEnum strategy, string bucket, RuntimeLogin login, double? percent, double? winner)
        {
            if (bucket.StartsWith("EmployeePriority", StringComparison.Ordinal)) return UsageSelectionReasonCodes.LowerRoutingPreference;
            if (login.Mode == RuntimeLoginModeEnum.ApiKey) return UsageSelectionReasonCodes.ApiKeyRankedAfterSubscription;
            if (strategy == CaptainSelectionStrategyEnum.FirstAvailable || !percent.HasValue || !winner.HasValue) return UsageSelectionReasonCodes.TieBreak;
            return strategy == CaptainSelectionStrategyEnum.MostUsedAllowance ? UsageSelectionReasonCodes.MoreRemainingAllowance : UsageSelectionReasonCodes.LessRemainingAllowance;
        }

        #endregion
    }
}
