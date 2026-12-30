namespace Armada.Core.Services.Push
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Channels;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Localization;
    using Armada.Core.Services.Releases;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Turns inbox-worthy occurrences into push notifications on the right users' active devices through an
    /// <see cref="IPushTransport"/> (the Expo Push Service in production).
    /// <para>
    /// The Admiral feeds it from the existing broadcast points (mission, voyage, captain, and deployment changes, CLI
    /// permission requests, and new Ask proposals); every hook only enqueues and returns at once, and a single background
    /// worker resolves recipients, applies categories, deduplication, and the per-user rate limit, sends in batches of
    /// at most 100 with retries and backoff on transient failures, and deactivates devices the push service reports as
    /// not registered (from tickets at once, from receipts on a later pass). A failure never reaches the operation that
    /// raised the occurrence.
    /// </para>
    /// <para>
    /// Recipients follow the inbox's visibility rules within the entity's tenant: Ask proposals go to the conversation's owner
    /// only; CLI permission requests, mission reviews, and deployment approvals go to the owner and the tenant's admins
    /// (users of the tenant with the tenant admin or global admin flag); failures, stalled captains, and finished
    /// voyages go to the owner, or to the tenant's admins when the entity has no active owner. Users of other tenants
    /// never receive a push about the entity.
    /// </para>
    /// </summary>
    public class PushNotificationService : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// Delay before the first retry of a transient send failure; doubled on each further attempt. Default 2 seconds.
        /// </summary>
        public TimeSpan RetryBaseDelay
        {
            get => _RetryBaseDelay;
            set => _RetryBaseDelay = value < TimeSpan.Zero ? TimeSpan.Zero : value;
        }

        /// <summary>
        /// Attempts per batch (the first try plus retries). Default 4, clamped to 1..10.
        /// </summary>
        public int MaxAttempts
        {
            get => _MaxAttempts;
            set => _MaxAttempts = value < 1 ? 1 : (value > 10 ? 10 : value);
        }

        /// <summary>
        /// Age a ticket must reach before its receipt is fetched (Expo recommends about 15 minutes). Default 15
        /// minutes.
        /// </summary>
        public TimeSpan ReceiptDelay
        {
            get => _ReceiptDelay;
            set => _ReceiptDelay = value < TimeSpan.Zero ? TimeSpan.Zero : value;
        }

        /// <summary>
        /// How often the background worker checks for due receipts. Default 1 minute.
        /// </summary>
        public TimeSpan ReceiptPollInterval
        {
            get => _ReceiptPollInterval;
            set => _ReceiptPollInterval = value < TimeSpan.FromMilliseconds(10) ? TimeSpan.FromMilliseconds(10) : value;
        }

        /// <summary>
        /// Translations of the push title and body, which the phone shows without starting the app. Null sends English.
        /// </summary>
        public Lazy<ServerMessageCatalog?>? Catalog { get; set; } = null;

        /// <summary>
        /// Each person's delivery preferences (AG-5.12), applied before a phone's own category switches. Null pushes as 1.8.0 did.
        /// </summary>
        public DeliveryPreferenceService? Preferences { get; set; } = null;

        /// <summary>
        /// Number of tickets whose receipt has not been checked yet.
        /// </summary>
        public int PendingReceiptCount => _PendingReceipts.Count;

        #endregion

        #region Private-Members

        private readonly string _Header = "[PushNotificationService] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly IPushTransport _Transport;
        private readonly TimeProvider _Time;
        private readonly Channel<PushOccurrence> _Queue;
        private readonly object _StateLock = new object();
        private readonly Dictionary<string, string> _NotifiedStates = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, DateTime> _Dedupe = new Dictionary<string, DateTime>(StringComparer.Ordinal);
        private readonly Dictionary<string, Queue<DateTime>> _RateWindows = new Dictionary<string, Queue<DateTime>>(StringComparer.Ordinal);
        private readonly Dictionary<string, PushPendingReceipt> _PendingReceipts = new Dictionary<string, PushPendingReceipt>(StringComparer.Ordinal);
        private readonly PushedEntities _Pushed = new PushedEntities();
        // The questions being pushed now. Their withdrawal waits for the push, or a phone could be told to clear it first.
        private readonly ConcurrentDictionary<string, TaskCompletionSource> _QuestionsInFlight = new ConcurrentDictionary<string, TaskCompletionSource>(StringComparer.Ordinal);
        private readonly object _IdleLock = new object();
        private int _InFlight = 0;
        private TaskCompletionSource<bool> _Idle = NewCompletedIdle();
        private CancellationTokenSource? _WorkerCts = null;
        private Task? _Worker = null;
        private Task? _ReceiptLoop = null;
        private TimeSpan _RetryBaseDelay = TimeSpan.FromSeconds(2);
        private int _MaxAttempts = 4;
        private TimeSpan _ReceiptDelay = TimeSpan.FromMinutes(15);
        private TimeSpan _ReceiptPollInterval = TimeSpan.FromMinutes(1);
        private bool _Disposed = false;

        private const int _QueueCapacity = 1000;
        private const int _MaxPendingReceipts = 10000;
        private const int _MaxTrackedStates = 20000;

        private static readonly HashSet<string> _ApprovalKinds = new HashSet<string>(StringComparer.Ordinal)
        {
            InboxItemKinds.Review, InboxItemKinds.DeploymentApproval, InboxItemKinds.Proposal, InboxItemKinds.CliPermission, InboxItemKinds.ReleaseApproval, InboxItemKinds.WakeAttention, InboxItemKinds.Escalation, InboxItemKinds.Question, InboxItemKinds.Dispute,
            InboxItemKinds.GuardFreeze, InboxItemKinds.LineageRenewal
        };

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate. Call <see cref="Start"/> to run the background worker.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings (Push and Permissions are read live).</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="transport">Push transport.</param>
        /// <param name="time">Clock for rate limiting, deduplication, and receipt ages; null uses the system clock.</param>
        public PushNotificationService(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging, IPushTransport transport, TimeProvider? time = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
            _Time = time ?? TimeProvider.System;
            BoundedChannelOptions options = new BoundedChannelOptions(_QueueCapacity);
            options.FullMode = BoundedChannelFullMode.DropOldest;
            options.SingleReader = true;
            options.SingleWriter = false;
            _Queue = Channel.CreateBounded<PushOccurrence>(options, dropped => OnDropped(dropped));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Start the background worker (idempotent).
        /// </summary>
        public void Start()
        {
            lock (_IdleLock)
            {
                if (_Worker != null || _Disposed) return;
                _WorkerCts = new CancellationTokenSource();
                CancellationToken token = _WorkerCts.Token;
                _Worker = Task.Run(() => RunWorkerAsync(token));
                _ReceiptLoop = Task.Run(() => RunReceiptLoopAsync(token));
            }
        }

        /// <summary>
        /// Stop the background worker. Queued occurrences that were not processed are dropped.
        /// </summary>
        /// <returns>A task.</returns>
        public async Task StopAsync()
        {
            CancellationTokenSource? cts;
            Task? worker;
            Task? receipts;
            lock (_IdleLock)
            {
                cts = _WorkerCts;
                worker = _Worker;
                receipts = _ReceiptLoop;
                _WorkerCts = null;
                _Worker = null;
                _ReceiptLoop = null;
            }

            if (cts == null) return;
            cts.Cancel();
            try { if (worker != null) await worker.ConfigureAwait(false); } catch (OperationCanceledException) { }
            try { if (receipts != null) await receipts.ConfigureAwait(false); } catch (OperationCanceledException) { }
            cts.Dispose();
        }

        /// <summary>
        /// Queue an occurrence for delivery. Never blocks and never throws; returns false when push is disabled or the
        /// occurrence has no tenant.
        /// </summary>
        /// <param name="occurrence">Occurrence.</param>
        /// <returns>True when queued.</returns>
        public bool Enqueue(PushOccurrence? occurrence)
        {
            try
            {
                if (occurrence == null || _Disposed) return false;
                if (!_Settings.Push.Enabled) return false;
                if (String.IsNullOrEmpty(occurrence.TenantId)) return false;
                lock (_IdleLock)
                {
                    if (_InFlight == 0) _Idle = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                    _InFlight++;
                }

                if (_Queue.Writer.TryWrite(occurrence)) return true;
                MarkDone();
                return false;
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not queue a push: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Wait until every queued occurrence has been processed.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        public Task WaitForIdleAsync(CancellationToken token = default)
        {
            Task idle;
            lock (_IdleLock) idle = _Idle.Task;
            return idle.WaitAsync(token);
        }

        /// <summary>
        /// Hook for a mission change: Review, LandingFailed, and Failed are announced once per entry into the status.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="status">Effective status when it differs from the mission's (a broadcast status override), or
        /// null.</param>
        public void OnMissionChanged(Mission? mission, MissionStatusEnum? status = null)
        {
            if (mission == null) return;
            PushOccurrence? occurrence = FromMission(mission, status);
            if (IsNewState("mission:" + mission.Id, occurrence?.Kind)) Enqueue(occurrence);
        }

        /// <summary>
        /// Hook for a voyage change: Complete and Failed are announced once.
        /// </summary>
        /// <param name="voyage">Voyage.</param>
        /// <param name="status">Effective status when it differs from the voyage's (a broadcast status override), or
        /// null.</param>
        public void OnVoyageChanged(Voyage? voyage, VoyageStatusEnum? status = null)
        {
            if (voyage == null) return;
            PushOccurrence? occurrence = FromVoyage(voyage, status);
            if (IsNewState("voyage:" + voyage.Id, occurrence?.TitleMessage?.Key)) Enqueue(occurrence);
        }

        /// <summary>
        /// Hook for a captain change: Stalled is announced once per stall.
        /// </summary>
        /// <param name="captain">Captain.</param>
        public void OnCaptainChanged(Captain? captain)
        {
            if (captain == null) return;
            PushOccurrence? occurrence = FromCaptain(captain);
            if (IsNewState("captain:" + captain.Id, occurrence?.Kind)) Enqueue(occurrence);
        }

        /// <summary>
        /// Hook for a deployment change: PendingApproval is announced once.
        /// </summary>
        /// <param name="deployment">Deployment.</param>
        public void OnDeploymentChanged(Deployment? deployment)
        {
            if (deployment == null) return;
            PushOccurrence? occurrence = FromDeployment(deployment);
            if (IsNewState("deployment:" + deployment.Id, occurrence?.Kind)) Enqueue(occurrence);
        }

        /// <summary>
        /// Hook for a CLI permission event: a pending request (cli_permission.requested) is announced once.
        /// </summary>
        /// <param name="eventType">Event type.</param>
        /// <param name="request">Request.</param>
        public void OnCliPermissionEvent(string? eventType, CliPermissionRequest? request)
        {
            if (request == null || request.Status != CliPermissionRequestStatusEnum.Pending) return;
            if (!String.Equals(eventType, "cli_permission.requested", StringComparison.Ordinal)) return;
            PushOccurrence occurrence = FromCliPermission(request);
            if (IsNewState("cli_permission:" + request.Id, occurrence.Kind)) Enqueue(occurrence);
        }

        /// <summary>
        /// Hook for a model alert raised or reopened: announced to the tenant's admins. The caller decides whether model
        /// alert pushes are enabled (ModelAlerts.PushEnabled, default false).
        /// </summary>
        /// <param name="alert">Alert.</param>
        public void OnModelAlertRaised(ModelAlert? alert)
        {
            if (alert == null || alert.Status != ModelAlertStatusEnum.Open) return;
            Enqueue(FromModelAlert(alert));
        }

        /// <summary>
        /// Hook for a release card: an open one is announced once to the person who asked for the release and the tenant's admins.
        /// </summary>
        /// <param name="approval">Card.</param>
        /// <param name="vesselName">Name of the vessel.</param>
        public void OnReleaseApproval(ReleaseApproval? approval, string vesselName)
        {
            if (approval == null || approval.State != ReleaseApprovalStateEnum.Open || !IsNewState("release_approval:" + approval.Id, "open")) return;
            Enqueue(FromReleaseApproval(approval, vesselName));
        }

        /// <summary>
        /// Hook for a registry key that must be replaced now: announced to the tenant's admins. The caller announces each key once.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="key">Key.</param>
        public void OnKeyExpiry(string tenantId, RegistryKeyStatus? key)
        {
            if (key == null || !RegistryKeyMessages.NeedsPush(key)) return;
            Enqueue(FromKeyExpiry(tenantId, key));
        }

        /// <summary>
        /// A release moved. Announces that it was published, failed or stopped, once for each time.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="vesselName">Name of the vessel.</param>
        public void OnReleaseMoved(ReleaseRun? run, string vesselName)
        {
            if (run == null) return;
            PushOccurrence? occurrence = FromReleaseRun(run, vesselName);
            if (IsNewState("release:" + run.ReleaseId, occurrence == null ? null : run.State + ":" + run.Stage)) Enqueue(occurrence);
        }

        /// <summary>
        /// Hook for an applied tier-up: announced once per tier-up (keyed by the mission's tier-up count) to the
        /// mission owner, or the tenant's admins when it has none.
        /// </summary>
        /// <param name="mission">Tiered-up mission, with its tier-up count already raised.</param>
        /// <param name="toCaptainName">Name of the captain the mission moved to, or null.</param>
        public void OnMissionTieredUp(Mission? mission, string? toCaptainName)
        {
            if (mission == null || String.IsNullOrEmpty(mission.Id)) return;
            PushOccurrence occurrence = FromTierUp(mission, toCaptainName);
            if (IsNewState("tier_up:" + mission.Id, mission.TierUpCount.ToString(CultureInfo.InvariantCulture))) Enqueue(occurrence);
        }

        /// <summary>
        /// Hook for a stage that overran its time (R17-4.5): announced once per stage and action to the mission owner, in
        /// the tier-up category (a reroute or tier-up moves the stage to another captain).
        /// </summary>
        /// <param name="mission">The stage.</param>
        /// <param name="title">Short title.</param>
        /// <param name="body">One sentence with the reason.</param>
        public void OnStageTimeOverrun(Mission? mission, ServerMessage title, ServerMessage body)
        {
            if (mission == null || String.IsNullOrEmpty(mission.Id)) return;
            PushOccurrence occurrence = new PushOccurrence();
            occurrence.Category = PushCategoryEnum.MissionTieredUp;
            occurrence.Kind = PushNotificationKinds.TieredUp;
            occurrence.TitleMessage = title;
            occurrence.BodyMessage = body;
            occurrence.EntityId = mission.Id;
            occurrence.TenantId = mission.TenantId;
            occurrence.OwnerUserId = mission.UserId;
            occurrence.Url = "/missions/" + mission.Id;
            if (IsNewState("stage_time:" + mission.Id, title.Key + ":" + mission.StageReroutes.ToString(CultureInfo.InvariantCulture) + ":" + mission.TierUpCount.ToString(CultureInfo.InvariantCulture)))
                Enqueue(occurrence);
        }

        /// <summary>
        /// Hook for a recovery incident that used up its rescue budget: announced once per incident to the mission owner
        /// and the tenant's admins.
        /// </summary>
        /// <param name="original">The original failed mission.</param>
        /// <param name="incidentId">Recovery incident id, or null to key by the mission.</param>
        /// <param name="attempts">Rescue attempts used.</param>
        public void OnRecoveryExhausted(Mission? original, string? incidentId, int attempts)
        {
            if (original == null || String.IsNullOrEmpty(original.Id)) return;
            PushOccurrence occurrence = FromRecoveryExhausted(original, attempts);
            string key = "recovery_exhausted:" + (String.IsNullOrEmpty(incidentId) ? original.Id : incidentId);
            if (IsNewState(key, "exhausted")) Enqueue(occurrence);
        }

        /// <summary>
        /// Hook for a wake that holds its standing order until a person answers: announced once per wake to the person on whose
        /// request the order runs.
        /// </summary>
        /// <param name="order">The order.</param>
        /// <param name="wake">The wake that raised it.</param>
        /// <param name="employeeName">Name of the employee.</param>
        public void OnWakeAttention(StandingOrder? order, Wake? wake, string? employeeName)
        {
            if (order == null || wake == null) return;
            PushOccurrence occurrence = FromWakeAttention(order, wake, employeeName);
            if (IsNewState("wake:" + wake.Id, occurrence.Kind)) Enqueue(occurrence);
        }

        /// <summary>
        /// Hook for a standing order Armada paused because its wakes kept failing: announced to the person on whose request the
        /// order runs.
        /// </summary>
        /// <param name="order">The order as paused.</param>
        /// <param name="employeeName">Name of the employee.</param>
        public void OnStandingOrderPaused(StandingOrder? order, string? employeeName)
        {
            if (order == null) return;
            PushOccurrence occurrence = FromStandingOrderPaused(order, employeeName);
            if (IsNewState("standing_order:" + order.Id, occurrence.Kind + ":" + order.Revision.ToString(CultureInfo.InvariantCulture))) Enqueue(occurrence);
        }

        /// <summary>
        /// Hook for a runtime login that verification found signed out or expired: announced once per sign-out (until
        /// the login verifies again) to the login's owner and the tenant's admins, on devices that enable RuntimeLogin.
        /// </summary>
        /// <param name="login">The login after verification.</param>
        public void OnRuntimeLoginSignedOut(RuntimeLogin? login)
        {
            if (login == null || String.IsNullOrEmpty(login.Id)) return;
            bool signedOut = login.Status == RuntimeLoginStatusEnum.SignedOut || login.Status == RuntimeLoginStatusEnum.Expired;
            if (!IsNewState("runtime_login:" + login.Id, signedOut ? "signed_out" : "signed_in")) return;
            if (signedOut) Enqueue(FromRuntimeLoginSignedOut(login));
        }

        /// <summary>
        /// Hook for a runtime login whose automatic renewal failed twice in a row (the <c>login.renewal_failed</c>
        /// event): announced to the login's owner and the tenant's admins, on devices that enable RuntimeLogin.
        /// </summary>
        /// <param name="evt">The renewal failure event (entity type runtime_login).</param>
        public void OnRuntimeLoginRenewalFailed(ArmadaEvent? evt)
        {
            if (evt == null || String.IsNullOrEmpty(evt.EntityId)) return;
            Enqueue(FromRuntimeLoginRenewalFailed(evt));
        }

        /// <summary>
        /// Hook for a new Ask proposal: a pending proposal is announced to the conversation's owner.
        /// </summary>
        /// <param name="proposal">Proposal.</param>
        public void OnAskProposalCreated(Proposal? proposal)
        {
            if (proposal == null || proposal.Status != ProposalStatusEnum.Pending) return;
            Enqueue(FromAskProposal(proposal));
        }

        /// <summary>
        /// Deliver one occurrence now: resolve recipients, filter devices by category, apply deduplication and the rate
        /// limit, compute badges, send, and process tickets. Used by the worker and by tests.
        /// </summary>
        /// <param name="occurrence">Occurrence.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of messages the push service accepted.</returns>
        public async Task<int> DeliverAsync(PushOccurrence occurrence, CancellationToken token = default)
        {
            if (occurrence == null) throw new ArgumentNullException(nameof(occurrence));
            PushSettings push = _Settings.Push;
            if (!push.Enabled || String.IsNullOrEmpty(occurrence.TenantId)) return 0;

            PushDeviceQuery deviceQuery = new PushDeviceQuery { TenantId = occurrence.TenantId, ActiveOnly = true };
            List<PushDevice> devices = await _Database.PushDevices.EnumerateAsync(deviceQuery, token).ConfigureAwait(false);
            if (devices.Count == 0) return 0;

            if (occurrence.Kind == PushNotificationKinds.Failed && await IsHeldByDisputeAsync(occurrence, token).ConfigureAwait(false)) return 0;
            List<PushRecipient> recipients = await ResolveRecipientsAsync(occurrence, token).ConfigureAwait(false);
            List<PushMessage> messages = new List<PushMessage>();
            List<PushDevice> targets = new List<PushDevice>();
            foreach (PushRecipient recipient in recipients)
            {
                List<PushDevice> userDevices = devices
                    .Where(d => d.Active
                        && String.Equals(d.TenantId, recipient.TenantId, StringComparison.Ordinal)
                        && String.Equals(d.UserId, recipient.UserId, StringComparison.Ordinal)
                        && d.Categories.Contains(occurrence.Category))
                    .ToList();
                if (userDevices.Count == 0) continue;
                if (Preferences != null && !(await Preferences.DecideAsync(recipient.UserId, occurrence.Kind, token).ConfigureAwait(false)).Push) continue;
                if (!TryAdmit(recipient.UserId, occurrence.Kind, occurrence.EntityId, push)) continue;

                int? badge = await CountPendingApprovalsAsync(recipient, token).ConfigureAwait(false);
                foreach (PushDevice device in userDevices)
                {
                    messages.Add(BuildMessage(occurrence, recipient, device, badge, Catalog?.Value));
                    targets.Add(device);
                }
            }

            if (messages.Count == 0) return 0;
            if (occurrence.Kind == PushNotificationKinds.Question) return await SendQuestionAsync(occurrence, messages, targets, token).ConfigureAwait(false);
            _Pushed.Record(occurrence.EntityId, targets);
            return await SendAllAsync(messages, targets, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Withdraw the pushes sent for an item that was answered (AG-5.12): every phone that was shown it gets a data-only
        /// message that tells the app to clear it. Phones are remembered while the Admiral runs.
        /// </summary>
        /// <param name="entityId">The answered item's id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of messages the push service accepted.</returns>
        public async Task<int> WithdrawAsync(string? entityId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(entityId) || !_Settings.Push.Enabled) return 0;
            List<PushDevice> shown = _Pushed.Take(entityId);
            if (shown.Count == 0) return 0;
            if (_QuestionsInFlight.TryGetValue(entityId, out TaskCompletionSource? sending)) await sending.Task.WaitAsync(token).ConfigureAwait(false);
            List<PushMessage> messages = shown.Select(d => PushedEntities.Withdrawal(d, entityId)).ToList();
            return await SendAllAsync(messages, shown, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The users who should receive a push for an occurrence (before device and category filtering).
        /// </summary>
        /// <param name="occurrence">Occurrence.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Recipients (each user once).</returns>
        public async Task<List<PushRecipient>> ResolveRecipientsAsync(PushOccurrence occurrence, CancellationToken token = default)
        {
            if (occurrence == null) throw new ArgumentNullException(nameof(occurrence));
            List<PushRecipient> result = new List<PushRecipient>();
            if (String.IsNullOrEmpty(occurrence.TenantId)) return result;
            string tenantId = occurrence.TenantId!;

            List<UserMaster> users = (await _Database.Users.EnumerateAsync(tenantId, token).ConfigureAwait(false))
                .Where(u => u.Active && String.Equals(u.TenantId, tenantId, StringComparison.Ordinal))
                .ToList();
            UserMaster? owner = String.IsNullOrEmpty(occurrence.OwnerUserId)
                ? null
                : users.FirstOrDefault(u => String.Equals(u.Id, occurrence.OwnerUserId, StringComparison.Ordinal));
            List<UserMaster> admins = users.Where(u => u.IsAdmin || u.IsTenantAdmin).ToList();

            List<UserMaster> chosen = new List<UserMaster>();
            switch (occurrence.Category)
            {
                case PushCategoryEnum.Proposal when occurrence.Kind == PushNotificationKinds.Question:
                    // Only those who may write in the conversation can answer, so nobody stands in for them.
                    if (owner != null) chosen.Add(owner);
                    Conversation? asked = String.IsNullOrEmpty(occurrence.ConversationId) ? null : await _Database.Conversations.ReadByIdAsync(occurrence.ConversationId, token).ConfigureAwait(false);
                    List<string> readers = asked == null ? new List<string>() : await new OfficeService(_Database).ReadersAsync(asked, token).ConfigureAwait(false);
                    chosen.AddRange(users.Where(u => readers.Contains(u.Id, StringComparer.Ordinal)));
                    break;
                case PushCategoryEnum.Proposal when occurrence.Kind != PushNotificationKinds.Proposal:
                    // Escalations, disputes and the freezes of guards share the category a person already chose for approvals.
                    ManagerLine line = new ManagerLine(_Database);
                    List<string> people = await line.PeopleAsync(occurrence.OwnerUserId, occurrence.LineageId, occurrence.ExecutiveId, token).ConfigureAwait(false);
                    if (occurrence.ExecutiveId != null) people.AddRange((await _Database.OfficeMembers.EnumerateAsync(tenantId, occurrence.ExecutiveId, new EnumerationQuery { MaxResults = CollectionLimits.MaxPageSize }, token).ConfigureAwait(false)).Objects.Where(m => m.CanApprove).Select(m => m.UserId));
                    chosen.AddRange(users.Where(u => people.Contains(u.Id, StringComparer.Ordinal)));
                    if (chosen.Count == 0) chosen.AddRange(admins);
                    break;
                case PushCategoryEnum.Proposal:
                    Proposal? proposal = String.IsNullOrEmpty(occurrence.EntityId) ? null : await _Database.Proposals.ReadAsync(tenantId, occurrence.EntityId, token).ConfigureAwait(false);
                    if (proposal == null) break;
                    AuthorityService authority = new AuthorityService(_Database) { LineagePeople = new RecordedLineagePeople(_Database), Settings = _Settings };
                    List<AuthorityApprover> approvers = await new ProposalRules(_Database, authority).ListApproversAsync(proposal, true, token).ConfigureAwait(false);
                    chosen.AddRange(users.Where(u => approvers.Any(a => a.Id == u.Id)));
                    break;
                case PushCategoryEnum.CliPermission:
                    if (owner != null) chosen.Add(owner);
                    chosen.AddRange(admins);
                    if (occurrence.CliPermission != null) chosen.AddRange(users.Where(u => occurrence.CliPermission.ApproverUserIds.Contains(u.Id)));
                    break;
                case PushCategoryEnum.MissionReview:
                case PushCategoryEnum.DeploymentApproval:
                case PushCategoryEnum.RecoveryExhausted:
                case PushCategoryEnum.ReleaseApproval:
                case PushCategoryEnum.RuntimeLogin:
                    if (owner != null) chosen.Add(owner);
                    chosen.AddRange(admins);
                    break;
                default:
                    if (owner != null) chosen.Add(owner);
                    else chosen.AddRange(admins);
                    break;
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            CliPermissionSettings permissions = _Settings.Permissions ?? new CliPermissionSettings();
            foreach (UserMaster user in chosen)
            {
                if (!seen.Add(user.Id)) continue;
                PushRecipient recipient = new PushRecipient();
                recipient.TenantId = tenantId;
                recipient.UserId = user.Id;
                recipient.IsAdmin = user.IsAdmin;
                recipient.Locale = user.Locale;
                recipient.IsTenantAdmin = user.IsTenantAdmin;
                recipient.IsOwner = owner != null && String.Equals(owner.Id, user.Id, StringComparison.Ordinal);
                if (occurrence.Category == PushCategoryEnum.Proposal)
                {
                    // Approve and Deny do not answer a question.
                    recipient.CanAct = occurrence.Kind != PushNotificationKinds.Question && !String.IsNullOrEmpty(occurrence.ConversationId);
                }
                else if (occurrence.Category == PushCategoryEnum.CliPermission && occurrence.CliPermission != null)
                {
                    AuthContext auth = AuthContext.Authenticated(tenantId, user.Id, user.IsAdmin, user.IsTenantAdmin, "Push");
                    if (!CliPermissionAccess.CanView(auth, occurrence.CliPermission)) continue;
                    recipient.CanAct = CliPermissionAccess.CanDecide(auth, occurrence.CliPermission, permissions);
                }

                result.Add(recipient);
            }

            return result;
        }

        /// <summary>
        /// Build the message for one device of one recipient.
        /// </summary>
        /// <param name="occurrence">Occurrence.</param>
        /// <param name="recipient">Recipient.</param>
        /// <param name="device">Device.</param>
        /// <param name="badge">Badge count, or null.</param>
        /// <param name="catalog">Translations for the title and body, or null for English.</param>
        /// <returns>The message.</returns>
        public static PushMessage BuildMessage(PushOccurrence occurrence, PushRecipient recipient, PushDevice device, int? badge, ServerMessageCatalog? catalog = null)
        {
            if (occurrence == null) throw new ArgumentNullException(nameof(occurrence));
            if (recipient == null) throw new ArgumentNullException(nameof(recipient));
            if (device == null) throw new ArgumentNullException(nameof(device));
            PushMessage message = new PushMessage();
            message.To = device.ExpoPushToken;
            Say(message, occurrence.TitleMessage, occurrence.BodyMessage, device.Locale ?? recipient.Locale, catalog);
            message.Data.Url = !recipient.IsOwner && !String.IsNullOrEmpty(occurrence.ApproverUrl) ? occurrence.ApproverUrl! : occurrence.Url;
            message.Data.Kind = occurrence.Kind;
            message.Data.EntityId = occurrence.EntityId;
            message.Data.Category = occurrence.Category.ToString();
            message.Data.ConversationId = recipient.IsOwner ? occurrence.ConversationId : null;
            message.Data.DeviceId = String.IsNullOrEmpty(device.Id) ? null : device.Id;
            message.Sound = "default";
            message.Badge = badge;
            bool actionable = recipient.CanAct
                && (occurrence.Category == PushCategoryEnum.Proposal || occurrence.Category == PushCategoryEnum.CliPermission);
            message.CategoryId = actionable ? PushNotificationKinds.ApproveDenyCategoryId : null;
            message.Priority = _ApprovalKinds.Contains(occurrence.Kind) ? "high" : "default";
            return message;
        }

        /// <summary>
        /// Send a test push to one device now (bypasses categories and deduplication; counts toward the rate limit).
        /// </summary>
        /// <param name="device">Device.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        public async Task<PushTestResult> SendTestAsync(PushDevice device, CancellationToken token = default)
        {
            if (device == null) throw new ArgumentNullException(nameof(device));
            PushTestResult result = new PushTestResult();
            result.DeviceId = device.Id;
            if (!_Settings.Push.Enabled)
            {
                result.Status = PushTestStatusEnum.Disabled;
                Say(result, ServerMessages.PushDisabled);
                return result;
            }

            if (!device.Active)
            {
                result.Status = PushTestStatusEnum.DeviceInactive;
                Say(result, ServerMessages.PushDeviceInactive);
                return result;
            }

            if (!TryAdmitRate(device.UserId ?? String.Empty, _Settings.Push))
            {
                result.Status = PushTestStatusEnum.RateLimited;
                Say(result, ServerMessages.PushRateLimited);
                return result;
            }

            PushMessage message = new PushMessage();
            message.To = device.ExpoPushToken;
            ServerMessage body = String.IsNullOrEmpty(device.DeviceName)
                ? new ServerMessage(ServerMessages.TestPushUnnamedBody)
                : new ServerMessage(ServerMessages.TestPushBody, "device", device.DeviceName);
            Say(message, new ServerMessage(ServerMessages.TestPush), body, device.Locale, Catalog?.Value);
            message.Data.Url = "/";
            message.Data.Kind = PushNotificationKinds.Test;
            message.Data.EntityId = device.Id;
            message.Data.Category = "Test";
            message.Data.DeviceId = device.Id;

            try
            {
                List<PushTicket> tickets = await SendBatchWithRetryAsync(new List<PushMessage> { message }, token).ConfigureAwait(false);
                PushTicket ticket = tickets.Count > 0 ? tickets[0] : new PushTicket { Ok = false, Error = PushErrorCodeEnum.Unknown };
                await ProcessTicketsAsync(tickets, new List<PushDevice> { device }, token).ConfigureAwait(false);
                if (ticket.Ok)
                {
                    result.Status = PushTestStatusEnum.Sent;
                    result.TicketId = ticket.TicketId;
                    Say(result, ServerMessages.PushAccepted);
                }
                else
                {
                    result.Status = ticket.Error == PushErrorCodeEnum.DeviceNotRegistered ? PushTestStatusEnum.DeviceNotRegistered : PushTestStatusEnum.Failed;
                    result.Error = ticket.Error;
                    result.Message = ticket.Message;
                }
            }
            catch (PushTransportException ex)
            {
                _Logging.Warn(_Header + "test push to device " + device.Id + " failed: " + ex.Message);
                result.Status = PushTestStatusEnum.Failed;
                result.Message = ex.Message;
            }

            return result;
        }

        /// <summary>
        /// Fetch receipts of tickets older than <see cref="ReceiptDelay"/> (or every pending ticket when
        /// <paramref name="all"/> is true), deactivate devices reported as not registered, and forget the checked
        /// tickets. Tickets whose receipt is not available yet stay pending until an hour past the delay.
        /// </summary>
        /// <param name="all">Check every pending ticket regardless of age.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of devices deactivated.</returns>
        public async Task<int> CheckReceiptsAsync(bool all = false, CancellationToken token = default)
        {
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            List<PushPendingReceipt> due;
            lock (_StateLock)
            {
                due = _PendingReceipts.Values.Where(p => all || now - p.SentUtc >= _ReceiptDelay).ToList();
            }

            if (due.Count == 0) return 0;
            int deactivated = 0;
            string? accessToken = AccessToken();
            for (int i = 0; i < due.Count; i += ExpoPushTransport.MaxReceiptIdsPerRequest)
            {
                List<PushPendingReceipt> chunk = due.Skip(i).Take(ExpoPushTransport.MaxReceiptIdsPerRequest).ToList();
                List<PushReceipt> receipts;
                try
                {
                    receipts = await _Transport.GetReceiptsAsync(chunk.Select(p => p.TicketId).ToList(), accessToken, token).ConfigureAwait(false);
                }
                catch (PushTransportException ex)
                {
                    _Logging.Warn(_Header + "could not fetch push receipts: " + ex.Message);
                    continue;
                }

                Dictionary<string, PushReceipt> byTicket = new Dictionary<string, PushReceipt>(StringComparer.Ordinal);
                foreach (PushReceipt receipt in receipts) byTicket[receipt.TicketId] = receipt;
                foreach (PushPendingReceipt pending in chunk)
                {
                    if (!byTicket.TryGetValue(pending.TicketId, out PushReceipt? receipt))
                    {
                        if (now - pending.SentUtc > _ReceiptDelay + TimeSpan.FromHours(1)) Forget(pending.TicketId);
                        continue;
                    }

                    Forget(pending.TicketId);
                    if (receipt.Ok) continue;
                    if (receipt.Error == PushErrorCodeEnum.DeviceNotRegistered)
                    {
                        if (await DeactivateAsync(pending.DeviceId, "receipt", token).ConfigureAwait(false)) deactivated++;
                    }
                    else
                    {
                        _Logging.Warn(_Header + "push to device " + pending.DeviceId + " failed with " + receipt.Error + ": " + receipt.Message);
                    }
                }
            }

            return deactivated;
        }

        /// <summary>
        /// The recipient's pending approvals (mission reviews, deployment approvals, Ask proposals, and CLI permission
        /// requests in their inbox), or null when it cannot be computed.
        /// </summary>
        /// <param name="recipient">Recipient.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count, or null.</returns>
        public async Task<int?> CountPendingApprovalsAsync(PushRecipient recipient, CancellationToken token = default)
        {
            if (recipient == null) return null;
            try
            {
                AuthContext auth = AuthContext.Authenticated(recipient.TenantId, recipient.UserId, recipient.IsAdmin, recipient.IsTenantAdmin, "Push");
                InboxService inbox = new InboxService(_Database, _Logging, _Settings);
                long count = await inbox.CountAsync(auth, _ApprovalKinds, token).ConfigureAwait(false);
                return (int)Math.Min(int.MaxValue, count);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Debug(_Header + "badge count failed for user " + recipient.UserId + ": " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Occurrence for a mission, or null when its status is not announced.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="status">Effective status, or null for the mission's status.</param>
        /// <returns>The occurrence, or null.</returns>
        public static PushOccurrence? FromMission(Mission mission, MissionStatusEnum? status = null)
        {
            if (mission == null) return null;
            string name = PushContentFormatter.Name(mission.Title);
            PushOccurrence occurrence = new PushOccurrence();
            switch (status ?? mission.Status)
            {
                case MissionStatusEnum.Review:
                    occurrence.Category = PushCategoryEnum.MissionReview;
                    occurrence.Kind = PushNotificationKinds.Review;
                    Say(occurrence, ServerMessages.ReviewNeeded, ServerMessages.ReviewNeededBody, "mission", name);
                    break;
                case MissionStatusEnum.LandingFailed:
                    occurrence.Category = PushCategoryEnum.LandingFailed;
                    occurrence.Kind = PushNotificationKinds.LandingFailed;
                    Say(occurrence, ServerMessages.LandingFailed, ServerMessages.LandingFailedBody, "mission", name);
                    break;
                case MissionStatusEnum.Failed:
                    occurrence.Category = PushCategoryEnum.MissionFailed;
                    occurrence.Kind = PushNotificationKinds.Failed;
                    Say(occurrence, ServerMessages.MissionFailed, ServerMessages.MissionFailedBody, "mission", name);
                    break;
                default:
                    return null;
            }

            occurrence.EntityId = mission.Id;
            occurrence.TenantId = mission.TenantId;
            occurrence.OwnerUserId = mission.UserId;
            occurrence.Url = "/missions/" + mission.Id;
            return occurrence;
        }

        /// <summary>
        /// Occurrence for an applied tier-up.
        /// </summary>
        /// <param name="mission">Tiered-up mission.</param>
        /// <param name="toCaptainName">Name of the captain the mission moved to, or null.</param>
        /// <returns>The occurrence.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static PushOccurrence FromTierUp(Mission mission, string? toCaptainName)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            PushOccurrence occurrence = new PushOccurrence();
            occurrence.Category = PushCategoryEnum.MissionTieredUp;
            occurrence.Kind = PushNotificationKinds.TieredUp;
            if (String.IsNullOrEmpty(toCaptainName)) Say(occurrence, ServerMessages.TieredUp, ServerMessages.TieredUpBody, "mission", PushContentFormatter.Name(mission.Title));
            else Say(occurrence, ServerMessages.TieredUp, ServerMessages.TieredUpToBody, "mission", PushContentFormatter.Name(mission.Title), "captain", PushContentFormatter.Name(toCaptainName));
            occurrence.EntityId = mission.Id;
            occurrence.TenantId = mission.TenantId;
            occurrence.OwnerUserId = mission.UserId;
            occurrence.Url = "/missions/" + mission.Id;
            return occurrence;
        }

        /// <summary>
        /// Occurrence for a mission whose rescue budget is used up.
        /// </summary>
        /// <param name="original">The original failed mission.</param>
        /// <param name="attempts">Rescue attempts used.</param>
        /// <returns>The occurrence.</returns>
        /// <exception cref="ArgumentNullException">Thrown when original is null.</exception>
        public static PushOccurrence FromRecoveryExhausted(Mission original, int attempts)
        {
            if (original == null) throw new ArgumentNullException(nameof(original));
            PushOccurrence occurrence = new PushOccurrence();
            occurrence.Category = PushCategoryEnum.RecoveryExhausted;
            occurrence.Kind = PushNotificationKinds.RecoveryExhausted;
            Say(occurrence, ServerMessages.RecoveryExhausted, ServerMessages.RecoveryExhaustedBody, "mission", PushContentFormatter.Name(original.Title),
                "attempts", attempts.ToString(CultureInfo.InvariantCulture));
            occurrence.EntityId = original.Id;
            occurrence.TenantId = original.TenantId;
            occurrence.OwnerUserId = original.UserId;
            occurrence.Url = "/missions/" + original.Id;
            return occurrence;
        }

        /// <summary>
        /// Occurrence for a voyage, or null unless it completed or failed.
        /// </summary>
        /// <param name="voyage">Voyage.</param>
        /// <param name="status">Effective status, or null for the voyage's status.</param>
        /// <returns>The occurrence, or null.</returns>
        public static PushOccurrence? FromVoyage(Voyage voyage, VoyageStatusEnum? status = null)
        {
            if (voyage == null) return null;
            VoyageStatusEnum effective = status ?? voyage.Status;
            if (effective != VoyageStatusEnum.Complete && effective != VoyageStatusEnum.Failed) return null;
            PushOccurrence occurrence = new PushOccurrence();
            occurrence.Category = PushCategoryEnum.VoyageFinished;
            occurrence.Kind = PushNotificationKinds.VoyageFinished;
            bool complete = effective == VoyageStatusEnum.Complete;
            Say(occurrence, complete ? ServerMessages.VoyageComplete : ServerMessages.VoyageFailed,
                complete ? ServerMessages.VoyageCompleteBody : ServerMessages.VoyageFailedBody, "voyage", PushContentFormatter.Name(voyage.Title));
            occurrence.EntityId = voyage.Id;
            occurrence.TenantId = voyage.TenantId;
            occurrence.OwnerUserId = voyage.UserId;
            occurrence.Url = "/voyages/" + voyage.Id;
            return occurrence;
        }

        /// <summary>
        /// Occurrence for a captain, or null unless it is stalled.
        /// </summary>
        /// <param name="captain">Captain.</param>
        /// <returns>The occurrence, or null.</returns>
        public static PushOccurrence? FromCaptain(Captain captain)
        {
            if (captain == null || captain.State != CaptainStateEnum.Stalled) return null;
            PushOccurrence occurrence = new PushOccurrence();
            occurrence.Category = PushCategoryEnum.CaptainStalled;
            occurrence.Kind = PushNotificationKinds.StalledCaptain;
            Say(occurrence, ServerMessages.CaptainStalled, ServerMessages.CaptainStalledBody, "captain", PushContentFormatter.Name(captain.Name));
            occurrence.EntityId = captain.Id;
            occurrence.TenantId = captain.TenantId;
            occurrence.OwnerUserId = captain.UserId;
            occurrence.Url = "/captains/" + captain.Id;
            return occurrence;
        }

        /// <summary>
        /// Occurrence for a deployment, or null unless it is waiting for approval.
        /// </summary>
        /// <param name="deployment">Deployment.</param>
        /// <returns>The occurrence, or null.</returns>
        public static PushOccurrence? FromDeployment(Deployment deployment)
        {
            if (deployment == null || deployment.Status != DeploymentStatusEnum.PendingApproval) return null;
            string target = !String.IsNullOrWhiteSpace(deployment.EnvironmentName) ? deployment.EnvironmentName! : deployment.Id;
            PushOccurrence occurrence = new PushOccurrence();
            occurrence.Category = PushCategoryEnum.DeploymentApproval;
            occurrence.Kind = PushNotificationKinds.DeploymentApproval;
            Say(occurrence, ServerMessages.DeploymentApproval, ServerMessages.DeploymentApprovalBody, "environment", PushContentFormatter.Name(target));
            occurrence.EntityId = deployment.Id;
            occurrence.TenantId = deployment.TenantId;
            occurrence.OwnerUserId = deployment.UserId;
            occurrence.Url = "/deployments/" + deployment.Id;
            return occurrence;
        }

        /// <summary>
        /// Occurrence for a pending CLI permission request. The body names the tool and a truncated, redacted summary
        /// of what it wants to do (never the full input).
        /// </summary>
        /// <param name="request">Request.</param>
        /// <returns>The occurrence.</returns>
        public static PushOccurrence FromCliPermission(CliPermissionRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            string summary = PushContentFormatter.Summary(request.SummaryText);
            string tool = PushContentFormatter.Clean(request.ToolName, 40);
            PushOccurrence occurrence = new PushOccurrence();
            occurrence.Category = PushCategoryEnum.CliPermission;
            occurrence.Kind = PushNotificationKinds.CliPermission;
            if (String.IsNullOrEmpty(tool)) tool = "CLI";
            bool named = !String.IsNullOrEmpty(request.CaptainName);
            string captain = PushContentFormatter.Name(request.CaptainName);
            if (named && summary.Length > 0) Say(occurrence, ServerMessages.PermissionRequested, ServerMessages.PermissionCaptainSummaryBody, "captain", captain, "tool", tool, "summary", summary);
            else if (named) Say(occurrence, ServerMessages.PermissionRequested, ServerMessages.PermissionCaptainBody, "captain", captain, "tool", tool);
            else if (summary.Length > 0) Say(occurrence, ServerMessages.PermissionRequested, ServerMessages.PermissionSummaryBody, "tool", tool, "summary", summary);
            else Say(occurrence, ServerMessages.PermissionRequested, ServerMessages.PermissionBody, "tool", tool);
            occurrence.EntityId = request.Id;
            occurrence.TenantId = request.TenantId;
            occurrence.OwnerUserId = request.UserId;
            string pageUrl = "/server?tab=cli-permissions&request=" + request.Id;
            if (!String.IsNullOrEmpty(request.ConversationId))
            {
                occurrence.Url = "/conversations/" + request.ConversationId;
                occurrence.ApproverUrl = pageUrl;
                occurrence.ConversationId = request.ConversationId;
            }
            else
            {
                occurrence.Url = pageUrl;
            }

            occurrence.CliPermission = request;
            return occurrence;
        }

        /// <summary>
        /// Occurrence for a model alert (announced to the tenant's admins).
        /// </summary>
        /// <param name="alert">Alert.</param>
        /// <returns>The occurrence.</returns>
        public static PushOccurrence FromModelAlert(ModelAlert alert)
        {
            if (alert == null) throw new ArgumentNullException(nameof(alert));
            PushOccurrence occurrence = new PushOccurrence();
            occurrence.Category = PushCategoryEnum.ModelAlert;
            occurrence.Kind = PushNotificationKinds.ModelAlert;
            occurrence.TitleMessage = new ServerMessage(ServerMessages.ModelAlert);
            occurrence.BodyMessage = ModelAlertMessages.Title(alert);
            occurrence.EntityId = alert.Id;
            occurrence.TenantId = alert.TenantId;
            occurrence.Url = "/inbox?modelAlert=" + alert.Id;
            return occurrence;
        }

        /// <summary>
        /// Occurrence for a release that waits for a person.
        /// </summary>
        /// <param name="approval">Card.</param>
        /// <param name="vesselName">Name of the vessel.</param>
        /// <returns>The occurrence.</returns>
        /// <exception cref="ArgumentNullException">Thrown when approval is null.</exception>
        public static PushOccurrence FromReleaseApproval(ReleaseApproval approval, string vesselName)
        {
            ArgumentNullException.ThrowIfNull(approval);
            bool asksVersion = approval.Kind == ReleaseApprovalKindEnum.Version;
            return new PushOccurrence
            {
                Category = PushCategoryEnum.ReleaseApproval, Kind = PushNotificationKinds.ReleaseApproval, TitleMessage = new ServerMessage(ServerMessages.ReleaseApproval),
                BodyMessage = new ServerMessage(asksVersion ? ServerMessages.InboxReleaseApproval : approval.Kind == ReleaseApprovalKindEnum.LostPush ? ServerMessages.InboxReleaseLostPush : ServerMessages.InboxReleaseWithdrawal, "vessel", PushContentFormatter.Name(vesselName), "version", (asksVersion ? approval.ProposedVersion : approval.CurrentVersion) ?? ""),
                EntityId = approval.Id, TenantId = approval.TenantId, OwnerUserId = approval.RequestedByUserId, Url = "/releases/" + approval.ReleaseId + "?approval=" + approval.Id
            };
        }

        /// <summary>
        /// Occurrence for a release that was published, failed or stopped. Null while it moves, while its version waits for an
        /// answer (that is its own push), when a person cancelled it, when there was nothing to release, and for a dry run. Says nothing of the reason.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="vesselName">Name of the vessel.</param>
        /// <returns>The occurrence, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when run is null.</exception>
        public static PushOccurrence? FromReleaseRun(ReleaseRun run, string vesselName)
        {
            ArgumentNullException.ThrowIfNull(run);
            bool published = run.State == ReleaseRunStateEnum.Completed;
            bool failed = run.State == ReleaseRunStateEnum.Failed;
            bool stopped = run.State == ReleaseRunStateEnum.WaitingForPerson && (run.Stage != ReleaseStageEnum.ApproveVersion || run.BlockedCondition != null);
            bool nothing = published && run.Stage == ReleaseStageEnum.Prepare;
            if (run.DryRun || nothing || !published && !failed && !stopped) return null;
            PushOccurrence occurrence = new PushOccurrence
            {
                Category = PushCategoryEnum.ReleaseResult, Kind = published ? PushNotificationKinds.ReleasePublished : PushNotificationKinds.ReleaseFailed,
                EntityId = run.ReleaseId, TenantId = run.TenantId, OwnerUserId = run.UserId, Url = "/releases/" + run.ReleaseId
            };
            Say(occurrence, published ? ServerMessages.ReleasePublished : failed ? ServerMessages.ReleaseFailed : ServerMessages.ReleaseStopped,
                published ? ServerMessages.ReleasePublishedBody : failed ? ServerMessages.ReleaseFailedBody : ServerMessages.ReleaseStoppedBody,
                "release", PushContentFormatter.Name((vesselName + " " + (run.ApprovedVersion ?? run.ProposedVersion)).Trim()));
            return occurrence;
        }

        /// <summary>
        /// Occurrence for a registry key that must be replaced.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="key">Key.</param>
        /// <returns>The occurrence.</returns>
        /// <exception cref="ArgumentNullException">Thrown when key is null.</exception>
        public static PushOccurrence FromKeyExpiry(string tenantId, RegistryKeyStatus key)
        {
            ArgumentNullException.ThrowIfNull(key);
            return new PushOccurrence
            {
                Category = PushCategoryEnum.KeyExpiry, Kind = PushNotificationKinds.KeyExpiry, TitleMessage = new ServerMessage(ServerMessages.RegistryKey), BodyMessage = RegistryKeyMessages.Title(key),
                EntityId = key.SecretId, TenantId = tenantId, Url = "/server?tab=vault&secret=" + key.SecretId
            };
        }

        /// <summary>
        /// Occurrence for a runtime login that signed out or expired. Carries no account email.
        /// </summary>
        /// <param name="login">The login.</param>
        /// <returns>The occurrence.</returns>
        /// <exception cref="ArgumentNullException">Thrown when login is null.</exception>
        public static PushOccurrence FromRuntimeLoginSignedOut(RuntimeLogin login)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            PushOccurrence occurrence = new PushOccurrence();
            occurrence.Category = PushCategoryEnum.RuntimeLogin;
            occurrence.Kind = PushNotificationKinds.LoginSignedOut;
            Say(occurrence, login.Status == RuntimeLoginStatusEnum.Expired ? ServerMessages.LoginExpired : ServerMessages.LoginSignedOut,
                ServerMessages.LoginSignedOutBody, "login", PushContentFormatter.Name(login.Name), "runtime", login.Runtime.ToString());
            occurrence.EntityId = login.Id;
            occurrence.TenantId = login.TenantId;
            occurrence.OwnerUserId = login.UserId;
            occurrence.Url = "/captains/logins/" + login.Id;
            return occurrence;
        }

        /// <summary>
        /// Occurrence for a runtime login whose automatic renewal failed twice in a row, built from its
        /// <c>login.renewal_failed</c> event (entity id is the login id).
        /// </summary>
        /// <param name="evt">The renewal failure event.</param>
        /// <returns>The occurrence.</returns>
        /// <exception cref="ArgumentNullException">Thrown when evt is null.</exception>
        public static PushOccurrence FromRuntimeLoginRenewalFailed(ArmadaEvent evt)
        {
            if (evt == null) throw new ArgumentNullException(nameof(evt));
            PushOccurrence occurrence = new PushOccurrence();
            occurrence.Category = PushCategoryEnum.RuntimeLogin;
            occurrence.Kind = PushNotificationKinds.LoginRenewalFailed;
            Say(occurrence, ServerMessages.LoginRenewalFailing, ServerMessages.LoginRenewalFailingBody, "login", PushContentFormatter.Name(LoginName(evt)));
            occurrence.EntityId = evt.EntityId ?? String.Empty;
            occurrence.TenantId = evt.TenantId;
            occurrence.OwnerUserId = evt.UserId;
            occurrence.Url = "/captains/logins/" + evt.EntityId;
            return occurrence;
        }

        /// <summary>
        /// Occurrence for a brief a root executive filed for its owner (AG-5.10).
        /// </summary>
        /// <param name="report">The brief.</param>
        /// <param name="ownerUserId">The executive's owner.</param>
        /// <returns>The occurrence.</returns>
        /// <exception cref="ArgumentNullException">Thrown when report is null.</exception>
        public static PushOccurrence FromBrief(Report report, string? ownerUserId)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            PushOccurrence occurrence = new PushOccurrence();
            occurrence.Category = PushCategoryEnum.Brief;
            occurrence.Kind = PushNotificationKinds.Brief;
            occurrence.TitleMessage = new ServerMessage(ServerMessages.BriefFiled);
            occurrence.BodyMessage = new ServerMessage(ServerMessages.BriefBody, "executive", PushContentFormatter.Name(report.EmployeeName ?? report.EmployeeId), "title", PushContentFormatter.Summary(report.Title));
            occurrence.EntityId = report.Id;
            occurrence.TenantId = report.TenantId;
            occurrence.OwnerUserId = ownerUserId;
            occurrence.Url = "/executives/" + report.EmployeeId + "?tab=reports&report=" + report.Id;
            return occurrence;
        }

        /// <summary>
        /// Occurrence for a wake that holds its standing order until a person answers.
        /// </summary>
        /// <param name="order">The order.</param>
        /// <param name="wake">The wake that raised it.</param>
        /// <param name="employeeName">Name of the employee.</param>
        /// <returns>The occurrence.</returns>
        /// <exception cref="ArgumentNullException">Thrown when order or wake is null.</exception>
        public static PushOccurrence FromWakeAttention(StandingOrder order, Wake wake, string? employeeName)
        {
            ArgumentNullException.ThrowIfNull(order);
            ArgumentNullException.ThrowIfNull(wake);
            PushOccurrence occurrence = ForOrder(order, PushNotificationKinds.WakeAttention, wake.Id);
            occurrence.TitleMessage = new ServerMessage(ServerMessages.WakeAttention, "employee", PushContentFormatter.Name(employeeName ?? order.EmployeeId));
            occurrence.BodyMessage = new ServerMessage(ServerMessages.WakeAttentionBody, "order", PushContentFormatter.Name(order.Definition.Title), "condition", PushContentFormatter.Summary(wake.Condition ?? wake.Summary ?? ""));
            return occurrence;
        }

        /// <summary>
        /// Occurrence for a standing order Armada paused because its wakes kept failing.
        /// </summary>
        /// <param name="order">The order as paused.</param>
        /// <param name="employeeName">Name of the employee.</param>
        /// <returns>The occurrence.</returns>
        /// <exception cref="ArgumentNullException">Thrown when order is null.</exception>
        public static PushOccurrence FromStandingOrderPaused(StandingOrder order, string? employeeName)
        {
            ArgumentNullException.ThrowIfNull(order);
            PushOccurrence occurrence = ForOrder(order, PushNotificationKinds.StandingOrderPaused, order.Id);
            occurrence.TitleMessage = new ServerMessage(ServerMessages.StandingOrderPaused);
            occurrence.BodyMessage = new ServerMessage(ServerMessages.StandingOrderPausedBody, "order", PushContentFormatter.Name(order.Definition.Title), "employee", PushContentFormatter.Name(employeeName ?? order.EmployeeId));
            return occurrence;
        }

        /// <summary>
        /// Occurrence for a pending Ask proposal (announced to the conversation's owner).
        /// </summary>
        /// <param name="proposal">Proposal.</param>
        /// <returns>The occurrence.</returns>
        public static PushOccurrence FromAskProposal(Proposal proposal)
        {
            if (proposal == null) throw new ArgumentNullException(nameof(proposal));
            string summary = PushContentFormatter.Summary(String.IsNullOrWhiteSpace(proposal.SummaryText) ? proposal.ToolName : proposal.SummaryText);
            PushOccurrence occurrence = new PushOccurrence();
            occurrence.Category = PushCategoryEnum.Proposal;
            occurrence.Kind = PushNotificationKinds.Proposal;
            Say(occurrence, ServerMessages.ApprovalNeeded, ServerMessages.AskProposalBody, "summary", summary);
            occurrence.EntityId = proposal.Id;
            occurrence.TenantId = proposal.TenantId;
            occurrence.OwnerUserId = proposal.UserId;
            occurrence.Url = ProposalRules.HrefOf(proposal);
            occurrence.ConversationId = proposal.ConversationId.Length > 0 ? proposal.ConversationId : null;
            return occurrence;
        }

        /// <summary>
        /// Announce an escalation that reached a person.
        /// </summary>
        /// <param name="escalation">Escalation.</param>
        /// <param name="employeeName">Name of the employee that asks.</param>
        /// <exception cref="ArgumentNullException">Thrown when escalation is null.</exception>
        public void OnEscalation(Escalation escalation, string employeeName)
        {
            Enqueue(FromEscalation(escalation, employeeName));
        }

        /// <summary>
        /// Announce the questions an employee asked in a conversation.
        /// </summary>
        /// <param name="set">The questions.</param>
        /// <param name="employeeName">Name of the employee that asks.</param>
        /// <exception cref="ArgumentNullException">Thrown when set is null.</exception>
        public void OnQuestions(ConversationQuestionSet set, string employeeName)
        {
            Enqueue(FromQuestions(set, employeeName));
        }

        /// <summary>
        /// Announce a dispute that reached a person.
        /// </summary>
        /// <param name="dispute">Dispute.</param>
        /// <param name="authorName">Name of the employee that raised the finding.</param>
        /// <param name="addresseeName">Name of the employee that rejects it.</param>
        /// <exception cref="ArgumentNullException">Thrown when dispute is null.</exception>
        public void OnDispute(Dispute dispute, string authorName, string addresseeName)
        {
            Enqueue(FromDispute(dispute, authorName, addresseeName));
        }

        /// <summary>
        /// Announce the freeze of a guard.
        /// </summary>
        /// <param name="freeze">Freeze.</param>
        /// <param name="executiveId">The executive whose work it stopped, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when freeze is null.</exception>
        public void OnGuardFreeze(Freeze freeze, string? executiveId)
        {
            PushOccurrence? occurrence = FromGuardFreeze(freeze, executiveId);
            if (occurrence != null) Enqueue(occurrence);
        }

        /// <summary>
        /// Stop the worker and release resources.
        /// </summary>
        public void Dispose()
        {
            if (_Disposed) return;
            _Disposed = true;
            try { StopAsync().GetAwaiter().GetResult(); } catch { }
            _Queue.Writer.TryComplete();
        }

        #endregion

        #region Private-Methods

        private static PushOccurrence ForOrder(StandingOrder order, string kind, string entityId)
        {
            PushOccurrence occurrence = new PushOccurrence();
            occurrence.Category = PushCategoryEnum.WakeAttention;
            occurrence.Kind = kind;
            occurrence.EntityId = entityId;
            occurrence.TenantId = order.TenantId;
            occurrence.OwnerUserId = order.RequestedByUserId;
            occurrence.Url = WakeDesk.HrefOf(order);
            return occurrence;
        }

        internal static PushOccurrence FromEscalation(Escalation escalation, string employeeName)
        {
            ArgumentNullException.ThrowIfNull(escalation);
            PushOccurrence occurrence = new PushOccurrence { Category = PushCategoryEnum.Proposal, Kind = PushNotificationKinds.Escalation };
            Say(occurrence, ServerMessages.EscalationPush, ServerMessages.InboxEscalation, "employee", PushContentFormatter.Name(employeeName), "question", PushContentFormatter.Summary(escalation.Question));
            occurrence.EntityId = escalation.Id;
            occurrence.TenantId = escalation.TenantId;
            occurrence.OwnerUserId = escalation.UserId;
            occurrence.LineageId = escalation.LineageId;
            occurrence.ExecutiveId = escalation.ExecutiveId;
            occurrence.Url = "/inbox?item=" + escalation.Id;
            return occurrence;
        }

        internal static PushOccurrence FromQuestions(ConversationQuestionSet set, string employeeName)
        {
            ArgumentNullException.ThrowIfNull(set);
            PushOccurrence occurrence = new PushOccurrence { Category = PushCategoryEnum.Proposal, Kind = PushNotificationKinds.Question };
            Say(occurrence, ServerMessages.EscalationPush, ServerMessages.InboxEscalation, "employee", PushContentFormatter.Name(employeeName), "question", PushContentFormatter.Summary(set.Questions[0].Question));
            occurrence.EntityId = set.Id;
            occurrence.TenantId = set.TenantId;
            occurrence.OwnerUserId = set.UserId;
            occurrence.ConversationId = set.ConversationId;
            occurrence.Url = "/conversations/" + set.ConversationId;
            return occurrence;
        }

        internal static PushOccurrence FromDispute(Dispute dispute, string authorName, string addresseeName)
        {
            ArgumentNullException.ThrowIfNull(dispute);
            PushOccurrence occurrence = new PushOccurrence { Category = PushCategoryEnum.Proposal, Kind = PushNotificationKinds.Dispute };
            Say(occurrence, ServerMessages.DisputePush, ServerMessages.InboxDispute, "author", PushContentFormatter.Name(authorName), "addressee", PushContentFormatter.Name(addresseeName), "subject", PushContentFormatter.Summary(dispute.Subject));
            occurrence.EntityId = dispute.Id;
            occurrence.TenantId = dispute.TenantId;
            occurrence.OwnerUserId = dispute.UserId;
            occurrence.LineageId = dispute.LineageId;
            occurrence.ExecutiveId = dispute.ExecutiveId;
            occurrence.Url = "/inbox?item=" + dispute.Id;
            return occurrence;
        }

        internal static PushOccurrence? FromGuardFreeze(Freeze freeze, string? executiveId)
        {
            ArgumentNullException.ThrowIfNull(freeze);
            if (freeze.PlacedBy != FreezePlacerEnum.Guard || freeze.State != FreezeStateEnum.Active) return null;
            string kind = InboxKindCatalog.ForGuard(freeze.Guard);
            PushOccurrence occurrence = new PushOccurrence { Category = PushCategoryEnum.Proposal, Kind = kind };
            Say(occurrence, kind == InboxItemKinds.LineageRenewal ? ServerMessages.InboxLineageRenewal : ServerMessages.GuardFreezePush, ServerMessages.InboxFreezeDetail);
            occurrence.EntityId = freeze.Id;
            occurrence.TenantId = freeze.TenantId;
            occurrence.LineageId = freeze.Scope == FreezeScopeEnum.Lineage ? freeze.ScopeId : null;
            occurrence.ExecutiveId = executiveId;
            occurrence.Url = "/inbox?item=" + freeze.Id;
            return occurrence;
        }

        private static TaskCompletionSource<bool> NewCompletedIdle()
        {
            TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            tcs.TrySetResult(true);
            return tcs;
        }

        private void OnDropped(PushOccurrence dropped)
        {
            _Logging.Warn(_Header + "push queue full; dropped " + dropped.Kind + " for " + dropped.EntityId);
            MarkDone();
        }

        private void MarkDone()
        {
            lock (_IdleLock)
            {
                if (_InFlight > 0) _InFlight--;
                if (_InFlight == 0) _Idle.TrySetResult(true);
            }
        }

        private async Task RunWorkerAsync(CancellationToken token)
        {
            try
            {
                while (await _Queue.Reader.WaitToReadAsync(token).ConfigureAwait(false))
                {
                    while (_Queue.Reader.TryRead(out PushOccurrence? occurrence))
                    {
                        try
                        {
                            await DeliverAsync(occurrence, token).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException) when (token.IsCancellationRequested)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            _Logging.Warn(_Header + "push delivery for " + occurrence.Kind + " " + occurrence.EntityId + " failed: " + ex.Message);
                        }
                        finally
                        {
                            MarkDone();
                        }
                    }
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
        }

        // The phones are recorded before the set is read. One that closes after the read finds them for its withdrawal, and one
        // that closed before it, while this push waited in the queue, is not pushed.
        private async Task<int> SendQuestionAsync(PushOccurrence occurrence, List<PushMessage> messages, List<PushDevice> targets, CancellationToken token)
        {
            string id = occurrence.EntityId ?? String.Empty;
            TaskCompletionSource sending = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _QuestionsInFlight[id] = sending;
            try
            {
                _Pushed.Record(id, targets);
                ConversationQuestionSet? set = await _Database.ConversationQuestions.ReadAsync(occurrence.TenantId!, id, token).ConfigureAwait(false);
                if (set?.State == ConversationQuestionStateEnum.Open) return await SendAllAsync(messages, targets, token).ConfigureAwait(false);
                _Pushed.Take(id);
                return 0;
            }
            finally
            {
                _QuestionsInFlight.TryRemove(id, out _);
                sending.TrySetResult();
            }
        }

        // A review that stopped over an open dispute goes on when it is decided. The dispute has its own push.
        private async Task<bool> IsHeldByDisputeAsync(PushOccurrence occurrence, CancellationToken token)
        {
            Mission? mission = String.IsNullOrEmpty(occurrence.EntityId) ? null : await _Database.Missions.ReadAsync(occurrence.EntityId, token).ConfigureAwait(false);
            if (mission?.FailureKind != MissionFailureKindEnum.JudgeRejected || String.IsNullOrEmpty(mission.VoyageId)) return false;
            return (await new StoppedReviewReader(_Database).ReadAsync(ScopedEnumerationFilter.ForTenant(mission.TenantId), mission.VoyageId, token).ConfigureAwait(false)).ContainsValue(mission.Id);
        }

        private async Task RunReceiptLoopAsync(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    await Task.Delay(_ReceiptPollInterval, _Time, token).ConfigureAwait(false);
                    try
                    {
                        await CheckReceiptsAsync(false, token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (token.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        _Logging.Warn(_Header + "push receipt check failed: " + ex.Message);
                    }
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
        }

        private bool IsNewState(string key, string? state)
        {
            lock (_StateLock)
            {
                if (state == null)
                {
                    _NotifiedStates.Remove(key);
                    return false;
                }

                if (_NotifiedStates.TryGetValue(key, out string? previous) && String.Equals(previous, state, StringComparison.Ordinal)) return false;
                if (_NotifiedStates.Count >= _MaxTrackedStates) _NotifiedStates.Clear();
                _NotifiedStates[key] = state;
                return true;
            }
        }

        private bool TryAdmit(string userId, string kind, string entityId, PushSettings push)
        {
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            string key = userId + "|" + kind + "|" + entityId;
            lock (_StateLock)
            {
                if (push.DedupeWindowSeconds > 0
                    && _Dedupe.TryGetValue(key, out DateTime last)
                    && now - last < TimeSpan.FromSeconds(push.DedupeWindowSeconds))
                {
                    _Logging.Debug(_Header + "suppressed duplicate " + kind + " for " + entityId + " to user " + userId);
                    return false;
                }

                if (!TryAdmitRateLocked(userId, push, now)) return false;
                if (push.DedupeWindowSeconds > 0)
                {
                    if (_Dedupe.Count >= _MaxTrackedStates) PruneDedupeLocked(now, push.DedupeWindowSeconds);
                    _Dedupe[key] = now;
                }

                return true;
            }
        }

        private bool TryAdmitRate(string userId, PushSettings push)
        {
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            lock (_StateLock) return TryAdmitRateLocked(userId, push, now);
        }

        private bool TryAdmitRateLocked(string userId, PushSettings push, DateTime now)
        {
            if (!_RateWindows.TryGetValue(userId, out Queue<DateTime>? window))
            {
                window = new Queue<DateTime>();
                _RateWindows[userId] = window;
            }

            while (window.Count > 0 && now - window.Peek() >= TimeSpan.FromMinutes(1)) window.Dequeue();
            if (window.Count >= push.MaxPerUserPerMinute)
            {
                _Logging.Warn(_Header + "push rate limit reached for user " + userId + "; dropping a push");
                return false;
            }

            window.Enqueue(now);
            return true;
        }

        private void PruneDedupeLocked(DateTime now, int windowSeconds)
        {
            List<string> expired = _Dedupe.Where(kvp => now - kvp.Value >= TimeSpan.FromSeconds(windowSeconds)).Select(kvp => kvp.Key).ToList();
            foreach (string key in expired) _Dedupe.Remove(key);
            if (_Dedupe.Count >= _MaxTrackedStates) _Dedupe.Clear();
        }

        private async Task<int> SendAllAsync(List<PushMessage> messages, List<PushDevice> targets, CancellationToken token)
        {
            int accepted = 0;
            for (int i = 0; i < messages.Count; i += ExpoPushTransport.MaxMessagesPerRequest)
            {
                List<PushMessage> batch = messages.Skip(i).Take(ExpoPushTransport.MaxMessagesPerRequest).ToList();
                List<PushDevice> batchTargets = targets.Skip(i).Take(ExpoPushTransport.MaxMessagesPerRequest).ToList();
                try
                {
                    List<PushTicket> tickets = await SendBatchWithRetryAsync(batch, token).ConfigureAwait(false);
                    accepted += await ProcessTicketsAsync(tickets, batchTargets, token).ConfigureAwait(false);
                }
                catch (PushTransportException ex)
                {
                    _Logging.Warn(_Header + "push batch of " + batch.Count + " failed: " + ex.Message);
                }
            }

            return accepted;
        }

        private async Task<List<PushTicket>> SendBatchWithRetryAsync(List<PushMessage> batch, CancellationToken token)
        {
            string? accessToken = AccessToken();
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    return await _Transport.SendAsync(batch, accessToken, token).ConfigureAwait(false);
                }
                catch (PushTransportException ex) when (ex.Transient && attempt < _MaxAttempts)
                {
                    TimeSpan delay = TimeSpan.FromTicks(_RetryBaseDelay.Ticks * (1L << Math.Min(attempt - 1, 10)));
                    _Logging.Debug(_Header + "transient push failure (attempt " + attempt + " of " + _MaxAttempts + "): " + ex.Message + "; retrying in " + delay.TotalSeconds + "s");
                    if (delay > TimeSpan.Zero) await Task.Delay(delay, _Time, token).ConfigureAwait(false);
                }
            }
        }

        private async Task<int> ProcessTicketsAsync(List<PushTicket> tickets, List<PushDevice> targets, CancellationToken token)
        {
            int accepted = 0;
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            for (int i = 0; i < tickets.Count && i < targets.Count; i++)
            {
                PushTicket ticket = tickets[i];
                PushDevice device = targets[i];
                if (ticket.Ok)
                {
                    accepted++;
                    if (!String.IsNullOrEmpty(ticket.TicketId))
                    {
                        lock (_StateLock)
                        {
                            if (_PendingReceipts.Count < _MaxPendingReceipts)
                                _PendingReceipts[ticket.TicketId!] = new PushPendingReceipt { TicketId = ticket.TicketId!, DeviceId = device.Id, SentUtc = now };
                        }
                    }

                    continue;
                }

                if (ticket.Error == PushErrorCodeEnum.DeviceNotRegistered)
                {
                    await DeactivateAsync(device.Id, "ticket", token).ConfigureAwait(false);
                }
                else
                {
                    _Logging.Warn(_Header + "push to device " + device.Id + " rejected with " + ticket.Error + ": " + ticket.Message);
                }
            }

            return accepted;
        }

        private async Task<bool> DeactivateAsync(string deviceId, string source, CancellationToken token)
        {
            try
            {
                bool updated = await _Database.PushDevices.SetActiveAsync(deviceId, false, token).ConfigureAwait(false);
                if (updated) _Logging.Info(_Header + "deactivated device " + deviceId + " (DeviceNotRegistered " + source + ")");
                return updated;
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not deactivate device " + deviceId + ": " + ex.Message);
                return false;
            }
        }

        private void Forget(string ticketId)
        {
            lock (_StateLock) _PendingReceipts.Remove(ticketId);
        }

        private string? AccessToken()
        {
            string? token = _Settings.Push.ExpoAccessToken;
            return String.IsNullOrWhiteSpace(token) ? null : token;
        }

        private static void Say(PushOccurrence occurrence, string titleKey, string bodyKey, params string?[] namesAndValues)
        {
            occurrence.TitleMessage = new ServerMessage(titleKey);
            occurrence.BodyMessage = new ServerMessage(bodyKey, namesAndValues);
        }

        private static void Say(PushTestResult result, string key)
        {
            result.MessageKey = key;
            result.Message = new ServerMessage(key).Text;
        }

        private static void Say(PushMessage message, ServerMessage? title, ServerMessage? body, string? locale, ServerMessageCatalog? catalog)
        {
            message.Title = PushContentFormatter.Title(Word(title, locale, catalog));
            message.Body = PushContentFormatter.Body(Word(body, locale, catalog));
            message.Data.TitleKey = title?.Key;
            message.Data.MessageKey = body?.Key;
            message.Data.MessageParams = body?.CopyParams();
        }

        private static string Word(ServerMessage? message, string? locale, ServerMessageCatalog? catalog)
        {
            if (message == null) return String.Empty;
            return catalog == null ? message.Text : catalog.Word(message, locale);
        }

        private static string LoginName(ArmadaEvent evt)
        {
            if (String.IsNullOrEmpty(evt.Payload)) return evt.EntityId ?? String.Empty;
            try
            {
                return JsonSerializer.Deserialize<RuntimeLoginChange>(evt.Payload)?.Name ?? String.Empty;
            }
            catch (JsonException)
            {
                return evt.EntityId ?? String.Empty;
            }
        }

        #endregion
    }
}
