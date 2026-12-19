namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// CLI tool permissions: answers the permission prompts CLI captains raise for their own tools (through the
    /// <c>cli_permission_prompt</c> MCP tool), applies remembered rules, holds a prompt until an approver decides, parks it
    /// when nobody does, and manages rules and the policies of captains, employees and conversations. Errors are typed:
    /// <see cref="KeyNotFoundException"/> for a missing or invisible entity, <see cref="UnauthorizedAccessException"/>
    /// for a caller who may not act, <see cref="ArgumentException"/> for bad input, and
    /// <see cref="InvalidOperationException"/> for a request that is no longer pending.
    /// </summary>
    /// <remarks>Thread safety: waiting prompts are tracked in a concurrent dictionary and every decision is a database
    /// compare-and-set, so concurrent decisions, expiry, and cancellation are mutually exclusive.</remarks>
    public class CliPermissionService
    {
        #region Public-Members

        /// <summary>
        /// Start of the key of the note that brings a conversation the answer to a prompt that stopped its turn.
        /// </summary>
        public const string AnswerNoteKey = "cli-answer:";

        /// <summary>
        /// Event type announced when a request starts waiting for an approver, and again when it is parked (ParkedUtc is set).
        /// </summary>
        public const string RequestedEvent = "cli_permission.requested";

        /// <summary>
        /// Event type announced when a waiting request is decided, expires, or is cancelled.
        /// </summary>
        public const string ResolvedEvent = "cli_permission.resolved";

        /// <summary>
        /// Parks and resumes missions, or null: their prompts are then parked without stopping the run.
        /// </summary>
        public ICliPermissionParking? Missions { get; set; } = null;

        /// <summary>
        /// Parks and resumes the turns of a conversation, or null: the CLI is then told that nobody has answered yet, and the
        /// decision applies when the conversation asks for the same call again.
        /// </summary>
        public ICliPermissionParking? Turns { get; set; } = null;

        /// <summary>
        /// Called with an event type (<see cref="RequestedEvent"/> or <see cref="ResolvedEvent"/>) and the request; the
        /// Admiral delivers it to the request's approvers and owner.
        /// </summary>
        public Action<string, CliPermissionRequest>? OnRequestEvent { get; set; } = null;

        /// <summary>
        /// Thread service used to post the permission card into an Ask thread, or null.
        /// </summary>
        public ConversationService? Conversations { get; set; } = null;

        /// <summary>
        /// Decides every tool call of a Publish stage (AG-8.12), or null when there is no release pipeline.
        /// </summary>
        public Armada.Core.Services.Releases.IPublishStageGate? PublishStage { get; set; } = null;

        /// <summary>
        /// Longest wait of a prompt that Mux holds. Mux 3.0.0 cancels an MCP call after 100 seconds, whatever
        /// <c>--permission-prompt-timeout</c> says, so Armada parks the request before that.
        /// </summary>
        public static readonly TimeSpan MuxPromptWait = TimeSpan.FromSeconds(85);

        /// <summary>
        /// How long a prompt waits for a decision instead of Permissions.PromptParkSeconds, or null (the setting).
        /// Lets hosts and tests use a shorter wait than the setting's 10-second minimum.
        /// </summary>
        public TimeSpan? PromptTimeoutOverride { get; set; } = null;

        /// <summary>
        /// Posts the CliPermission card of a thread-scoped request into its Ask thread, or null to use
        /// <see cref="Conversations"/> (<see cref="ConversationService.AppendCliPermissionCardAsync"/>). The poster sets the
        /// request's MessageId once the card is linked; a poster that throws before that leaves the card unposted.
        /// </summary>
        public Func<Conversation, ConversationMessage, CliPermissionRequest, CancellationToken, Task<ConversationMessage>>? CardPoster { get; set; } = null;

        /// <summary>
        /// Waits out the backoff before the one retry of a transient store or card failure (default
        /// <see cref="Task.Delay(TimeSpan, CancellationToken)"/>). Tests replace it with a gate so no test sleeps.
        /// </summary>
        /// <exception cref="ArgumentNullException">Thrown when set to null.</exception>
        public Func<TimeSpan, CancellationToken, Task> RetryDelay
        {
            get => _RetryDelay;
            set => _RetryDelay = value ?? throw new ArgumentNullException(nameof(RetryDelay));
        }

        /// <summary>
        /// Backoff before retrying a store or card post that failed with a transient database error (for example SQLite
        /// "database is locked" after its busy timeout). There is one retry, and only while the backoff fits before the
        /// prompt's expiry; after that the prompt is denied.
        /// </summary>
        public static readonly TimeSpan TransientRetryBackoff = TimeSpan.FromMilliseconds(250);

        /// <summary>
        /// Number of prompts currently waiting in this process.
        /// </summary>
        public int WaitingCount => _Waiters.Count;

        /// <summary>
        /// A prompt whose request and Ask card took longer than this to set up is logged as a warning with its step
        /// timings, so a slow store or card post shows up in the log.
        /// </summary>
        public static readonly TimeSpan SlowSetupThreshold = TimeSpan.FromSeconds(5);

        #endregion

        #region Private-Members

        private readonly string _Header = "[CliPermissionService] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly ConcurrentDictionary<string, TaskCompletionSource<bool>> _Waiters = new ConcurrentDictionary<string, TaskCompletionSource<bool>>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, CliPermissionPromptProgress> _InFlight = new ConcurrentDictionary<string, CliPermissionPromptProgress>(StringComparer.Ordinal);
        private Func<TimeSpan, CancellationToken, Task> _RetryDelay = (TimeSpan delay, CancellationToken token) => Task.Delay(delay, token);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Admiral settings (Permissions section, read live).</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public CliPermissionService(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Answer one permission prompt: a matching deny rule denies and a matching allow rule allows immediately;
        /// a decision given on a parked request of the same mission or conversation for the same call applies next; otherwise
        /// a pending request is stored, announced, and held until an approver decides or <paramref name="token"/> is
        /// cancelled. After Permissions.PromptParkSeconds it is parked: the run is stopped, the request stays open, and the
        /// answer resumes the work. Only a run dispatched with Approve as its timeout decision is answered by the clock. When the request cannot be shown
        /// to anyone who could decide it (storing it or posting its Ask card fails, after one retry of a transient
        /// failure), it is denied at once with <see cref="CliPermissionDecisionSourceEnum.DeliveryFailed"/> and the
        /// reason. Every prompt is recorded.
        /// </summary>
        /// <param name="context">The captain session (resolved from its run token).</param>
        /// <param name="toolName">Tool name as the CLI reported it.</param>
        /// <param name="inputJson">Tool input JSON object text (never persisted unredacted).</param>
        /// <param name="token">Cancellation token (the MCP call).</param>
        /// <returns>The outcome; never null.</returns>
        /// <exception cref="ArgumentException">Thrown when the tool name is empty.</exception>
        public async Task<CliPermissionPromptOutcome> PromptAsync(CliPermissionPromptContext context, string toolName, string? inputJson, CancellationToken token = default)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (String.IsNullOrWhiteSpace(toolName)) throw new ArgumentException("tool_name is required.", nameof(toolName));
            string trimmedTool = toolName.Trim();
            if (trimmedTool.Length > 256) throw new ArgumentException("tool_name is too long.", nameof(toolName));
            string input = String.IsNullOrWhiteSpace(inputJson) ? "{}" : inputJson!;
            // A tool called through call_read_tool or call_acting_tool is judged as itself, so a rule about it holds on both ways.
            FoundToolCall? found = FoundToolCall.Read(trimmedTool, input);
            if (found != null)
            {
                trimmedTool = found.PrefixedName;
                if (trimmedTool.Length > 256) throw new ArgumentException("tool_name is too long.", nameof(toolName));
                input = found.ArgumentsJson;
            }

            CliPermissionRequest request = new CliPermissionRequest();
            request.TenantId = context.TenantId;
            request.UserId = context.UserId;
            request.CaptainId = context.CaptainId;
            request.MissionId = context.MissionId;
            request.VoyageId = context.VoyageId;
            request.VesselId = context.VesselId;
            request.ConversationId = context.ConversationId;
            request.Runtime = context.Runtime;
            request.ToolName = trimmedTool;
            request.InputText = Clip(SecretRedactor.Redact(input), 16000);
            request.SummaryText = SecretRedactor.Redact(CliPermissionRuleMatcher.Summarize(trimmedTool, input));
            request.SuggestedRule = SecretRedactor.Redact(CliPermissionRuleMatcher.SuggestRule(trimmedTool, input));
            request.CreatedUtc = DateTime.UtcNow;
            Voyage? approvalVoyage = String.IsNullOrEmpty(context.VoyageId) ? null : await _Database.Voyages.ReadAsync(context.VoyageId, token).ConfigureAwait(false);
            RunApprovalOptions? approvalOptions = approvalVoyage?.ApprovalOptions;
            request.TimeoutDecision = approvalOptions?.TimeoutDecision == ApprovalTimeoutDecisionEnum.Approve ? ApprovalTimeoutDecisionEnum.Approve : null;
            request.EmployeeId = context.EmployeeId;
            request.ExecutiveId = context.ExecutiveId;
            request.InputKey = CliPermissionInputKey.Of(trimmedTool, input);
            TimeSpan timeout = PromptTimeoutOverride ?? TimeSpan.FromSeconds(approvalOptions?.TimeoutSeconds ?? _Settings.Permissions.PromptParkSeconds);
            // Mux gives up on the call itself before a longer wait ends, and then nothing would be left to answer. An answer by
            // the clock keeps the time the person set.
            if (context.Runtime == AgentRuntimeEnum.Mux && request.TimeoutDecision == null && timeout > MuxPromptWait) timeout = MuxPromptWait;
            request.ExpiresUtc = request.CreatedUtc.Add(timeout);

            CliPermissionPromptProgress progress = new CliPermissionPromptProgress
            {
                RequestId = request.Id,
                ConversationId = request.ConversationId,
                MissionId = request.MissionId,
                ToolName = trimmedTool,
                StartedUtc = request.CreatedUtc,
                StageStartedUtc = request.CreatedUtc
            };
            _InFlight[request.Id] = progress;
            Stopwatch clock = Stopwatch.StartNew();
            List<string> timings = new List<string>();
            try
            {
                // A Publish stage runs its release commands and nothing else. No rule and no person widens that (AG-8.12).
                Armada.Core.Services.Releases.PublishToolDecision? publish = PublishStage == null || context.MissionId == null ? null : await PublishStage.DecideToolAsync(context.MissionId, context.WorkingDirectory, trimmedTool, input, token).ConfigureAwait(false);
                if (publish != null)
                {
                    request.Status = publish.Allowed ? CliPermissionRequestStatusEnum.Allowed : CliPermissionRequestStatusEnum.Denied;
                    request.DecisionSource = publish.Allowed ? CliPermissionDecisionSourceEnum.AllowRule : CliPermissionDecisionSourceEnum.DenyRule;
                    request.DecidedUtc = request.CreatedUtc;
                    request.DecisionMessage = publish.Allowed ? null : publish.Message;
                    request = await _Database.CliPermissionRequests.CreateAsync(request, token).ConfigureAwait(false);
                    _Logging.Info(_Header + request.ToolName + " for captain " + request.CaptainId + " " + request.Status + " by the Publish stage of mission " + context.MissionId);
                    return new CliPermissionPromptOutcome { Allowed = publish.Allowed, Message = publish.Message, Request = request };
                }

                List<CliPermissionRule> rules = await _Database.CliPermissionRules.EnumerateApplicableAsync(context.TenantId, context.CaptainId, context.VesselId, context.EmployeeId, token).ConfigureAwait(false);
                CliPermissionMatchContext matchContext = new CliPermissionMatchContext
                {
                    WorkingDirectory = context.WorkingDirectory,
                    HomeDirectory = SafeHome()
                };
                CliPermissionRuleEvaluation evaluation = CliPermissionRuleMatcher.Evaluate(rules, trimmedTool, input, matchContext);
                if (evaluation.Action.HasValue)
                {
                    bool allow = evaluation.Action.Value == CliPermissionRuleActionEnum.Allow;
                    request.Status = allow ? CliPermissionRequestStatusEnum.Allowed : CliPermissionRequestStatusEnum.Denied;
                    request.DecisionSource = allow ? CliPermissionDecisionSourceEnum.AllowRule : CliPermissionDecisionSourceEnum.DenyRule;
                    request.RuleId = evaluation.Rule?.Id;
                    request.DecidedUtc = request.CreatedUtc;
                    request.DecisionMessage = allow ? null : "Denied by Armada CLI permission rule " + (evaluation.Rule?.Pattern ?? "") + " (" + (evaluation.Rule?.Id ?? "") + ").";
                    request = await _Database.CliPermissionRequests.CreateAsync(request, token).ConfigureAwait(false);
                    _Logging.Info(_Header + request.ToolName + " for captain " + request.CaptainId + " " + request.Status + " by rule " + request.RuleId);
                    return new CliPermissionPromptOutcome { Allowed = allow, Message = request.DecisionMessage ?? String.Empty, Request = request };
                }

                // A turn launched before its thread was set to Bypass (Allow for this conversation) still asks: allow
                // the rest of its calls without asking, as the next turn's Bypass launch would.
                if (await IsConversationBypassedAsync(context.ConversationId, token).ConfigureAwait(false))
                {
                    request.Status = CliPermissionRequestStatusEnum.Allowed;
                    request.DecisionSource = CliPermissionDecisionSourceEnum.ConversationBypass;
                    request.DecidedUtc = request.CreatedUtc;
                    request = await _Database.CliPermissionRequests.CreateAsync(request, token).ConfigureAwait(false);
                    _Logging.Info(_Header + request.ToolName + " for captain " + request.CaptainId + " allowed by thread " + request.ConversationId + " Bypass");
                    return new CliPermissionPromptOutcome { Allowed = true, Message = String.Empty, Request = request };
                }

                CliPermissionPromptOutcome? answered = await AnswerFromParkedAsync(request, token).ConfigureAwait(false);
                if (answered != null) return answered;

                TaskCompletionSource<bool> waiter = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                _Waiters[request.Id] = waiter;
                CliPermissionPromptOutcome? undelivered = null;
                try
                {
                    // A request nobody can see cannot be decided: when storing it (the approvers' inbox and Approvals
                    // entry) or posting its Ask card fails, deny it now instead of holding the captain until the timeout.
                    Advance(progress, CliPermissionPromptStageEnum.Storing, timings);
                    Exception? storeError = await RunWithRetryAsync(request, "store the request", async () =>
                    {
                        request = await _Database.CliPermissionRequests.CreateAsync(request, token).ConfigureAwait(false);
                    }, clock, timeout, token).ConfigureAwait(false);
                    if (storeError != null)
                    {
                        undelivered = await DenyUndeliveredAsync(request, false, storeError).ConfigureAwait(false);
                    }
                    else
                    {
                        _Logging.Info(_Header + "waiting for a decision on " + request.Id + " (" + request.ToolName + ") for captain " + request.CaptainId);
                        Advance(progress, CliPermissionPromptStageEnum.PostingCard, timings);
                        Exception? cardError = await PostCardAsync(request, progress, clock, timeout, token).ConfigureAwait(false);
                        if (cardError != null)
                            undelivered = await DenyUndeliveredAsync(request, true, cardError).ConfigureAwait(false);
                    }

                    if (undelivered == null)
                    {
                        Advance(progress, CliPermissionPromptStageEnum.Announcing, timings);
                        Announce(RequestedEvent, request);
                        Advance(progress, CliPermissionPromptStageEnum.Waiting, timings);
                        TimeSpan setup = DateTime.UtcNow - progress.StartedUtc;
                        if (setup > SlowSetupThreshold)
                            _Logging.Warn(_Header + "slow prompt setup for " + request.Id + " (" + request.ToolName + "): " + (int)setup.TotalMilliseconds + " ms before waiting (" + String.Join(", ", timings) + ")");

                        TimeSpan remaining = request.ExpiresUtc - DateTime.UtcNow;
                        if (remaining < TimeSpan.Zero) remaining = TimeSpan.Zero;
                        Task delay = Task.Delay(remaining, token);
                        Task finished = await Task.WhenAny(waiter.Task, delay).ConfigureAwait(false);
                        Advance(progress, CliPermissionPromptStageEnum.Resolving, timings);
                        if (finished != waiter.Task)
                        {
                            bool cancelled = token.IsCancellationRequested;
                            if (cancelled)
                            {
                                await _Database.CliPermissionRequests.TryDecideAsync(request.Id, CliPermissionRequestStatusEnum.Cancelled,
                                    CliPermissionDecisionSourceEnum.Cancelled, null, null, "The permission request was cancelled before an approver decided.", CancellationToken.None).ConfigureAwait(false);
                            }
                            else if (request.TimeoutDecision == ApprovalTimeoutDecisionEnum.Approve) await ApplyTimeoutAsync(request, CancellationToken.None).ConfigureAwait(false);
                            else await ParkAsync(request, token).ConfigureAwait(false);
                        }
                    }
                }
                finally
                {
                    _Waiters.TryRemove(request.Id, out TaskCompletionSource<bool>? _);
                }

                if (undelivered != null) return undelivered;

                CliPermissionRequest final = await _Database.CliPermissionRequests.ReadAsync(request.Id, CancellationToken.None).ConfigureAwait(false) ?? request;
                if (final.DecisionSource == CliPermissionDecisionSourceEnum.Timeout || final.Status == CliPermissionRequestStatusEnum.Cancelled)
                {
                    Announce(ResolvedEvent, final);
                    await RefreshCardAsync(final).ConfigureAwait(false);
                }

                if (final.Status == CliPermissionRequestStatusEnum.Pending) return new CliPermissionPromptOutcome { Allowed = false, Message = ParkedMessage(final), Request = final };

                bool allowed = final.Status == CliPermissionRequestStatusEnum.Allowed;
                string answer = allowed ? String.Empty : DenialMessage(final);
                return new CliPermissionPromptOutcome { Allowed = allowed, Message = answer, Request = final };
            }
            finally
            {
                _InFlight.TryRemove(request.Id, out CliPermissionPromptProgress? _);
            }
        }

        /// <summary>
        /// Snapshots of the prompts still running in this process (diagnostics): each one's request, current step, and
        /// how long it has been there, so a prompt that stalls before its request or Ask card appears shows the step it
        /// is stuck in.
        /// </summary>
        /// <returns>Snapshots, oldest first; never null.</returns>
        public List<CliPermissionPromptProgress> GetInFlightPrompts()
        {
            List<CliPermissionPromptProgress> list = new List<CliPermissionPromptProgress>();
            foreach (CliPermissionPromptProgress progress in _InFlight.Values)
            {
                lock (progress) list.Add(progress.Clone());
            }

            return list.OrderBy(p => p.StartedUtc).ToList();
        }

        /// <summary>
        /// Decide a pending request.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="requestId">Request identifier.</param>
        /// <param name="decision">Decision.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The decided request, decorated for the caller.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the request does not exist or is not visible.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not decide (or remember, or allow for the conversation).</exception>
        /// <exception cref="ArgumentException">Thrown for an invalid rule pattern or scope.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the request is no longer pending.</exception>
        public async Task<CliPermissionRequest> DecideAsync(AuthContext caller, string requestId, CliPermissionDecisionRequest decision, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (decision == null) throw new ArgumentNullException(nameof(decision));
            if (CliPermissionAccess.IsCaptainSession(caller))
                throw new UnauthorizedAccessException("A captain session cannot decide CLI permission requests.");

            CliPermissionRequest request = await ReadVisibleAsync(caller, requestId, token).ConfigureAwait(false);
            if (!CliPermissionAccess.CanDecide(caller, request, _Settings.Permissions))
                throw new UnauthorizedAccessException("Only an admin can decide this CLI permission request" + (_Settings.Permissions.AllowOwnerApproval ? "." : " (Permissions.AllowOwnerApproval is off)."));
            if (request.Status != CliPermissionRequestStatusEnum.Pending)
                throw await NoLongerPendingAsync(caller, request.Id, token).ConfigureAwait(false);

            if (request.TimeoutDecision == ApprovalTimeoutDecisionEnum.Approve && request.ExpiresUtc <= DateTime.UtcNow)
            {
                await ApplyTimeoutAsync(request, token).ConfigureAwait(false);
                if (_Waiters.TryGetValue(request.Id, out TaskCompletionSource<bool>? expiredWaiter)) expiredWaiter.TrySetResult(false);
                throw new InvalidOperationException("The approval timer has expired; the answer chosen for the run applies.");
            }

            Conversation? bypassThread = null;
            if (decision.Decision == CliPermissionDecisionEnum.AllowForConversation)
            {
                if (!CliPermissionAccess.CanAllowForConversation(caller, request))
                    throw new UnauthorizedAccessException("Only the conversation's owner, when an admin, can allow every CLI tool call in the conversation.");
                bypassThread = await _Database.Conversations.ReadByIdAsync(request.ConversationId!, token).ConfigureAwait(false);
                if (bypassThread == null) throw new KeyNotFoundException("Thread not found.");
            }

            string? ruleId = null;
            if (decision.Decision == CliPermissionDecisionEnum.AllowAndRemember)
            {
                if (!CliPermissionAccess.CanRemember(caller, request))
                    throw new UnauthorizedAccessException("Only an admin can remember a CLI permission decision as a rule.");
                CliPermissionRule rule = new CliPermissionRule();
                rule.Pattern = String.IsNullOrWhiteSpace(decision.RulePattern) ? (request.SuggestedRule ?? request.ToolName) : decision.RulePattern!;
                rule.Action = CliPermissionRuleActionEnum.Allow;
                rule.Scope = decision.RuleScope;
                rule.TenantId = request.TenantId;
                rule.VesselId = decision.RuleScope == CliPermissionRuleScopeEnum.Vessel ? request.VesselId : null;
                rule.CaptainId = decision.RuleScope == CliPermissionRuleScopeEnum.Captain ? request.CaptainId : null;
                rule.EmployeeId = decision.RuleScope == CliPermissionRuleScopeEnum.Employee ? request.EmployeeId : null;
                rule.Description = "Remembered from " + request.Id;
                rule = await CreateRuleAsync(caller, rule, token).ConfigureAwait(false);
                ruleId = rule.Id;
            }

            bool allow = decision.Decision != CliPermissionDecisionEnum.Deny;
            string? message = String.IsNullOrWhiteSpace(decision.Message) ? null : Clip(decision.Message!.Trim(), 2000);
            bool decided = await _Database.CliPermissionRequests.TryDecideAsync(
                request.Id,
                allow ? CliPermissionRequestStatusEnum.Allowed : CliPermissionRequestStatusEnum.Denied,
                CliPermissionDecisionSourceEnum.Approver,
                ruleId,
                caller.UserId,
                message,
                token).ConfigureAwait(false);
            if (!decided)
            {
                // Lost the race with another decision or the expiry: do not leave a remembered rule behind.
                if (ruleId != null) await _Database.CliPermissionRules.DeleteAsync(ruleId, CancellationToken.None).ConfigureAwait(false);
                throw await NoLongerPendingAsync(caller, request.Id, token).ConfigureAwait(false);
            }

            CliPermissionRequest updated = await _Database.CliPermissionRequests.ReadAsync(request.Id, token).ConfigureAwait(false) ?? request;
            _Logging.Info(_Header + request.Id + " (" + request.ToolName + ") " + updated.Status + " by " + caller.UserId + (ruleId != null ? " with rule " + ruleId : ""));
            if (_Waiters.TryGetValue(request.Id, out TaskCompletionSource<bool>? waiter)) waiter.TrySetResult(allow);
            Announce(ResolvedEvent, updated);
            await RefreshCardAsync(updated).ConfigureAwait(false);
            if (bypassThread != null)
            {
                await ApplyConversationPolicyAsync(caller, bypassThread, CliPermissionPolicyEnum.Bypass, token).ConfigureAwait(false);
                await AllowPendingForConversationAsync(bypassThread.Id, caller.UserId).ConfigureAwait(false);
            }

            await ResumeAsync(updated).ConfigureAwait(false);
            await DecorateAsync(caller, updated, token).ConfigureAwait(false);
            return updated;
        }

        /// <summary>
        /// Read one request visible to the caller.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="requestId">Request identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The request, decorated for the caller.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when missing or not visible.</exception>
        public async Task<CliPermissionRequest> GetAsync(AuthContext caller, string requestId, CancellationToken token = default)
        {
            CliPermissionRequest request = await ReadVisibleAsync(caller, requestId, token).ConfigureAwait(false);
            await DecorateAsync(caller, request, token).ConfigureAwait(false);
            return request;
        }

        /// <summary>
        /// List requests visible to the caller, newest first.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Filters (the tenant is narrowed to the caller's for non-admins).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Requests decorated for the caller.</returns>
        public async Task<List<CliPermissionRequest>> ListAsync(AuthContext caller, CliPermissionRequestQuery? query, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (CliPermissionAccess.IsCaptainSession(caller)) return new List<CliPermissionRequest>();
            CliPermissionRequestQuery effective = query ?? new CliPermissionRequestQuery();
            if (!caller.IsAdmin)
            {
                effective.TenantId = caller.TenantId;
                if (!caller.IsTenantAdmin) effective.UserId = caller.UserId;
            }

            List<CliPermissionRequest> rows = await _Database.CliPermissionRequests.EnumerateAsync(effective, token).ConfigureAwait(false);
            List<CliPermissionRequest> visible = rows.Where(r => CliPermissionAccess.CanView(caller, r)).ToList();
            foreach (CliPermissionRequest request in visible) await DecorateAsync(caller, request, token).ConfigureAwait(false);
            return visible;
        }

        /// <summary>
        /// One page of the CLI permission requests the caller may see, newest first, with the total. Callers that are not
        /// admins are held to their tenant (and, for regular users, to their own requests); captain sessions get an empty page.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Filters and paging, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArgumentNullException">caller is null.</exception>
        public async Task<EnumerationResult<CliPermissionRequest>> EnumerateAsync(AuthContext caller, CliPermissionRequestQuery? query, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            CliPermissionRequestQuery effective = query ?? new CliPermissionRequestQuery();
            if (CliPermissionAccess.IsCaptainSession(caller)) return EnumerationResult<CliPermissionRequest>.Create(effective, new List<CliPermissionRequest>(), 0);
            if (!caller.IsAdmin)
            {
                effective.TenantId = caller.TenantId;
                if (!caller.IsTenantAdmin) effective.UserId = caller.UserId;
            }

            // The tenant and user filters above are exactly CliPermissionAccess.CanView, so the database total is the visible total.
            EnumerationResult<CliPermissionRequest> page = await _Database.CliPermissionRequests.EnumeratePageAsync(effective, token).ConfigureAwait(false);
            page.Objects = page.Objects.Where(r => CliPermissionAccess.CanView(caller, r)).ToList();
            foreach (CliPermissionRequest request in page.Objects) await DecorateAsync(caller, request, token).ConfigureAwait(false);
            return page;
        }

        /// <summary>
        /// Fill in names, the thread title (for the owner), and the caller's CanDecide/CanRemember flags.
        /// </summary>
        /// <param name="caller">Caller, or null for no caller-specific flags.</param>
        /// <param name="request">Request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task DecorateAsync(AuthContext? caller, CliPermissionRequest request, CancellationToken token = default)
        {
            if (request == null) return;
            try
            {
                if (!String.IsNullOrEmpty(request.CaptainId))
                    request.CaptainName = (await _Database.Captains.ReadAsync(request.CaptainId!, token).ConfigureAwait(false))?.Name;
                if (!String.IsNullOrEmpty(request.VesselId))
                    request.VesselName = (await _Database.Vessels.ReadAsync(request.VesselId!, token).ConfigureAwait(false))?.Name;
                if (!String.IsNullOrEmpty(request.MissionId))
                    request.MissionTitle = (await _Database.Missions.ReadAsync(request.MissionId!, token).ConfigureAwait(false))?.Title;
                if (!String.IsNullOrEmpty(request.ConversationId) && caller != null && String.Equals(caller.UserId, request.UserId, StringComparison.Ordinal))
                    request.ConversationTitle = (await _Database.Conversations.ReadByIdAsync(request.ConversationId!, token).ConfigureAwait(false))?.Title;
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Debug(_Header + "could not decorate " + request.Id + ": " + ex.Message);
            }

            request.CanDecide = caller != null && request.Status == CliPermissionRequestStatusEnum.Pending && CliPermissionAccess.CanDecide(caller, request, _Settings.Permissions);
            request.CanRemember = request.CanDecide && caller != null && CliPermissionAccess.CanRemember(caller, request);
            request.CanAllowForConversation = request.CanDecide && caller != null && CliPermissionAccess.CanAllowForConversation(caller, request);
        }

        /// <summary>
        /// Cancel the pending requests of an Ask thread or a mission (the turn or mission ended). Parked requests stay open.
        /// </summary>
        /// <param name="conversationId">Thread, or null.</param>
        /// <param name="missionId">Mission, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of requests cancelled.</returns>
        public async Task<int> CancelPendingAsync(string? conversationId, string? missionId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(conversationId) && String.IsNullOrEmpty(missionId)) return 0;
            CliPermissionRequestQuery query = new CliPermissionRequestQuery { Status = CliPermissionRequestStatusEnum.Pending, ConversationId = conversationId, MissionId = missionId, MaxResults = 1000 };
            List<CliPermissionRequest> pending = await _Database.CliPermissionRequests.EnumerateAsync(query, token).ConfigureAwait(false);
            int cancelled = 0;
            foreach (CliPermissionRequest request in pending)
            {
                // The run of a parked request ended because it was parked.
                if (request.ParkedUtc.HasValue) continue;
                if (await CancelOneAsync(request, "The session ended before an approver decided.").ConfigureAwait(false)) cancelled++;
            }

            return cancelled;
        }

        /// <summary>
        /// Resolve pending requests that no call in this process is waiting for (for example after a restart) or whose
        /// expiry has passed. A parked request stays open until it is answered or its mission or conversation is over, and work
        /// that waits for no open request any more is resumed. Run at startup and periodically.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of requests resolved.</returns>
        public async Task<int> SweepAsync(CancellationToken token = default)
        {
            CliPermissionRequestQuery query = new CliPermissionRequestQuery { Status = CliPermissionRequestStatusEnum.Pending, MaxResults = 1000 };
            List<CliPermissionRequest> pending = await _Database.CliPermissionRequests.EnumerateAsync(query, token).ConfigureAwait(false);
            int resolved = 0;
            DateTime now = DateTime.UtcNow;
            foreach (CliPermissionRequest request in pending)
            {
                if (_Waiters.ContainsKey(request.Id))
                {
                    // The waiting call resolves its own expiry; only signal a waiter that outlived its expiry.
                    if (request.TimeoutDecision == ApprovalTimeoutDecisionEnum.Approve && request.ExpiresUtc.AddSeconds(30) < now && _Waiters.TryGetValue(request.Id, out TaskCompletionSource<bool>? stuck))
                    {
                        if (await ApplyTimeoutAsync(request, token).ConfigureAwait(false))
                        {
                            resolved++;
                            CliPermissionRequest? decided = await _Database.CliPermissionRequests.ReadAsync(request.Id, token).ConfigureAwait(false);
                            if (decided != null) { Announce(ResolvedEvent, decided); await RefreshCardAsync(decided).ConfigureAwait(false); }
                        }
                        stuck.TrySetResult(false);
                    }

                    continue;
                }

                if (request.ParkedUtc.HasValue)
                {
                    if (await IsOverAsync(request, token).ConfigureAwait(false) && await CancelOneAsync(request, "The work this request belonged to is over.").ConfigureAwait(false)) resolved++;
                    continue;
                }

                if (await CancelOneAsync(request, "The Admiral is no longer waiting for this request (it restarted or the session ended).").ConfigureAwait(false)) resolved++;
            }

            if (Missions != null) resolved += await Missions.ReconcileAsync(token).ConfigureAwait(false);
            if (Turns != null) resolved += await Turns.ReconcileAsync(token).ConfigureAwait(false);
            return resolved;
        }

        /// <summary>
        /// One page of the rules visible to the caller: the caller's tenant plus rules for every tenant (global admins see
        /// all), newest first, counted and cut in the database. A captain session sees no rules.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Filters, or null for none.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page with exact totals for the caller.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<EnumerationResult<CliPermissionRule>> EnumerateRulesAsync(AuthContext caller, CliPermissionRuleQuery? query, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            CliPermissionRuleQuery effective = query ?? new CliPermissionRuleQuery();
            if (CliPermissionAccess.IsCaptainSession(caller)) return EnumerationResult<CliPermissionRule>.Create(effective, new List<CliPermissionRule>(), 0);

            if (!caller.IsAdmin) effective.TenantId = caller.TenantId;
            return await _Database.CliPermissionRules.EnumeratePageAsync(effective, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Read one rule visible to the caller.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="ruleId">Rule identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The rule.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when missing or not visible.</exception>
        public async Task<CliPermissionRule> GetRuleAsync(AuthContext caller, string ruleId, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (String.IsNullOrWhiteSpace(ruleId) || CliPermissionAccess.IsCaptainSession(caller)) throw new KeyNotFoundException("CLI permission rule not found.");
            CliPermissionRule? rule = await _Database.CliPermissionRules.ReadAsync(ruleId, token).ConfigureAwait(false);
            if (rule == null) throw new KeyNotFoundException("CLI permission rule not found.");
            if (!caller.IsAdmin && rule.TenantId != null && !String.Equals(rule.TenantId, caller.TenantId, StringComparison.Ordinal))
                throw new KeyNotFoundException("CLI permission rule not found.");
            return rule;
        }

        /// <summary>
        /// Create a rule. Global admins may create rules for any tenant or (with no tenant) for every tenant; tenant
        /// admins create rules for their own tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="rule">Rule (pattern, action, scope, vessel, captain or employee, description, optional tenant).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The created rule.</returns>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is not an admin.</exception>
        /// <exception cref="ArgumentException">Thrown for an invalid pattern or a missing scope target id.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the vessel, captain or employee is not visible to the caller.</exception>
        public async Task<CliPermissionRule> CreateRuleAsync(AuthContext caller, CliPermissionRule rule, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (rule == null) throw new ArgumentException("A rule is required.", nameof(rule));
            if (CliPermissionAccess.IsCaptainSession(caller) || !(caller.IsAdmin || caller.IsTenantAdmin))
                throw new UnauthorizedAccessException("Only an admin can create CLI permission rules.");

            CliPermissionRule created = new CliPermissionRule();
            created.Pattern = CliPermissionRuleParser.Parse(rule.Pattern).Raw;
            created.Action = rule.Action;
            created.Scope = rule.Scope;
            created.Description = String.IsNullOrWhiteSpace(rule.Description) ? null : Clip(rule.Description!.Trim(), 1000);
            created.CreatedByUserId = caller.UserId;
            created.TenantId = caller.IsAdmin ? (String.IsNullOrWhiteSpace(rule.TenantId) ? null : rule.TenantId) : caller.TenantId;

            if (created.Scope == CliPermissionRuleScopeEnum.Vessel)
            {
                if (String.IsNullOrWhiteSpace(rule.VesselId)) throw new ArgumentException("A Vessel rule requires vesselId.", nameof(rule));
                Vessel? vessel = await _Database.Vessels.ReadAsync(rule.VesselId!, token).ConfigureAwait(false);
                if (vessel == null || (!caller.IsAdmin && !String.Equals(vessel.TenantId, caller.TenantId, StringComparison.Ordinal)))
                    throw new KeyNotFoundException("Vessel " + rule.VesselId + " was not found.");
                created.VesselId = vessel.Id;
                created.TenantId = vessel.TenantId;
            }
            else if (created.Scope == CliPermissionRuleScopeEnum.Captain)
            {
                if (String.IsNullOrWhiteSpace(rule.CaptainId)) throw new ArgumentException("A Captain rule requires captainId.", nameof(rule));
                Captain? captain = await _Database.Captains.ReadAsync(rule.CaptainId!, token).ConfigureAwait(false);
                if (captain == null || (!caller.IsAdmin && !String.Equals(captain.TenantId, caller.TenantId, StringComparison.Ordinal)))
                    throw new KeyNotFoundException("Captain " + rule.CaptainId + " was not found.");
                created.CaptainId = captain.Id;
                created.TenantId = captain.TenantId;
            }
            else if (created.Scope == CliPermissionRuleScopeEnum.Employee)
            {
                if (String.IsNullOrWhiteSpace(rule.EmployeeId)) throw new ArgumentException("An Employee rule requires employeeId.", nameof(rule));
                Employee employee = await ReadEmployeeAsync(caller, rule.EmployeeId, token).ConfigureAwait(false);
                created.EmployeeId = employee.Id;
                created.TenantId = employee.TenantId;
            }

            created = await _Database.CliPermissionRules.CreateAsync(created, token).ConfigureAwait(false);
            _Logging.Info(_Header + "rule " + created.Id + " " + created.Action + " " + created.Pattern + " (" + created.Scope + ") created by " + caller.UserId);
            return created;
        }

        /// <summary>
        /// Update a rule's pattern, action, and description.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="ruleId">Rule identifier.</param>
        /// <param name="update">New values.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated rule.</returns>
        public async Task<CliPermissionRule> UpdateRuleAsync(AuthContext caller, string ruleId, CliPermissionRule update, CancellationToken token = default)
        {
            if (update == null) throw new ArgumentException("A rule is required.", nameof(update));
            CliPermissionRule rule = await GetRuleAsync(caller, ruleId, token).ConfigureAwait(false);
            RequireRuleAdmin(caller, rule);
            rule.Pattern = CliPermissionRuleParser.Parse(update.Pattern).Raw;
            rule.Action = update.Action;
            rule.Description = String.IsNullOrWhiteSpace(update.Description) ? null : Clip(update.Description!.Trim(), 1000);
            return await _Database.CliPermissionRules.UpdateAsync(rule, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Delete a rule.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="ruleId">Rule identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task DeleteRuleAsync(AuthContext caller, string ruleId, CancellationToken token = default)
        {
            CliPermissionRule rule = await GetRuleAsync(caller, ruleId, token).ConfigureAwait(false);
            RequireRuleAdmin(caller, rule);
            await _Database.CliPermissionRules.DeleteAsync(rule.Id, token).ConfigureAwait(false);
            _Logging.Info(_Header + "rule " + rule.Id + " deleted by " + caller.UserId);
        }

        /// <summary>
        /// Set or clear a captain's policy. Requires a global admin or a tenant admin of the captain's tenant (the same
        /// rule as editing a captain).
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="captainId">Captain identifier.</param>
        /// <param name="policy">Policy, or null to inherit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The captain as stored.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the captain is missing or not visible.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is not an admin of the captain's tenant.</exception>
        public async Task<Captain> SetCaptainPolicyAsync(AuthContext caller, string captainId, CliPermissionPolicyEnum? policy, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (String.IsNullOrWhiteSpace(captainId)) throw new KeyNotFoundException("Captain not found.");
            Captain? captain = await _Database.Captains.ReadAsync(captainId, token).ConfigureAwait(false);
            if (captain == null || (!caller.IsAdmin && !String.Equals(captain.TenantId, caller.TenantId, StringComparison.Ordinal)))
                throw new KeyNotFoundException("Captain not found.");
            if (!CliPermissionAccess.IsAdminFor(caller, captain.TenantId))
                throw new UnauthorizedAccessException("Only an admin can change a captain's CLI tool permission policy.");
            await _Database.Captains.UpdateCliPermissionPolicyAsync(captain.Id, policy, token).ConfigureAwait(false);
            _Logging.Info(_Header + "captain " + captain.Id + " CLI permission policy set to " + (policy?.ToString() ?? "inherit") + " by " + caller.UserId);
            return await _Database.Captains.ReadAsync(captain.Id, token).ConfigureAwait(false) ?? captain;
        }

        /// <summary>
        /// Set or clear an employee's policy. Requires a global admin or a tenant admin of the employee's tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee identifier.</param>
        /// <param name="policy">Policy, or null to inherit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee as stored.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the employee is missing or not visible.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is not an admin of the employee's tenant.</exception>
        public async Task<Employee> SetEmployeePolicyAsync(AuthContext caller, string employeeId, CliPermissionPolicyEnum? policy, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            Employee employee = await ReadEmployeeAsync(caller, employeeId, token).ConfigureAwait(false);
            if (CliPermissionAccess.IsCaptainSession(caller) || !CliPermissionAccess.IsAdminFor(caller, employee.TenantId))
                throw new UnauthorizedAccessException("Only an admin can change an employee's CLI tool permission policy.");
            await _Database.Employees.UpdateCliPermissionPolicyAsync(employee.TenantId!, employee.Id, policy, token).ConfigureAwait(false);
            _Logging.Info(_Header + "employee " + employee.Id + " CLI permission policy set to " + (policy?.ToString() ?? "inherit") + " by " + caller.UserId);
            return await _Database.Employees.ReadAsync(employee.Id, token).ConfigureAwait(false) ?? employee;
        }

        #endregion

        #region Private-Methods

        private async Task<InvalidOperationException> NoLongerPendingAsync(AuthContext caller, string requestId, CancellationToken token)
        {
            AlreadyAnsweredDetail? given = await new GivenAnswerReader(_Database).ReadAsync(caller.TenantId, requestId, token).ConfigureAwait(false);
            if (given != null) return new AlreadyAnsweredException(given, caller.UserId);
            CliPermissionRequest? request = await _Database.CliPermissionRequests.ReadAsync(requestId, token).ConfigureAwait(false);
            return new InvalidOperationException("The CLI permission request " + requestId + " is no longer pending (" + (request?.Status.ToString() ?? "deleted") + ").");
        }

        private async Task<Conversation> ApplyConversationPolicyAsync(AuthContext caller, Conversation thread, CliPermissionPolicyEnum? policy, CancellationToken token)
        {
            await _Database.Conversations.UpdateCliPermissionPolicyAsync(thread.TenantId!, thread.Id, policy, token).ConfigureAwait(false);
            _Logging.Info(_Header + "thread " + thread.Id + " CLI permission policy set to " + (policy?.ToString() ?? "inherit") + " by " + caller.UserId);
            if (Conversations != null)
            {
                Conversation? decorated = await Conversations.GetConversationAsync(caller, thread.Id, token).ConfigureAwait(false);
                if (decorated != null)
                {
                    Conversations.Emit(decorated, "conversation.changed", new { conversationId = decorated.Id, conversation = decorated });
                    return decorated;
                }
            }

            return await _Database.Conversations.ReadByIdAsync(thread.Id, token).ConfigureAwait(false) ?? thread;
        }

        private async Task<Employee> ReadEmployeeAsync(AuthContext caller, string? employeeId, CancellationToken token)
        {
            Employee? employee = String.IsNullOrWhiteSpace(employeeId) ? null : await _Database.Employees.ReadAsync(employeeId, token).ConfigureAwait(false);
            if (employee == null || (!caller.IsAdmin && !String.Equals(employee.TenantId, caller.TenantId, StringComparison.Ordinal)))
                throw new KeyNotFoundException("Employee " + employeeId + " was not found.");
            return employee;
        }

        private ICliPermissionParking? ParkingOf(CliPermissionRequest request)
        {
            return String.IsNullOrEmpty(request.MissionId) ? Turns : Missions;
        }

        // The stop runs beside this call: it ends the process that made it, which may be this very call (an API captain runs
        // in the Admiral), so waiting for it here without a way out would wait for itself.
        private async Task ParkAsync(CliPermissionRequest request, CancellationToken token)
        {
            if (!await _Database.CliPermissionRequests.TryParkAsync(request.Id, CancellationToken.None).ConfigureAwait(false)) return;
            CliPermissionRequest parked = await _Database.CliPermissionRequests.ReadAsync(request.Id, CancellationToken.None).ConfigureAwait(false) ?? request;
            _Logging.Info(_Header + request.Id + " (" + request.ToolName + ") was not answered in time and stays open");
            if (parked.Status == CliPermissionRequestStatusEnum.Pending)
            {
                Announce(RequestedEvent, parked);
                await RefreshCardAsync(parked).ConfigureAwait(false);
            }

            Task stopping = Task.Run(() => StopRunAsync(parked), CancellationToken.None);
            await Task.WhenAny(stopping, Task.Delay(Timeout.Infinite, token)).ConfigureAwait(false);
        }

        private async Task StopRunAsync(CliPermissionRequest request)
        {
            ICliPermissionParking? parking = ParkingOf(request);
            if (parking == null) return;
            try
            {
                await parking.ParkAsync(request, CancellationToken.None).ConfigureAwait(false);

                // Answered while the run was stopping: that answer found nothing to resume.
                CliPermissionRequest? now = await _Database.CliPermissionRequests.ReadAsync(request.Id, CancellationToken.None).ConfigureAwait(false);
                if (now != null && now.Status != CliPermissionRequestStatusEnum.Pending) await ResumeAsync(now).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not stop the run that waits for " + request.Id + ": " + ex.Message);
            }
        }

        private async Task ResumeAsync(CliPermissionRequest request)
        {
            ICliPermissionParking? parking = ParkingOf(request);
            if (parking == null || !request.ParkedUtc.HasValue) return;
            try
            {
                await parking.ResumeAsync(request, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                // The decision is stored; the next sweep resumes the work.
                _Logging.Warn(_Header + "could not resume the work that waited for " + request.Id + ": " + ex.Message);
            }
        }

        // The decision a person gave on the same call while nothing ran. One approval allows one call; a denial keeps holding.
        private async Task<CliPermissionPromptOutcome?> AnswerFromParkedAsync(CliPermissionRequest request, CancellationToken token)
        {
            CliPermissionRequest? decision = await _Database.CliPermissionRequests.ReadParkedDecisionAsync(request.MissionId, request.ConversationId, request.InputKey!, token).ConfigureAwait(false);
            if (decision == null)
            {
                await SupersedeAsync(request, token).ConfigureAwait(false);
                return null;
            }

            bool allow = decision.Status == CliPermissionRequestStatusEnum.Allowed;
            if (!await _Database.CliPermissionRequests.TryApplyAsync(decision.Id, token).ConfigureAwait(false) && allow) return null;
            request.Status = decision.Status;
            request.DecisionSource = CliPermissionDecisionSourceEnum.Approver;
            request.DecidedByUserId = decision.DecidedByUserId;
            request.DecisionMessage = decision.DecisionMessage;
            request.DecidedUtc = request.CreatedUtc;
            request = await _Database.CliPermissionRequests.CreateAsync(request, token).ConfigureAwait(false);
            _Logging.Info(_Header + request.ToolName + " for captain " + request.CaptainId + " " + request.Status + " by the decision on " + decision.Id);
            return new CliPermissionPromptOutcome { Allowed = allow, Message = allow ? String.Empty : DenialMessage(request), Request = request };
        }

        // A run that was relaunched for another reason asks for the same call again: one open request for it is enough.
        private async Task SupersedeAsync(CliPermissionRequest request, CancellationToken token)
        {
            if (String.IsNullOrEmpty(request.MissionId) && String.IsNullOrEmpty(request.ConversationId)) return;
            CliPermissionRequestQuery query = new CliPermissionRequestQuery
            {
                Status = CliPermissionRequestStatusEnum.Pending,
                MissionId = String.IsNullOrEmpty(request.MissionId) ? null : request.MissionId,
                ConversationId = String.IsNullOrEmpty(request.MissionId) ? request.ConversationId : null,
                MaxResults = 1000
            };
            foreach (CliPermissionRequest open in await _Database.CliPermissionRequests.EnumerateAsync(query, token).ConfigureAwait(false))
            {
                if (open.ParkedUtc.HasValue && !_Waiters.ContainsKey(open.Id) && String.Equals(open.InputKey, request.InputKey, StringComparison.Ordinal))
                    await CancelOneAsync(open, "The run asked for the same call again.").ConfigureAwait(false);
            }
        }

        private async Task<bool> IsOverAsync(CliPermissionRequest request, CancellationToken token)
        {
            if (!String.IsNullOrEmpty(request.MissionId))
            {
                Mission? mission = await _Database.Missions.ReadAsync(request.MissionId, token).ConfigureAwait(false);
                return mission == null || MissionStateMachine.IsTerminalOrPostWork(mission.Status);
            }

            return String.IsNullOrEmpty(request.ConversationId) || await _Database.Conversations.ReadByIdAsync(request.ConversationId, token).ConfigureAwait(false) == null;
        }

        private Task<bool> ApplyTimeoutAsync(CliPermissionRequest request, CancellationToken token)
        {
            return _Database.CliPermissionRequests.TryDecideAsync(request.Id, CliPermissionRequestStatusEnum.Allowed, CliPermissionDecisionSourceEnum.Timeout, null, null,
                "Nobody answered in time; the run was dispatched with Approve for that case.", token);
        }

        private async Task<bool> IsConversationBypassedAsync(string? conversationId, CancellationToken token)
        {
            if (String.IsNullOrEmpty(conversationId)) return false;
            Conversation? thread = await _Database.Conversations.ReadByIdAsync(conversationId, token).ConfigureAwait(false);
            return thread != null && thread.CliPermissionPolicy == CliPermissionPolicyEnum.Bypass;
        }

        private async Task AllowPendingForConversationAsync(string conversationId, string? userId)
        {
            CliPermissionRequestQuery query = new CliPermissionRequestQuery { Status = CliPermissionRequestStatusEnum.Pending, ConversationId = conversationId, MaxResults = 1000 };
            List<CliPermissionRequest> pending = await _Database.CliPermissionRequests.EnumerateAsync(query, CancellationToken.None).ConfigureAwait(false);
            foreach (CliPermissionRequest request in pending)
            {
                bool done = await _Database.CliPermissionRequests.TryDecideAsync(
                    request.Id, CliPermissionRequestStatusEnum.Allowed, CliPermissionDecisionSourceEnum.ConversationBypass,
                    null, userId, null, CancellationToken.None).ConfigureAwait(false);
                if (!done) continue;
                if (_Waiters.TryGetValue(request.Id, out TaskCompletionSource<bool>? waiter)) waiter.TrySetResult(true);
                await ResumeAsync(request).ConfigureAwait(false);
                CliPermissionRequest updated = await _Database.CliPermissionRequests.ReadAsync(request.Id, CancellationToken.None).ConfigureAwait(false) ?? request;
                Announce(ResolvedEvent, updated);
                await RefreshCardAsync(updated).ConfigureAwait(false);
            }
        }

        private async Task<CliPermissionRequest> ReadVisibleAsync(AuthContext caller, string requestId, CancellationToken token)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (String.IsNullOrWhiteSpace(requestId)) throw new KeyNotFoundException("CLI permission request not found.");
            CliPermissionRequest? request = await _Database.CliPermissionRequests.ReadAsync(requestId, token).ConfigureAwait(false);
            if (request == null || !CliPermissionAccess.CanView(caller, request)) throw new KeyNotFoundException("CLI permission request not found.");
            return request;
        }

        private static void RequireRuleAdmin(AuthContext caller, CliPermissionRule rule)
        {
            if (CliPermissionAccess.IsCaptainSession(caller)) throw new UnauthorizedAccessException("A captain session cannot change CLI permission rules.");
            if (caller.IsAdmin) return;
            if (caller.IsTenantAdmin && rule.TenantId != null && String.Equals(rule.TenantId, caller.TenantId, StringComparison.Ordinal)) return;
            throw new UnauthorizedAccessException("Only an admin of the rule's tenant can change it.");
        }

        private async Task<bool> CancelOneAsync(CliPermissionRequest request, string message)
        {
            bool done = await _Database.CliPermissionRequests.TryDecideAsync(request.Id, CliPermissionRequestStatusEnum.Cancelled, CliPermissionDecisionSourceEnum.Cancelled, null, null, message, CancellationToken.None).ConfigureAwait(false);
            if (!done) return false;
            if (_Waiters.TryGetValue(request.Id, out TaskCompletionSource<bool>? waiter)) waiter.TrySetResult(false);
            CliPermissionRequest updated = await _Database.CliPermissionRequests.ReadAsync(request.Id, CancellationToken.None).ConfigureAwait(false) ?? request;
            Announce(ResolvedEvent, updated);
            await RefreshCardAsync(updated).ConfigureAwait(false);
            return true;
        }

        private async Task<Exception?> PostCardAsync(CliPermissionRequest request, CliPermissionPromptProgress progress, Stopwatch clock, TimeSpan timeout, CancellationToken token)
        {
            if (String.IsNullOrEmpty(request.ConversationId)) return null;
            Func<Conversation, ConversationMessage, CliPermissionRequest, CancellationToken, Task<ConversationMessage>>? poster = CardPoster;
            if (poster == null && Conversations != null) poster = Conversations.AppendCliPermissionCardAsync;
            if (poster == null) return null;

            // One card instance across attempts: a retry after the card message was stored but not yet linked reuses
            // it (AppendCliPermissionCardAsync skips storing a message that already exists) instead of adding a second.
            ConversationMessage card = new ConversationMessage();
            card.Role = ConversationMessageRoleEnum.System;
            card.Kind = ConversationMessageKindEnum.CliPermission;
            card.CaptainId = request.CaptainId;
            card.ContentText = request.ToolName + ": " + request.SummaryText;

            Exception? error = await RunWithRetryAsync(request, "post the permission card", async () =>
            {
                Conversation? thread = await _Database.Conversations.ReadByIdAsync(request.ConversationId!, CancellationToken.None).ConfigureAwait(false);
                if (thread == null) throw new KeyNotFoundException("thread " + request.ConversationId + " was not found");
                try
                {
                    // The card links to the request through the request's message id; set before the message is announced.
                    ConversationMessage posted = await poster(thread, card, request, CancellationToken.None).ConfigureAwait(false);
                    request.MessageId = posted.Id;
                }
                catch (Exception ex) when (!String.IsNullOrEmpty(request.MessageId))
                {
                    // The card is stored and linked; only announcing it failed. It shows on the next read of the thread,
                    // so the request can still be decided.
                    _Logging.Warn(_Header + "the permission card " + request.MessageId + " for " + request.Id + " is stored but was not announced: " + ex.Message);
                }

                lock (progress) progress.MessageId = request.MessageId;
            }, clock, timeout, token).ConfigureAwait(false);

            if (error != null)
            {
                lock (progress) progress.CardError = error.GetType().Name + ": " + error.Message;
            }

            return error;
        }

        private async Task<Exception?> RunWithRetryAsync(CliPermissionRequest request, string step, Func<Task> attempt, Stopwatch clock, TimeSpan timeout, CancellationToken token)
        {
            for (int number = 1; ; number++)
            {
                long started = clock.ElapsedMilliseconds;
                try
                {
                    await attempt().ConfigureAwait(false);
                    return null;
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    // One retry, and only for a failure that may clear on its own (SQLite busy after its busy timeout,
                    // a provider deadlock or lock timeout), and only while the backoff still fits before the expiry
                    // (measured on the monotonic clock, so a wall-clock change cannot stretch it).
                    bool transient = TransientDatabaseError.IsTransient(ex);
                    TimeSpan backoff = TransientRetryBackoff;
                    bool retry = transient && number < 2 && clock.Elapsed + backoff < timeout;
                    _Logging.Warn(_Header + "could not " + step + " for " + request.Id + " (" + request.ToolName + "), attempt " + number
                        + " after " + (clock.ElapsedMilliseconds - started) + " ms" + (transient ? " (transient)" : "") + ": " + ex.GetType().Name + ": " + ex.Message
                        + (retry ? "; retrying in " + (int)backoff.TotalMilliseconds + " ms" : ""));
                    if (!retry) return ex;
                    await RetryDelay(backoff, CancellationToken.None).ConfigureAwait(false);
                }
            }
        }

        private async Task<CliPermissionPromptOutcome> DenyUndeliveredAsync(CliPermissionRequest request, bool stored, Exception error)
        {
            string reason = Clip(String.IsNullOrWhiteSpace(error.Message) ? error.GetType().Name : error.Message.Trim(), 500);
            string message = String.IsNullOrEmpty(request.ConversationId)
                ? "Armada could not show this permission request to its approvers (" + reason + "); denied."
                : "Armada could not show this permission request in the conversation (" + reason + "); denied.";
            _Logging.Warn(_Header + "denying " + request.Id + " (" + request.ToolName + ") for captain " + request.CaptainId + " without waiting: " + message);

            DateTime now = DateTime.UtcNow;
            CliPermissionRequest? final = null;
            try
            {
                // Also when the store "failed": a write that committed but reported an error leaves a pending row.
                bool decided = await _Database.CliPermissionRequests.TryDecideAsync(request.Id, CliPermissionRequestStatusEnum.Denied, CliPermissionDecisionSourceEnum.DeliveryFailed, null, null, message, CancellationToken.None).ConfigureAwait(false);
                if (decided || stored)
                {
                    stored = true;
                    final = await _Database.CliPermissionRequests.ReadAsync(request.Id, CancellationToken.None).ConfigureAwait(false);
                }
                else
                {
                    // Nothing was stored, so nothing is pending anywhere; record the prompt as denied for the history.
                    request.Status = CliPermissionRequestStatusEnum.Denied;
                    request.DecisionSource = CliPermissionDecisionSourceEnum.DeliveryFailed;
                    request.DecisionMessage = message;
                    request.DecidedUtc = now;
                    final = await _Database.CliPermissionRequests.CreateAsync(request, CancellationToken.None).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not record the denial of " + request.Id + ": " + ex.Message + (stored ? " (the sweep resolves the pending row)" : ""));
            }

            if (final != null && final.Status == CliPermissionRequestStatusEnum.Allowed)
            {
                // An approver found the stored request (in the inbox or Approvals) and allowed it first: honor that.
                return new CliPermissionPromptOutcome { Allowed = true, Message = String.Empty, Request = final };
            }

            if (final != null && final.Status != CliPermissionRequestStatusEnum.Pending && final.DecisionSource != CliPermissionDecisionSourceEnum.DeliveryFailed)
            {
                // Decided another way first (an approver's denial, or the session ended); that decision was announced.
                return new CliPermissionPromptOutcome { Allowed = false, Message = DenialMessage(final), Request = final };
            }

            if (final != null && stored)
            {
                // The pending row was listed in the inbox and Approvals; announce its resolution so they drop it.
                Announce(ResolvedEvent, final);
                await RefreshCardAsync(final).ConfigureAwait(false);
            }

            if (final == null)
            {
                final = request;
                final.Status = CliPermissionRequestStatusEnum.Denied;
                final.DecisionSource = CliPermissionDecisionSourceEnum.DeliveryFailed;
                final.DecisionMessage = message;
                final.DecidedUtc = now;
            }

            return new CliPermissionPromptOutcome { Allowed = false, Message = message, Request = final };
        }

        private static void Advance(CliPermissionPromptProgress progress, CliPermissionPromptStageEnum stage, List<string> timings)
        {
            DateTime now = DateTime.UtcNow;
            lock (progress)
            {
                timings.Add(progress.Stage + " " + (int)(now - progress.StageStartedUtc).TotalMilliseconds + " ms");
                progress.Stage = stage;
                progress.StageStartedUtc = now;
            }
        }

        private async Task RefreshCardAsync(CliPermissionRequest request)
        {
            if (Conversations == null || String.IsNullOrEmpty(request.ConversationId) || String.IsNullOrEmpty(request.MessageId)) return;
            try
            {
                await Conversations.RefreshMessageAsync(request.ConversationId!, request.MessageId!).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "could not refresh the permission card for " + request.Id + ": " + ex.Message);
            }
        }

        private void Announce(string eventType, CliPermissionRequest request)
        {
            try { OnRequestEvent?.Invoke(eventType, request); }
            catch (Exception ex) { _Logging.Warn(_Header + "error announcing " + eventType + " for " + request.Id + ": " + ex.Message); }
        }

        private static string ParkedMessage(CliPermissionRequest request)
        {
            return "Nobody has answered this " + request.ToolName + " call yet (" + request.Id + "). It was not denied: the request stays open in Armada, and the answer applies when you make the same call again. "
                + "Do not retry it now. Finish what does not need it, say that you are waiting for an answer, and stop.";
        }

        private static string DenialMessage(CliPermissionRequest request)
        {
            if (!String.IsNullOrWhiteSpace(request.DecisionMessage) && request.DecisionSource != CliPermissionDecisionSourceEnum.Approver)
                return request.DecisionMessage!;
            string text = "An approver in Armada denied this " + request.ToolName + " call (" + request.Id + ").";
            if (!String.IsNullOrWhiteSpace(request.DecisionMessage)) text += " Reason: " + request.DecisionMessage;
            return text + " Do not retry the same call; continue without it or explain what you need.";
        }

        private static string? SafeHome()
        {
            try
            {
                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                return String.IsNullOrWhiteSpace(home) ? null : home;
            }
            catch
            {
                return null;
            }
        }

        private static string Clip(string text, int max)
        {
            if (String.IsNullOrEmpty(text)) return String.Empty;
            return text.Length <= max ? text : text.Substring(0, max) + "...";
        }

        #endregion
    }
}
