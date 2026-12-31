namespace Armada.Core.Services.Triggers
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Chat;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;

    /// <summary>
    /// Triggers as a person manages them (AG-5.7, AG-5.8): create, change, delete, list, test, and read their fires. Only a
    /// person changes a trigger; an employee that wants one asks through a proposal, because the trigger's authority is part
    /// of that employee's own. A Webhook or GitHub trigger gets a signing secret in the vault, shown once when it is made or
    /// rotated. Thread safe.
    /// </summary>
    public sealed class TriggerService
    {
        #region Public-Members

        /// <summary>
        /// The longest filter.
        /// </summary>
        public const int MaxFilterLength = 256;

        /// <summary>
        /// The longest sample payload of a test.
        /// </summary>
        public const int MaxTestPayloadLength = TriggerReceiver.MaxBodyBytes;

        #endregion

        #region Private-Members

        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        private readonly DatabaseDriver _Database;
        private readonly ISecretStore _Secrets;
        private readonly ArmadaSettings _Settings;
        private readonly TriggerReceiver _Receiver;
        private readonly TriggerDispatcher _Dispatcher;
        private readonly TriggerIntake? _Intake;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="secrets">Secret store.</param>
        /// <param name="settings">Settings, for hosted mode.</param>
        /// <param name="receiver">Receiver, for a test that fires.</param>
        /// <param name="dispatcher">Dispatcher, for a test that fires.</param>
        /// <param name="intake">Intake rules, for what a test would write, or null.</param>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        public TriggerService(DatabaseDriver database, ISecretStore secrets, ArmadaSettings settings, TriggerReceiver receiver, TriggerDispatcher dispatcher, TriggerIntake? intake = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Secrets = secrets ?? throw new ArgumentNullException(nameof(secrets));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Receiver = receiver ?? throw new ArgumentNullException(nameof(receiver));
            _Dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
            _Intake = intake;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// One page of the triggers the caller may see.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">The caller or query is null.</exception>
        public Task<EnumerationResult<Trigger>> EnumerateAsync(AuthContext caller, EnumerationQuery query, TriggerCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            return _Database.Triggers.EnumerateAsync(query, Scope(caller), criteria, token);
        }

        /// <summary>
        /// Read a trigger by id or name.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="idOrName">Id (trg_) or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trigger, or null.</returns>
        /// <exception cref="ArgumentNullException">The caller is null.</exception>
        public async Task<Trigger?> ReadAsync(AuthContext caller, string? idOrName, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrWhiteSpace(idOrName)) return null;
            string key = idOrName.Trim();
            string? tenant = Scope(caller);
            if (key.StartsWith(Constants.TriggerIdPrefix, StringComparison.Ordinal))
            {
                Trigger? byId = tenant == null ? await _Database.Triggers.ReadByIdAsync(key, token).ConfigureAwait(false) : await _Database.Triggers.ReadAsync(tenant, key, token).ConfigureAwait(false);
                if (byId != null) return byId;
            }

            return String.IsNullOrEmpty(caller.TenantId) ? null : await _Database.Triggers.ReadByNameAsync(caller.TenantId, key, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Create a trigger. A Webhook or GitHub trigger gets a signing secret, returned this once.
        /// </summary>
        /// <param name="caller">A person, admin of the tenant.</param>
        /// <param name="request">The trigger.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trigger and its secret.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">A value is missing or wrong.</exception>
        /// <exception cref="TriggerRefusedException">The caller may not, or the employee lacks the authority named.</exception>
        /// <exception cref="DuplicateEntityException">The tenant has a trigger of that name.</exception>
        /// <exception cref="TenantLimitExceededException">The tenant is at its limit of triggers.</exception>
        public async Task<TriggerWriteResult> CreateAsync(AuthContext caller, TriggerWriteRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            EnsurePerson(caller);
            if (request.Kind == null) throw new ArgumentException("Kind is required: Webhook, Event, GitHub or Chat.", nameof(request));
            if (request.TargetKind == null) throw new ArgumentException("TargetKind is required: StandingOrder, Employee, Pipeline or IntakeRule.", nameof(request));
            await TenantEntitlementGuard.EnsureCanCreateAsync(_Database, caller.TenantId, TenantLimitKindEnum.Triggers, token).ConfigureAwait(false);

            Trigger trigger = new Trigger
            {
                TenantId = caller.TenantId!,
                Kind = request.Kind.Value,
                TargetKind = request.TargetKind.Value,
                CreatedByUserId = caller.UserId,
                UpdatedByUserId = caller.UserId
            };
            await ApplyAsync(trigger, request, token).ConfigureAwait(false);

            string? value = null;
            if (trigger.TakesDeliveries)
            {
                value = NewSecretValue();
                Secret secret = await _Secrets.CreateAsync(trigger.TenantId, SecretName(trigger), SecretKindEnum.WebhookSecret, value, "Signing secret of trigger " + trigger.Name, caller.UserId, token).ConfigureAwait(false);
                trigger.SecretId = secret.Id;
            }

            try
            {
                trigger = await _Database.Triggers.CreateAsync(trigger, token).ConfigureAwait(false);
            }
            catch
            {
                if (trigger.SecretId != null) await _Secrets.DeleteAsync(trigger.TenantId, trigger.SecretId, CancellationToken.None).ConfigureAwait(false);
                throw;
            }

            trigger.HasSigningSecret = trigger.SecretId != null;
            return new TriggerWriteResult { Trigger = trigger, SigningSecret = value };
        }

        /// <summary>
        /// Change a trigger; a field left out is kept. RotateSecret replaces the signing secret and returns the new one once.
        /// </summary>
        /// <param name="caller">A person, admin of the tenant.</param>
        /// <param name="idOrName">Id or name.</param>
        /// <param name="request">What changes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trigger, and its new secret when rotated; null when it does not exist.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">A value is wrong, or the kind would change.</exception>
        /// <exception cref="TriggerRefusedException">The caller may not, or the employee lacks the authority named.</exception>
        public async Task<TriggerWriteResult?> UpdateAsync(AuthContext caller, string idOrName, TriggerWriteRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            EnsurePerson(caller);
            Trigger? trigger = await ReadAsync(caller, idOrName, token).ConfigureAwait(false);
            if (trigger == null) return null;
            if (request.Kind != null && request.Kind.Value != trigger.Kind) throw new ArgumentException("The kind of a trigger does not change. Create another trigger.", nameof(request));
            if (request.TargetKind != null) trigger.TargetKind = request.TargetKind.Value;
            await ApplyAsync(trigger, request, token).ConfigureAwait(false);
            trigger.UpdatedByUserId = caller.UserId;
            trigger.LastUpdateUtc = DateTime.UtcNow;

            string? value = null;
            if (request.RotateSecret)
            {
                if (!trigger.TakesDeliveries) throw new ArgumentException("An " + (trigger.Kind == TriggerKindEnum.Event ? "Event" : "Chat") + " trigger has no signing secret.", nameof(request));
                value = NewSecretValue();
                Secret? existing = trigger.SecretId == null ? null : await _Secrets.ReadAsync(trigger.TenantId, trigger.SecretId, token).ConfigureAwait(false);
                if (existing != null) await _Secrets.UpdateAsync(existing, null, null, value, caller.UserId, token).ConfigureAwait(false);
                else trigger.SecretId = (await _Secrets.CreateAsync(trigger.TenantId, SecretName(trigger), SecretKindEnum.WebhookSecret, value, "Signing secret of trigger " + trigger.Name, caller.UserId, token).ConfigureAwait(false)).Id;
            }

            trigger = await _Database.Triggers.UpdateAsync(trigger, token).ConfigureAwait(false);
            return new TriggerWriteResult { Trigger = trigger, SigningSecret = value };
        }

        /// <summary>
        /// Delete a trigger and its signing secret. Its fires stay.
        /// </summary>
        /// <param name="caller">A person, admin of the tenant.</param>
        /// <param name="idOrName">Id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was deleted.</returns>
        /// <exception cref="ArgumentNullException">The caller is null.</exception>
        /// <exception cref="TriggerRefusedException">The caller may not.</exception>
        public async Task<bool> DeleteAsync(AuthContext caller, string idOrName, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            EnsurePerson(caller);
            Trigger? trigger = await ReadAsync(caller, idOrName, token).ConfigureAwait(false);
            if (trigger == null) return false;
            bool deleted = await _Database.Triggers.DeleteAsync(trigger.TenantId, trigger.Id, token).ConfigureAwait(false);
            if (deleted && trigger.SecretId != null) await _Secrets.DeleteAsync(trigger.TenantId, trigger.SecretId, token).ConfigureAwait(false);
            return deleted;
        }

        /// <summary>
        /// Test a trigger with a sample payload: say what it would start, for which employee and with which authority. It
        /// fires only when the request says Fire, and then skips the signature, rate and replay checks.
        /// </summary>
        /// <param name="caller">A person, admin of the tenant.</param>
        /// <param name="idOrName">Id or name.</param>
        /// <param name="request">The sample.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result, or null when the trigger does not exist.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">The sample is missing or too large.</exception>
        /// <exception cref="TriggerRefusedException">The caller may not.</exception>
        public async Task<TriggerTestResult?> TestAsync(AuthContext caller, string idOrName, TriggerTestRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            EnsurePerson(caller);
            Trigger? trigger = await ReadAsync(caller, idOrName, token).ConfigureAwait(false);
            if (trigger == null) return null;
            string payload = request.Payload ?? "";
            if (Encoding.UTF8.GetByteCount(payload) > MaxTestPayloadLength) throw new ArgumentException("The sample is larger than 256 KiB.", nameof(request));

            TriggerDelivery delivery = Read(trigger, request.EventName, payload);
            Employee? employee = String.IsNullOrEmpty(trigger.EmployeeId) ? null : await _Database.Employees.ReadAsync(trigger.TenantId, trigger.EmployeeId, token).ConfigureAwait(false);
            TriggerTestResult result = new TriggerTestResult
            {
                TriggerId = trigger.Id,
                EmployeeId = employee?.Id,
                EmployeeName = employee?.Name,
                AuthorityKinds = trigger.AuthorityKinds.ToList(),
                Delivered = Digest(trigger, delivery)
            };

            if (delivery.IgnoredBecause != null)
            {
                result.Outcome = TriggerFireOutcomeEnum.Ignored;
                result.Explanation = "Nothing would start: " + delivery.IgnoredBecause;
                return result;
            }

            result.Outcome = trigger.Enabled ? TriggerFireOutcomeEnum.Accepted : TriggerFireOutcomeEnum.Disabled;
            result.WouldStart = WouldStart(trigger);
            if (trigger.TargetKind == TriggerTargetKindEnum.IntakeRule && trigger.IntakeAction == TriggerIntakeActionEnum.CreateObjective && delivery.SourceType != null)
            {
                TriggerIntake.Map(trigger, delivery.Labels, out ObjectiveKindEnum? kind, out ObjectivePriorityEnum? priority);
                result.ObjectiveSourceId = delivery.SourceId;
                result.ObjectiveTitle = delivery.Title;
                result.ObjectiveKind = kind;
                result.ObjectivePriority = priority;
            }

            if (result.WouldStart == TriggerStartKindEnum.Voyage && !String.IsNullOrEmpty(trigger.WorkEmployeeId))
                result.WorkEmployeeName = (await _Database.Employees.ReadAsync(trigger.TenantId, trigger.WorkEmployeeId, token).ConfigureAwait(false))?.Name;
            result.Explanation = Explain(trigger, employee, result);
            if (request.Fire && trigger.Enabled)
            {
                TriggerReceipt receipt = await _Receiver.ReceiveTestAsync(trigger, delivery, payload, token).ConfigureAwait(false);
                TriggerFire? fire = receipt.FireId == null ? null : await _Database.TriggerFires.ReadAsync(trigger.TenantId, receipt.FireId, token).ConfigureAwait(false);
                if (fire != null) result.Fire = await _Dispatcher.StartNowAsync(fire, token).ConfigureAwait(false);
            }

            return result;
        }

        /// <summary>
        /// One page of the fires the caller may see, without payloads.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">The caller or query is null.</exception>
        public Task<EnumerationResult<TriggerFire>> EnumerateFiresAsync(AuthContext caller, EnumerationQuery query, TriggerCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            return _Database.TriggerFires.EnumerateAsync(query, Scope(caller), criteria, token);
        }

        /// <summary>
        /// Read a fire with its payload, which is outside text.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Fire id (tfr_).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The fire, or null.</returns>
        /// <exception cref="ArgumentNullException">The caller is null.</exception>
        public async Task<TriggerFire?> ReadFireAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrWhiteSpace(id) || String.IsNullOrEmpty(caller.TenantId)) return null;
            return await _Database.TriggerFires.ReadAsync(caller.TenantId, id.Trim(), token).ConfigureAwait(false);
        }

        /// <summary>
        /// The triggers that need a person's attention, for the doctor: a Webhook or GitHub trigger without a signing secret,
        /// and a trigger whose last deliveries were all refused.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One line per problem.</returns>
        public async Task<List<string>> FindProblemsAsync(string? tenantId, CancellationToken token = default)
        {
            List<string> problems = new List<string>();
            EnumerationQuery query = new EnumerationQuery { MaxResults = 1000 };
            EnumerationResult<Trigger> page = await _Database.Triggers.EnumerateAsync(query, tenantId, new TriggerCriteria { Enabled = true }, token).ConfigureAwait(false);
            foreach (Trigger trigger in page.Objects)
            {
                if (trigger.TakesDeliveries && !trigger.HasSigningSecret)
                {
                    problems.Add(trigger.Name + " (" + trigger.Id + ") has no signing secret: every delivery is refused. Rotate its secret.");
                    continue;
                }

                List<TriggerFire> recent = await _Database.TriggerFires.EnumerateRecentAsync(trigger.Id, 5, token).ConfigureAwait(false);
                if (recent.Count >= 3 && recent.All(f => f.Outcome == TriggerFireOutcomeEnum.BadSignature || f.Outcome == TriggerFireOutcomeEnum.TooLarge || f.Outcome == TriggerFireOutcomeEnum.RateLimited))
                    problems.Add(trigger.Name + " (" + trigger.Id + ") refused its last " + recent.Count + " deliveries (" + recent[0].Outcome + "). Check the sender's secret and payload.");
                else if (recent.Count >= 3 && recent.All(f => f.Result == TriggerFireResultEnum.Failed))
                    problems.Add(trigger.Name + " (" + trigger.Id + ") could not start its last " + recent.Count + " fires: " + recent[0].ResultMessage);
            }

            return problems;
        }

        #endregion

        #region Private-Methods

        // What the employee would read: the digest of a batch with this one delivery.
        private static string Digest(Trigger trigger, TriggerDelivery delivery)
        {
            TriggerFire sample = new TriggerFire
            {
                Id = "sample", TriggerId = trigger.Id, EventName = delivery.EventName, Action = delivery.Action, SourceId = delivery.SourceId, Summary = delivery.Summary
            };
            return TriggerDigest.Render(trigger, new[] { sample }, new Dictionary<string, TriggerDelivery>(StringComparer.Ordinal) { [sample.Id] = delivery });
        }


        private string? Scope(AuthContext caller)
        {
            return caller.IsAdmin && !_Settings.HostedMode ? null : caller.TenantId ?? "";
        }

        private static void EnsurePerson(AuthContext caller)
        {
            if (CallerKinds.IsRun(caller))
                throw new TriggerRefusedException(ActRefusal.PersonOnly, 403, "Only a person creates or changes a trigger: what it starts runs with part of an employee's authority. Propose it instead.");
            if (caller.CredentialKind.HasValue && caller.CredentialKind.Value != CredentialKindEnum.Session)
                throw new TriggerRefusedException(ActRefusal.PersonOnly, 403, "Only a signed-in person creates, changes, tests or deletes a trigger. No token can: sign in to Armada and do it there.");
            if (!caller.IsAdmin && !caller.IsTenantAdmin)
                throw new TriggerRefusedException("Forbidden", 403, "Only an admin of the tenant manages triggers.");
            if (String.IsNullOrEmpty(caller.TenantId)) throw new TriggerRefusedException("Forbidden", 403, "The caller has no tenant.");
        }

        private async Task ApplyAsync(Trigger trigger, TriggerWriteRequest request, CancellationToken token)
        {
            if (request.Name != null)
            {
                string name = request.Name.Trim();
                if (name.Length == 0 || name.Length > Trigger.MaxNameLength) throw new ArgumentException("Name is required, at most " + Trigger.MaxNameLength + " characters.", nameof(request));
                trigger.Name = name;
            }

            if (String.IsNullOrEmpty(trigger.Name)) throw new ArgumentException("Name is required.", nameof(request));
            if (request.Enabled != null) trigger.Enabled = request.Enabled.Value;
            if (request.Employee != null)
            {
                string key = request.Employee.Trim();
                Employee? employee = await _Database.Employees.ReadAsync(trigger.TenantId, key, token).ConfigureAwait(false)
                    ?? await EmployeeNameLookup.ReadAsync(_Database, trigger.TenantId, key, token).ConfigureAwait(false);
                if (employee == null) throw new ArgumentException("No employee " + key + " in the tenant.", nameof(request));
                if (employee.Status == EmployeeStatusEnum.Retired) throw new ArgumentException("The employee " + employee.Name + " is retired.", nameof(request));
                string? remote = RemoteWakeRule.Refusal(employee);
                if (remote != null) throw new TriggerRefusedException(RemoteWakeRule.ErrorCode, 400, remote);
                trigger.EmployeeId = employee.Id;
            }

            if (request.StandingOrderId != null) trigger.StandingOrderId = Blank(request.StandingOrderId);
            if (trigger.TargetKind == TriggerTargetKindEnum.StandingOrder && trigger.StandingOrderId != null) await CheckOrderAsync(trigger, token).ConfigureAwait(false);
            if (String.IsNullOrEmpty(trigger.EmployeeId)) throw new ArgumentException("Employee is required: the trigger's work runs as that employee.", nameof(request));
            DispatchWorker work = new DispatchWorker(trigger.PipelineId, trigger.WorkEmployeeId, trigger.WorkDuty);
            bool namesWorker = work.Apply(request.Pipeline, request.WorkEmployee, request.WorkDuty);
            trigger.PipelineId = request.Pipeline != null && work.Pipeline != null ? await ResolvePipelineAsync(trigger.TenantId, request.Pipeline, token).ConfigureAwait(false) : work.Pipeline;
            trigger.WorkEmployeeId = work.Employee;
            trigger.WorkDuty = work.Duty;
            if (namesWorker)
            {
                // The work runs for the person who made the trigger, so that person must be able to reach the employee.
                Employee worker = await DispatchWorker.CheckAsync(_Database, trigger.TenantId, trigger.CreatedByUserId, trigger.EmployeeId, work.Employee, work.Duty, token).ConfigureAwait(false);
                if (work.Employee != null) trigger.WorkEmployeeId = worker.Id;
            }

            if (request.VesselId != null)
            {
                string? vesselId = Blank(request.VesselId);
                if (vesselId != null && await _Database.Vessels.ReadAsync(trigger.TenantId, vesselId, token).ConfigureAwait(false) == null) throw new ArgumentException("No vessel " + vesselId + " in the tenant.", nameof(request));
                trigger.VesselId = vesselId;
            }

            if (request.IntakeAction != null) trigger.IntakeAction = request.IntakeAction;
            if (request.EventTypes != null) trigger.EventTypes = request.EventTypes.Select(e => (e ?? "").Trim()).Where(e => e.Length > 0).Distinct(StringComparer.Ordinal).ToList();
            if (request.Filter != null) trigger.Filter = Blank(request.Filter);
            await ApplyChatAsync(trigger, request, token).ConfigureAwait(false);
            if (request.LabelMappings != null) trigger.LabelMappings = request.LabelMappings.ToList();
            if (request.RatePerMinute != null) trigger.RatePerMinute = request.RatePerMinute.Value;
            if (request.AuthorityKinds != null) trigger.AuthorityKinds = request.AuthorityKinds.Distinct().ToList();
            Validate(trigger);

            if (trigger.AuthorityKinds.Count > 0)
            {
                List<AuthorityItem> held = await _Database.AuthorityItems.EnumerateHeldAsync(trigger.TenantId, trigger.EmployeeId, token).ConfigureAwait(false);
                List<AuthorityKindEnum> missing = trigger.AuthorityKinds.Where(k => !held.Any(i => i.Kind == k)).ToList();
                if (missing.Count > 0)
                    throw new TriggerRefusedException("AuthorityNotHeld", 400, "The employee does not hold " + String.Join(", ", missing) + ". A trigger names only part of the authority its employee holds. Give the employee the authority first, or leave the kind out: the work then asks a person before such an act.");
            }
        }

        // A Chat trigger reads a channel that an admin linked as an office, and under the rules of that link.
        private async Task ApplyChatAsync(Trigger trigger, TriggerWriteRequest request, CancellationToken token)
        {
            if (trigger.Kind != TriggerKindEnum.Chat)
            {
                if (!String.IsNullOrWhiteSpace(request.ChatLinkId) || !String.IsNullOrWhiteSpace(request.ChatSender)) throw new ArgumentException("ChatLinkId and ChatSender are for the kind Chat.", nameof(request));
                return;
            }

            if (request.ChatLinkId != null)
            {
                ChatLink? link = await ChatVoice.FindLinkAsync(_Database, trigger.TenantId, request.ChatLinkId, token).ConfigureAwait(false)
                    ?? throw new ArgumentException("No linked channel " + request.ChatLinkId + " in the tenant. List the chat links to see their ids; a name must be of one channel only.", nameof(request));
                if (link.Kind != ChatLinkKindEnum.Office || link.ChannelId == ChatLink.Direct) throw new ArgumentException("A Chat trigger takes the messages of a channel that is linked as an Office. Feeds, Needs You and direct messages start none.", nameof(request));
                trigger.ChatLinkId = link.Id;
            }

            if (String.IsNullOrEmpty(trigger.ChatLinkId)) throw new ArgumentException("ChatLinkId is required for a Chat trigger: the linked channel whose messages it takes.", nameof(request));
            if (request.ChatSender == null) return;
            string? sender = Blank(request.ChatSender);
            if (sender != null && sender.Length > MaxFilterLength) throw new ArgumentException("ChatSender has at most " + MaxFilterLength + " characters.", nameof(request));
            if (sender != null && sender.StartsWith(Constants.UserIdPrefix, StringComparison.Ordinal) && await _Database.Users.ReadAsync(trigger.TenantId, sender, token).ConfigureAwait(false) == null)
                throw new ArgumentException("No user " + sender + " in the tenant.", nameof(request));
            trigger.ChatSender = sender;
        }

        // The wake runs as the order's employee, whose authority the trigger narrows, so the two must be one employee.
        private async Task CheckOrderAsync(Trigger trigger, CancellationToken token)
        {
            StandingOrder? order = await _Database.StandingOrders.ReadAsync(trigger.StandingOrderId!, token).ConfigureAwait(false);
            if (order == null || !String.Equals(order.TenantId, trigger.TenantId, StringComparison.Ordinal))
                throw new ArgumentException("No standing order " + trigger.StandingOrderId + " in the tenant. List the standing orders to see their ids.", "StandingOrderId");
            if (String.IsNullOrEmpty(trigger.EmployeeId)) trigger.EmployeeId = order.EmployeeId;
            if (!String.Equals(trigger.EmployeeId, order.EmployeeId, StringComparison.Ordinal))
                throw new ArgumentException("Standing order " + order.Id + " belongs to another employee (" + order.EmployeeId + "). Name that employee, or leave Employee out.", "StandingOrderId");
        }

        private static void Validate(Trigger trigger)
        {
            switch (trigger.TargetKind)
            {
                case TriggerTargetKindEnum.StandingOrder:
                    if (String.IsNullOrEmpty(trigger.StandingOrderId)) throw new ArgumentException("StandingOrderId is required for a StandingOrder target.");
                    break;
                case TriggerTargetKindEnum.Pipeline:
                    if ((String.IsNullOrEmpty(trigger.PipelineId) && String.IsNullOrEmpty(trigger.WorkEmployeeId) && !trigger.WorkDuty.HasValue) || String.IsNullOrEmpty(trigger.VesselId))
                        throw new ArgumentException("A Pipeline target needs VesselId, and a Pipeline, a WorkEmployee or a WorkDuty.");
                    break;
                case TriggerTargetKindEnum.IntakeRule:
                    if (trigger.IntakeAction == null) trigger.IntakeAction = TriggerIntakeActionEnum.CreateObjective;
                    if (trigger.IntakeAction == TriggerIntakeActionEnum.CreateObjective && trigger.Kind != TriggerKindEnum.GitHub)
                        throw new ArgumentException("An intake rule that creates objectives takes GitHub deliveries: only they name an issue or pull request.");
                    break;
            }

            if (trigger.TargetKind != TriggerTargetKindEnum.IntakeRule) trigger.IntakeAction = null;
            if (trigger.Kind == TriggerKindEnum.Event && trigger.EventTypes.Count == 0) throw new ArgumentException("EventTypes is required for an Event trigger, for example mission.failed or pool.*.");
            if (trigger.EventTypes.Count > Trigger.MaxEventTypes) throw new ArgumentException("EventTypes has at most " + Trigger.MaxEventTypes + " entries.");
            if (trigger.EventTypes.Any(e => e.Length > 128)) throw new ArgumentException("An event type has at most 128 characters.");
            if (trigger.Kind == TriggerKindEnum.GitHub)
            {
                string? unknown = trigger.EventTypes.FirstOrDefault(e => !TriggerDeliveryReader.GitHubEvents.Contains(e, StringComparer.Ordinal));
                if (unknown != null) throw new ArgumentException("A GitHub trigger takes " + String.Join(", ", TriggerDeliveryReader.GitHubEvents) + "; not " + unknown + ".");
            }

            if (trigger.Kind == TriggerKindEnum.Webhook && trigger.EventTypes.Count > 0) throw new ArgumentException("A Webhook trigger takes every delivery and names no event types.");
            if (trigger.Kind == TriggerKindEnum.Chat && trigger.EventTypes.Count > 0) throw new ArgumentException("A Chat trigger takes messages and names no event types.");
            if (trigger.Kind == TriggerKindEnum.Chat && trigger.TargetKind == TriggerTargetKindEnum.Pipeline) throw new ArgumentException("A Chat trigger wakes an employee, which decides what to do. It dispatches no pipeline by itself.");
            if (trigger.Filter != null && trigger.Filter.Length > MaxFilterLength) throw new ArgumentException("Filter has at most " + MaxFilterLength + " characters.");
            if (trigger.LabelMappings.Count > Trigger.MaxLabelMappings) throw new ArgumentException("LabelMappings has at most " + Trigger.MaxLabelMappings + " entries.");
            foreach (TriggerLabelMapping mapping in trigger.LabelMappings)
            {
                mapping.Label = (mapping.Label ?? "").Trim();
                if (mapping.Label.Length == 0 || mapping.Label.Length > 128) throw new ArgumentException("A label mapping names a label of at most 128 characters.");
                if (mapping.Kind == null && mapping.Priority == null) throw new ArgumentException("The label mapping " + mapping.Label + " sets neither a kind nor a priority.");
            }

            if (trigger.RatePerMinute < 1 || trigger.RatePerMinute > Trigger.MaxRatePerMinute) throw new ArgumentException("RatePerMinute is from 1 to " + Trigger.MaxRatePerMinute + ".");
        }

        private async Task<string?> ResolvePipelineAsync(string tenantId, string pipeline, CancellationToken token)
        {
            string? key = Blank(pipeline);
            if (key == null) return null;
            Pipeline? found = key.StartsWith("ppl_", StringComparison.Ordinal)
                ? await _Database.Pipelines.ReadAsync(key, token).ConfigureAwait(false)
                : await _Database.Pipelines.ReadByNameAsync(tenantId, key, token).ConfigureAwait(false) ?? await _Database.Pipelines.ReadByNameAsync(key, token).ConfigureAwait(false);
            if (found == null || (found.TenantId != null && found.TenantId != tenantId && found.TenantId != Constants.SystemTenantId)) throw new ArgumentException("No pipeline " + key + ".");
            return found.Id;
        }

        private static TriggerDelivery Read(Trigger trigger, string? eventName, string payload)
        {
            byte[] body = Encoding.UTF8.GetBytes(payload);
            if (trigger.Kind == TriggerKindEnum.GitHub) return TriggerDeliveryReader.ReadGitHub(trigger, eventName, body);
            if (trigger.Kind == TriggerKindEnum.Event)
            {
                ArmadaEvent? sample = null;
                try
                {
                    sample = String.IsNullOrWhiteSpace(payload) ? null : JsonSerializer.Deserialize<ArmadaEvent>(payload, _Json);
                }
                catch (JsonException)
                {
                    sample = null;
                }

                sample ??= new ArmadaEvent(eventName ?? trigger.EventTypes.FirstOrDefault() ?? "event", "Sample event");
                if (!String.IsNullOrEmpty(eventName)) sample.EventType = eventName;
                sample.TenantId = trigger.TenantId;
                return TriggerDeliveryReader.ReadEvent(trigger, sample);
            }

            if (trigger.Kind == TriggerKindEnum.Chat)
            {
                return TriggerDeliveryReader.ReadChat(trigger, new ChatEvent
                {
                    Id = "sample", TenantId = trigger.TenantId, LinkId = trigger.ChatLinkId, Text = payload, AccountName = "Sample sender", AccountId = trigger.ChatSender,
                    UserId = trigger.ChatSender
                });
            }

            return TriggerDeliveryReader.ReadWebhook(body);
        }

        private static TriggerStartKindEnum WouldStart(Trigger trigger)
        {
            switch (trigger.TargetKind)
            {
                case TriggerTargetKindEnum.Pipeline: return TriggerStartKindEnum.Voyage;
                case TriggerTargetKindEnum.IntakeRule:
                    return trigger.IntakeAction == TriggerIntakeActionEnum.CreateObjective ? TriggerStartKindEnum.Objective
                        : trigger.IntakeAction == TriggerIntakeActionEnum.FileMessage ? TriggerStartKindEnum.Message : TriggerStartKindEnum.Wake;
                default: return TriggerStartKindEnum.Wake;
            }
        }

        private static string Explain(Trigger trigger, Employee? employee, TriggerTestResult result)
        {
            string who = employee == null ? "its employee, which no longer exists" : employee.Name;
            string authority = trigger.AuthorityKinds.Count == 0 ? "no authority of " + who : "only " + String.Join(", ", trigger.AuthorityKinds) + " of " + who + "'s authority";
            string what;
            switch (result.WouldStart)
            {
                case TriggerStartKindEnum.Voyage: what = "dispatch " + DispatchWorker.Describe(trigger.PipelineId, result.WorkEmployeeName ?? trigger.WorkEmployeeId, trigger.WorkDuty) + " on vessel " + trigger.VesselId + " as " + who; break;
                case TriggerStartKindEnum.Objective:
                    what = result.ObjectiveSourceId == null
                        ? "tell " + who + " about it (it names no issue or pull request, so no objective is written)"
                        : "create or update the objective for " + result.ObjectiveSourceId + (result.ObjectiveKind != null ? " as " + result.ObjectiveKind : "") + (result.ObjectivePriority != null ? " at " + result.ObjectivePriority : "") + " owned by " + who + ", and tell " + who;
                    break;
                case TriggerStartKindEnum.Message: what = "file a message for " + who; break;
                default: what = trigger.TargetKind == TriggerTargetKindEnum.StandingOrder ? "wake standing order " + trigger.StandingOrderId + " of " + who : "wake " + who; break;
            }

            string state = trigger.Enabled ? "It would " : "It is turned off; on, it would ";
            return state + what + ", with " + authority + ". Fires within " + (int)TriggerDispatcher.QuietPeriod.TotalSeconds + " seconds of each other start once, with one digest.";
        }

        private static string NewSecretValue()
        {
            return "whsec_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        }

        private static string SecretName(Trigger trigger)
        {
            return "trigger." + trigger.Id;
        }

        private static string? Blank(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        #endregion
    }
}
