namespace Armada.Tui.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json.Nodes;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;
    using Armada.Tui.Ask.Folders;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Admin;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;

    /// <summary>
    /// The session with the executives (W2): owns the thread list, the open conversation, the captain and quick-action catalogs,
    /// and every Ask API call and socket event, so the Ask screen, the Ask dock, and the Approvals center are views over
    /// one state that survives navigation. Ported from the dashboard's <c>pages/AskArmada.tsx</c> (same calls, page sizes,
    /// debounce, read-marking, reconciliation refetches, stop grace period, and error texts). Pending proposals from any
    /// thread feed <see cref="ApprovalService"/>. Public members are called on the UI loop; HTTP work runs on the thread
    /// pool and posts results back through the dispatcher.
    /// </summary>
    public class AskController
    {
        #region Public-Members

        /// <summary>
        /// The executives and the chosen one. Never null.
        /// </summary>
        public ExecutiveSwitcher Executives { get; }

        /// <summary>
        /// Threads per page (50, like the dashboard).
        /// </summary>
        public const int ThreadPageSize = 50;

        /// <summary>
        /// Messages per page (30, like the dashboard).
        /// </summary>
        public const int MessagePageSize = 30;

        /// <summary>
        /// Snapshot fetches per thread load (20, like the dashboard).
        /// </summary>
        public const int SnapshotFetchLimit = 20;

        /// <summary>
        /// Services.
        /// </summary>
        public TuiContext Context { get; }

        /// <summary>
        /// The open conversation. Never null.
        /// </summary>
        public AskConversation Conversation { get; } = new AskConversation();

        /// <summary>
        /// Captains (for the picker and message names). Never null.
        /// </summary>
        public List<Captain> Captains { get; private set; } = new List<Captain>();

        /// <summary>
        /// Captain for a conversation that does not exist yet (remembered like the dashboard's <c>armada_ask_captain</c>).
        /// </summary>
        public string DraftCaptainId { get; private set; } = "";

        /// <summary>
        /// Quick actions (server catalog merged with the built-ins). Never null.
        /// </summary>
        public List<ConversationAction> QuickActions { get; private set; } = AskQuickActions.Defaults();

        /// <summary>
        /// Tool access of the active captain, or null while unknown.
        /// </summary>
        public CaptainToolAccessResult? Tools { get; private set; } = null;

        /// <summary>
        /// Visible threads (pinned first, then most recent). Never null.
        /// </summary>
        public List<Conversation> Threads
        {
            get { return Folders.List.Unfiled.Items.ToList(); }
        }

        /// <summary>
        /// The conversation list with its folders.
        /// </summary>
        public ConversationListStore Folders { get; }

        /// <summary>
        /// The folder the new conversation goes into when its first message is sent, or null.
        /// </summary>
        public ConversationFolder? DraftFolder
        {
            get { return Conversation.ConversationId == null ? ConversationFolderLogic.FindFolder(Folders.List.Folders, _DraftFolderId) : null; }
        }

        /// <summary>
        /// The thread list is loading.
        /// </summary>
        public bool ListLoading
        {
            get { return Folders.Loading; }
        }

        /// <summary>
        /// Thread list error, or null.
        /// </summary>
        public string? ListError
        {
            get { return Folders.Error; }
        }

        /// <summary>
        /// Search text as typed.
        /// </summary>
        public string Search { get; private set; } = "";

        /// <summary>
        /// Search text in effect (after the 300 ms debounce).
        /// </summary>
        public string Query { get; private set; } = "";

        /// <summary>
        /// Show archived threads.
        /// </summary>
        public bool IncludeArchived { get; private set; } = false;

        /// <summary>
        /// More thread pages exist.
        /// </summary>
        public bool ListHasMore
        {
            get { return Folders.List.Unfiled.More; }
        }

        /// <summary>
        /// Live per-thread activity. Never null.
        /// </summary>
        public Dictionary<string, AskThreadActivity> Activity { get; } = new Dictionary<string, AskThreadActivity>(StringComparer.Ordinal);

        /// <summary>
        /// The conversation is loading.
        /// </summary>
        public bool ConvLoading { get; private set; } = false;

        /// <summary>
        /// Conversation load error, or null.
        /// </summary>
        public string? ConvError { get; private set; } = null;

        /// <summary>
        /// Earlier messages are loading.
        /// </summary>
        public bool LoadingOlder { get; private set; } = false;

        /// <summary>
        /// The last load of earlier messages failed. Nothing loads them on its own until a person asks again (which clears
        /// this) or opens a conversation.
        /// </summary>
        public bool OlderFailed { get; private set; } = false;

        /// <summary>
        /// Changes whenever a proposal's approve or deny call starts or finishes (render cache key).
        /// </summary>
        public int BusyProposalsVersion { get; private set; } = 0;

        /// <summary>
        /// A quick action is running.
        /// </summary>
        public bool ActionBusy { get; private set; } = false;

        /// <summary>
        /// A stop was requested for the running turn.
        /// </summary>
        public bool Stopping
        {
            get { return _Stopping && Conversation.TurnActive; }
        }

        /// <summary>
        /// Ask the captain to include its reasoning (persisted like <c>armada_ask_show_thinking</c>).
        /// </summary>
        public bool ShowThinking
        {
            get { return Context.Prefs.Current.AskShowThinking; }
        }

        /// <summary>
        /// The greeting shown on an empty new conversation.
        /// </summary>
        public string Greeting { get; private set; } = AskPhrases.RandomGreeting();

        /// <summary>
        /// The open conversation's unsent composer text, kept across screen instances. Each saved conversation keeps its
        /// own draft; a new conversation starts empty (or with the "Ask about this" context).
        /// </summary>
        public string ComposerDraft
        {
            get { return _Drafts.TryGetValue(Conversation.ConversationId ?? "", out string? draft) ? draft : ""; }
            set { _Drafts[Conversation.ConversationId ?? ""] = value ?? ""; }
        }

        /// <summary>
        /// Messages sent in this session, oldest first (composer history recall). Never null.
        /// </summary>
        public List<string> SentHistory { get; } = new List<string>();

        /// <summary>
        /// True while the Ask screen is the current screen (read-marking only happens while viewing).
        /// </summary>
        public bool Viewing { get; set; } = false;

        /// <summary>
        /// Grace period before a stopped turn is force-ended locally, in milliseconds. Default 8000; clamped to
        /// 0..60000.
        /// </summary>
        public int ForceEndMs
        {
            get { return _ForceEndMs; }
            set { _ForceEndMs = Math.Clamp(value, 0, 60000); }
        }

        /// <summary>
        /// Search debounce in milliseconds. Default 300; clamped to 0..5000.
        /// </summary>
        public int SearchDebounceMs
        {
            get { return _SearchDebounceMs; }
            set { _SearchDebounceMs = Math.Clamp(value, 0, 5000); }
        }

        /// <summary>
        /// The captain of the open conversation, or the draft captain for a new one (empty for none).
        /// </summary>
        public string ActiveCaptainId
        {
            get { return Conversation.Thread != null ? (Conversation.Thread.CaptainId ?? "") : DraftCaptainId; }
        }

        /// <summary>
        /// The active captain, or null.
        /// </summary>
        public Captain? ActiveCaptain
        {
            get { return Captains.FirstOrDefault(c => c.Id == ActiveCaptainId); }
        }

        /// <summary>
        /// No captain is named: the server chooses one that the executive may use, for each message.
        /// </summary>
        public bool NoCaptain
        {
            get { return String.IsNullOrEmpty(ActiveCaptainId); }
        }

        /// <summary>
        /// The captain cannot reach Armada over MCP (it can answer but not propose actions): it reports no Armada tools
        /// and its runtime is neither ApiEndpoint nor ClaudeCode (the server connects those itself).
        /// </summary>
        public bool McpMissing
        {
            get
            {
                if (NoCaptain || Tools == null || Tools.CaptainId != ActiveCaptainId) return false;
                bool serverProvides = Tools.Runtime == AgentRuntimeEnum.ApiEndpoint || Tools.Runtime == AgentRuntimeEnum.ClaudeCode;
                return Tools.ArmadaToolCount <= 0 && !serverProvides;
            }
        }

        /// <summary>
        /// Why nobody can answer the next message, or not yet, and who can change it. Empty when a captain can, or it is not known.
        /// </summary>
        public string ReadinessNote
        {
            get
            {
                return _Readiness == null || _ReadinessKey != ReadinessKey() ? ""
                    : ReadinessText.Of(Context.Loc, _Readiness, Executives.Label(ConversationExecutiveId));
            }
        }

        /// <summary>
        /// The rotating waiting phrase while a turn has produced no text yet (changes every 4 seconds), or empty.
        /// </summary>
        public string WaitingText
        {
            get
            {
                if (!Conversation.TurnActive) return "";
                if (!String.IsNullOrEmpty(Conversation.WaitDetail))
                {
                    string note = ReadinessNote;
                    return note.Length > 0 ? note : Conversation.WaitDetail!;
                }
                DateTime now = Context.Clock.UtcNow;
                if (now >= _WaitingNextUtc || _Waiting.Length == 0)
                {
                    _Waiting = AskPhrases.RandomThinking(_Waiting);
                    _WaitingNextUtc = now.AddSeconds(4);
                }

                return _Waiting;
            }
        }

        /// <summary>
        /// Raised on the UI loop when the composer draft is replaced from outside the composer (Ask about this).
        /// </summary>
        public event EventHandler<string>? DraftChanged;

        /// <summary>
        /// Raised on the UI loop when a thread is created by a send or quick action (views follow it).
        /// </summary>
        public event EventHandler<string>? ThreadCreated;

        #endregion

        #region Private-Members

        private const string _QuestionsClosed = "This question is already closed. Close the picker to read its current state.";
        private const string _QuestionUnanswered = "Answer every question with a choice or text (up to 4000 characters).";
        private string? _UnknownCaptainId = null;
        private const string ArmadaSocketEventsCaptain = "captain.changed";
        private readonly Dictionary<string, CaptainToolAccessResult> _ToolsCache = new Dictionary<string, CaptainToolAccessResult>(StringComparer.Ordinal);
        private string? _ToolsRequestedFor = null;
        private TurnReadiness? _Readiness = null;
        private string? _ReadinessKey = null;
        private DateTime _ReadinessNextUtc = DateTime.MinValue;
        private readonly HashSet<string> _BusyProposals = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _DismissingQuestions = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _BusyCliPermissions = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _ToolCallFetches = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _WorkRowFetches = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _WorkRowRefetch = new HashSet<string>(StringComparer.Ordinal);
        private bool _Stopping = false;
        private int _ForceEndMs = 8000;
        private int _SearchDebounceMs = 300;
        private int _SearchGeneration = 0;
        private string _Waiting = "";
        private DateTime _WaitingNextUtc = DateTime.MinValue;
        private bool _Started = false;
        private readonly Dictionary<string, string> _Drafts = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, AskQuestionDraft> _QuestionDrafts = new Dictionary<string, AskQuestionDraft>(StringComparer.Ordinal);
        private string? _NewDraftSeed = null;
        private string? _DraftFolderId = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate and subscribe to the Ask socket events, reconnects, and session changes.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public AskController(TuiContext context)
        {
            Context = context ?? throw new ArgumentNullException(nameof(context));
            DraftCaptainId = context.Prefs.Current.AskDraftCaptainId ?? "";
            Executives = new ExecutiveSwitcher(context);
            Folders = new ConversationListStore(context, this);
            Executives.Switched += (s, e) =>
            {
                _DraftFolderId = null;
                Folders.Load();
            };
            context.Events.Subscribe("conversation.", OnConversationEvent);
            context.Events.Subscribe("question.", OnQuestionEvent);
            context.Events.Subscribe(ArmadaEventTypes.TurnChanged, OnConversationEvent);
            context.Events.Subscribe(ArmadaEventTypes.EmployeeInboxChanged, OnConversationEvent);
            context.Events.Subscribe(ArmadaEventTypes.ProposalChanged, OnConversationEvent);
            context.Events.Subscribe(ArmadaEventTypes.CliPermissionRequested, OnCliPermissionEvent);
            context.Events.Subscribe(ArmadaEventTypes.CliPermissionResolved, OnCliPermissionEvent);
            context.Events.Reconnected += (s, e) => HandleReconnect();
            context.Events.SubscribeCoalesced(ArmadaSocketEventsCaptain, () => { if (_Started) LoadCaptains(); });
            context.Session.SignedIn += (s, e) => Start();
            context.Session.SignedOut += (s, e) => Clear();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Instructions page for connecting a captain runtime to Armada over MCP (the dashboard's
        /// <c>instructionsDocUrl</c>).
        /// </summary>
        /// <param name="runtime">Runtime, or null.</param>
        /// <returns>URL.</returns>
        public static string InstructionsUrl(AgentRuntimeEnum? runtime)
        {
            string file;
            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode: file = "INSTRUCTIONS_FOR_CLAUDE_CODE.md"; break;
                case AgentRuntimeEnum.Codex: file = "INSTRUCTIONS_FOR_CODEX.md"; break;
                case AgentRuntimeEnum.Cursor: file = "INSTRUCTIONS_FOR_CURSOR.md"; break;
                case AgentRuntimeEnum.Gemini: file = "INSTRUCTIONS_FOR_GEMINI.md"; break;
                case AgentRuntimeEnum.Mux: file = "INSTRUCTIONS_FOR_MUX.md"; break;
                case AgentRuntimeEnum.OpenCode: file = "INSTRUCTIONS_FOR_OPENCODE.md"; break;
                case AgentRuntimeEnum.Pi: file = "INSTRUCTIONS_FOR_PI.md"; break;
                case AgentRuntimeEnum.Antigravity: file = "INSTRUCTIONS_FOR_ANTIGRAVITY.md"; break;
                default: file = "MCP_API.md"; break;
            }

            return "https://github.com/jchristn/Armada/blob/main/docs/" + file;
        }

        /// <summary>
        /// Load the catalogs and the first thread page (called on sign-in).
        /// </summary>
        public void Start()
        {
            _Started = true;
            Executives.Load();
            LoadCaptains();
            LoadQuickActions();
            Folders.Load();
        }

        /// <summary>
        /// Reload the captains, quick actions, thread list, and the open conversation (F5).
        /// </summary>
        public void Refresh()
        {
            _Started = true;
            Executives.Load();
            LoadCaptains();
            LoadQuickActions();
            Folders.Load();
            if (Conversation.ConversationId != null) LoadConversation(Conversation.ConversationId, true);
        }

        /// <summary>
        /// Forget everything (called on sign-out).
        /// </summary>
        public void Clear()
        {
            _Started = false;
            Conversation.Reset(null);
            Folders.Clear();
            _DraftFolderId = null;
            Activity.Clear();
            Captains = new List<Captain>();
            Tools = null;
            _ToolsCache.Clear();
            _ToolsRequestedFor = null;
            ConvError = null;
            _Drafts.Clear();
            _QuestionDrafts.Clear();
            _NewDraftSeed = null;
            _Stopping = false;
        }

        /// <summary>
        /// Open a thread (or a new conversation for null), as the route changes. Reopening the
        /// thread that is already open reloads it silently and keeps its state.
        /// </summary>
        /// <param name="conversationId">Thread id, or null.</param>
        public void Open(string? conversationId)
        {
            if (!_Started && Context.Session.IsSignedIn) Start();
            bool same = Conversation.ConversationId == conversationId;
            if (!same)
            {
                Conversation.Reset(conversationId);
                _Stopping = false;
                Greeting = AskPhrases.RandomGreeting();
            }

            ConvError = null;
            OlderFailed = false;
            if (conversationId == null && (!same || _NewDraftSeed != null)) _Drafts[""] = _NewDraftSeed ?? "";
            _NewDraftSeed = null;
            if (conversationId != null)
            {
                _DraftFolderId = null;
                Context.Prefs.Current.LastAskThreadId = conversationId;
                LoadConversation(conversationId, same && Conversation.Thread != null);
            }
            else
            {
                ConvLoading = false;
            }

            EnsureTools();
        }

        /// <summary>
        /// Start a new conversation (New, <c>n</c>, <c>/new</c>, <c>/clear</c>): open the executive with an empty composer.
        /// The open conversation keeps its draft and stays in the list.
        /// </summary>
        /// <param name="keepCaptain">Use the open conversation's captain for the new one (<c>/new</c> keeps it).</param>
        /// <param name="folderId">Folder the conversation goes into, or null for none.</param>
        public void NewConversation(bool keepCaptain = false, string? folderId = null)
        {
            string? captainId = Conversation.Thread?.CaptainId;
            if (keepCaptain && !String.IsNullOrEmpty(captainId))
            {
                DraftCaptainId = captainId!;
                Context.Prefs.Current.AskDraftCaptainId = captainId;
                Context.Prefs.Save();
            }

            if (Conversation.ConversationId == null)
            {
                // Already on a new conversation (the route does not change): clear it in place.
                _Drafts[""] = "";
                DraftChanged?.Invoke(this, "");
            }

            _DraftFolderId = folderId;
            Context.Navigate(Executives.Route);
            EnsureTools();
        }

        /// <summary>
        /// Fetch the active captain's tool access when it changed (cached per captain).
        /// </summary>
        public void EnsureTools()
        {
            string id = ActiveCaptainId;
            if (String.IsNullOrEmpty(id))
            {
                Tools = null;
                _ToolsRequestedFor = null;
                return;
            }

            if (_ToolsCache.TryGetValue(id, out CaptainToolAccessResult? cached))
            {
                Tools = cached;
                return;
            }

            if (_ToolsRequestedFor == id) return;
            _ToolsRequestedFor = id;
            Tools = null;
            ArmadaClient client = Context.Client;
            _ = Task.Run(async () =>
            {
                try
                {
                    CaptainToolAccessResult? result = await client.Captains.GetToolsAsync(id).ConfigureAwait(false);
                    Context.Dispatcher.Post(() =>
                    {
                        if (result == null) return;
                        if (String.IsNullOrEmpty(result.CaptainId)) result.CaptainId = id;
                        _ToolsCache[id] = result;
                        if (ActiveCaptainId == id) Tools = result;
                    });
                }
                catch (ArmadaApiException)
                {
                    Context.Dispatcher.Post(() => { if (_ToolsRequestedFor == id) _ToolsRequestedFor = null; });
                }
            });
        }

        /// <summary>
        /// Ask whether the employee can answer, when the conversation changed and every half minute while it cannot.
        /// </summary>
        public void EnsureReadiness()
        {
            string? employeeId = ConversationExecutiveId;
            if (String.IsNullOrEmpty(employeeId)) return;
            string key = ReadinessKey();
            DateTime now = Context.Clock.UtcNow;
            bool ready = _Readiness == null || _Readiness.State == TurnReadinessEnum.Ready;
            if (key == _ReadinessKey && (ready || now < _ReadinessNextUtc)) return;
            if (key != _ReadinessKey) _Readiness = null;
            _ReadinessKey = key;
            _ReadinessNextUtc = now.AddSeconds(30);
            string? captainId = String.IsNullOrEmpty(ActiveCaptainId) ? null : ActiveCaptainId;
            ArmadaClient client = Context.Client;
            _ = Task.Run(async () =>
            {
                TurnReadiness? found;
                try { found = await client.Executives.GetReadinessAsync(employeeId, captainId).ConfigureAwait(false); }
                catch (ArmadaApiException) { return; }
                Context.Dispatcher.Post(() => { if (_ReadinessKey == key) _Readiness = found; });
            });
        }

        /// <summary>
        /// Change the search text; the list reloads after the debounce.
        /// </summary>
        /// <param name="text">Search text.</param>
        public void SetSearch(string text)
        {
            Search = text ?? "";
            int generation = ++_SearchGeneration;
            _ = Task.Delay(_SearchDebounceMs).ContinueWith(_ => Context.Dispatcher.Post(() =>
            {
                if (generation != _SearchGeneration) return;
                string q = Search.Trim();
                if (q == Query) return;
                Query = q;
                Folders.Load();
            }), TaskScheduler.Default);
        }

        /// <summary>
        /// Show or hide archived threads (reloads the list).
        /// </summary>
        /// <param name="value">Show archived.</param>
        public void SetIncludeArchived(bool value)
        {
            if (IncludeArchived == value) return;
            IncludeArchived = value;
            Folders.Load();
        }

        /// <summary>
        /// Load a conversation (thread detail and the newest page), mark it read, and fetch missing snapshots.
        /// </summary>
        /// <param name="conversationId">Thread id.</param>
        /// <param name="silent">Keep the current content while loading.</param>
        public void LoadConversation(string conversationId, bool silent)
        {
            if (!silent) ConvLoading = true;
            ConvError = null;
            ArmadaClient client = Context.Client;
            _ = Task.Run(async () =>
            {
                try
                {
                    ConversationMessageEnumerateQuery q = new ConversationMessageEnumerateQuery();
                    q.MaxResults = MessagePageSize;
                    Task<AskThreadState> detailTask = AskThreadState.ReadAsync(client, conversationId);
                    Task<ConversationMessagePage?> pageTask = client.Conversations.EnumerateMessagesAsync(conversationId, q);
                    await Task.WhenAll(detailTask, pageTask).ConfigureAwait(false);
                    AskThreadState state = detailTask.Result;
                    ConversationDetail? detail = state.Detail;
                    ConversationMessagePage? page = pageTask.Result;
                    Context.Dispatcher.Post(() =>
                    {
                        if (Conversation.ConversationId != conversationId) return;
                        ConvLoading = false;
                        Conversation.Loaded(conversationId, state, page?.Messages ?? new List<ConversationMessage>(), page?.HasMore ?? false, Context.Clock.UtcNow);
                        FetchToolCalls(conversationId);
                        if (detail?.Conversation != null) FoldThread(detail.Conversation, conversationId);
                        foreach (Proposal p in Conversation.PendingProposals()) TrackProposal(p, false);
                        MarkRead(conversationId);
                        FetchSnapshots(conversationId, state.TrackedWork);
                        foreach (TrackedWork w in state.TrackedWork) FetchWorkRows(conversationId, w.Id);
                        EnsureTools();
                    });
                }
                catch (Exception ex) when (ex is ArmadaApiException || ex is AggregateException)
                {
                    ArmadaApiException? api = ex as ArmadaApiException ?? (ex as AggregateException)?.InnerExceptions.OfType<ArmadaApiException>().FirstOrDefault();
                    Context.Dispatcher.Post(() =>
                    {
                        if (Conversation.ConversationId != conversationId) return;
                        ConvLoading = false;
                        if (api != null && api.StatusCode == 404) ConvError = "This conversation was not found. It was deleted, or is no longer shared with you.";
                        else ConvError = api != null && !String.IsNullOrEmpty(api.Message) ? api.Message : "Failed to load the conversation.";
                    });
                }
            });
        }

        /// <summary>
        /// Refetch the newest page (reconciliation after a turn, decision, or quick action).
        /// </summary>
        /// <param name="conversationId">Thread id.</param>
        /// <returns>A task that completes after the result is applied or ignored.</returns>
        public Task RefreshLatestAsync(string conversationId)
        {
            ArmadaClient client = Context.Client;
            return Task.Run(async () =>
            {
                try
                {
                    ConversationMessageEnumerateQuery q = new ConversationMessageEnumerateQuery();
                    q.MaxResults = MessagePageSize;
                    ConversationMessagePage? page = await client.Conversations.EnumerateMessagesAsync(conversationId, q).ConfigureAwait(false);
                    await OnUiAsync(() =>
                    {
                        if (Conversation.Latest(conversationId, page?.Messages ?? new List<ConversationMessage>())) FetchToolCalls(conversationId);
                    }).ConfigureAwait(false);
                }
                catch (ArmadaApiException)
                {
                    // The socket delivers the messages; this is only reconciliation.
                }
            });
        }

        /// <summary>
        /// Refetch the thread detail (tracked work and pending proposals).
        /// </summary>
        /// <param name="conversationId">Thread id.</param>
        /// <returns>A task.</returns>
        public Task RefreshDetailAsync(string conversationId)
        {
            ArmadaClient client = Context.Client;
            return Task.Run(async () =>
            {
                try
                {
                    AskThreadState state = await AskThreadState.ReadAsync(client, conversationId).ConfigureAwait(false);
                    await OnUiAsync(() =>
                    {
                        if (!Conversation.Detail(conversationId, state)) return;
                        foreach (Proposal p in Conversation.PendingProposals()) TrackProposal(p, false);
                        FetchSnapshots(conversationId, state.TrackedWork);
                    }).ConfigureAwait(false);
                }
                catch (ArmadaApiException)
                {
                    // Reconciliation only.
                }
            });
        }

        /// <summary>
        /// Send a message to the captain (creating the thread first when needed) with an optimistic copy that is
        /// confirmed or dropped on response.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <returns>False when nothing was sent (empty, or a slash command). A leading
        /// <c>//</c> is the escape for a message that starts with a slash: it is sent with one <c>/</c>.</returns>
        public bool Send(string text)
        {
            string raw = (text ?? "").Trim();
            if (raw.StartsWith("/", StringComparison.Ordinal) && !raw.StartsWith(AskCommands.Escape, StringComparison.Ordinal)) return false;
            string trimmed = AskCommands.MessageText(raw);
            if (trimmed.Length == 0) return false;
            SentHistory.Add(trimmed);
            TuiTelemetry.RecordAskMessage();
            bool showThinking = ShowThinking;
            string? existing = Conversation.ConversationId;
            string localId = AskConversation.LocalPrefix + Guid.NewGuid().ToString("N").Substring(0, 12);
            if (existing != null) AddOptimistic(existing, localId, trimmed);
            ArmadaClient client = Context.Client;
            string draftCaptain = DraftCaptainId;
            ConversationFolder? draftFolder = DraftFolder;
            _ = Task.Run(async () =>
            {
                string id;
                try
                {
                    id = existing ?? await CreateConversationAsync(client, draftCaptain, draftFolder).ConfigureAwait(false);
                }
                catch (ArmadaApiException ex)
                {
                    Context.Dispatcher.Post(() =>
                    {
                        GiveBack(null, raw);
                        Fail("Failed to start a conversation.", ex);
                    });
                    return;
                }

                if (existing == null) await OnUiAsync(() => AddOptimistic(id, localId, trimmed)).ConfigureAwait(false);
                try
                {
                    ConversationSendMessageResult? result = await client.Conversations.SendMessageAsync(id, trimmed, showThinking).ConfigureAwait(false);
                    Context.Dispatcher.Post(() =>
                    {
                        if (Conversation.ConversationId == id) Conversation.ConfirmUser(localId, result?.MessageId, result?.TurnId, Context.Clock.UtcNow, result?.QueuePosition != null);
                    });
                }
                catch (ArmadaApiException ex)
                {
                    Context.Dispatcher.Post(() =>
                    {
                        if (Conversation.ConversationId == id) Conversation.DropOptimistic(localId);
                        GiveBack(id, raw);
                        Fail("The message could not be sent.", ex);
                    });
                }
            });
            return true;
        }

        /// <summary>
        /// Stop the running turn: show "Stopping...", cancel on the server, and force-end locally after
        /// <see cref="ForceEndMs"/> when no <c>turn.changed</c> arrives.
        /// </summary>
        /// <returns>True when a stop was requested.</returns>
        public bool StopTurn()
        {
            string? id = Conversation.ConversationId;
            if (id == null || !Conversation.TurnActive || _Stopping) return false;
            _Stopping = true;
            ArmadaClient client = Context.Client;
            int grace = _ForceEndMs;
            _ = Task.Run(async () =>
            {
                try
                {
                    await client.Conversations.CancelTurnAsync(id).ConfigureAwait(false);
                }
                catch (ArmadaApiException ex)
                {
                    Context.Dispatcher.Post(() =>
                    {
                        _Stopping = false;
                        Fail("Could not stop the captain.", ex);
                    });
                    return;
                }

                await Task.Delay(grace).ConfigureAwait(false);
                Context.Dispatcher.Post(() =>
                {
                    if (Conversation.ConversationId == id && Conversation.TurnActive)
                    {
                        Conversation.TurnEnded();
                        _ = RefreshLatestAsync(id);
                    }

                    _Stopping = false;
                });
            });
            return true;
        }

        /// <summary>
        /// Run a quick action (creating the thread first when needed). <paramref name="done"/> runs on the UI loop with
        /// true when it succeeded, so a form can close.
        /// </summary>
        /// <param name="action">Action.</param>
        /// <param name="args">MCP arguments.</param>
        /// <param name="done">Completion callback, or null.</param>
        public void RunQuickAction(ConversationAction action, JsonObject args, Action<bool>? done = null)
        {
            if (action == null || String.IsNullOrEmpty(action.ToolName))
            {
                done?.Invoke(false);
                return;
            }

            ActionBusy = true;
            string? existing = Conversation.ConversationId;
            string draftCaptain = DraftCaptainId;
            ConversationFolder? draftFolder = DraftFolder;
            string tool = action.ToolName;
            string command = AskQuickActions.CommandOf(action);
            string json = (args ?? new JsonObject()).ToJsonString();
            ArmadaClient client = Context.Client;
            _ = Task.Run(async () =>
            {
                try
                {
                    string id = existing ?? await CreateConversationAsync(client, draftCaptain, draftFolder).ConfigureAwait(false);
                    Proposal? proposal = await client.Conversations.RunActionAsync(id, tool, new ArmadaRawJson(json)).ConfigureAwait(false);
                    await OnUiAsync(() =>
                    {
                        if (proposal != null && Conversation.ConversationId == id) Conversation.ApplyProposal(proposal);
                    }).ConfigureAwait(false);
                    await Task.WhenAll(RefreshLatestAsync(id), RefreshDetailAsync(id)).ConfigureAwait(false);
                    Context.Dispatcher.Post(() =>
                    {
                        ActionBusy = false;
                        if (proposal != null && proposal.Status == ProposalStatusEnum.Failed)
                        {
                            string reason = !String.IsNullOrEmpty(proposal.ErrorText) ? proposal.ErrorText! : Context.Loc.T("unknown error");
                            Context.Notifications.Toast(NotificationSeverityEnum.Error, Context.Loc.T("{{command}} failed: {{reason}}", LocalizationArgs.Of("command", command, "reason", reason)));
                        }

                        done?.Invoke(true);
                    });
                }
                catch (ArmadaApiException ex)
                {
                    Context.Dispatcher.Post(() =>
                    {
                        ActionBusy = false;
                        Fail("The quick action failed.", ex);
                        done?.Invoke(false);
                    });
                }
            });
        }

        /// <summary>
        /// Approve or deny a proposal in any thread (confirm cards and the Approvals center).
        /// </summary>
        /// <param name="conversationId">Thread id.</param>
        /// <param name="proposalId">Proposal id.</param>
        /// <param name="approve">Approve (true) or deny (false).</param>
        /// <param name="done">Called on the UI loop with the updated proposal (null on failure), or null.</param>
        /// <param name="argumentsBasis">ArgumentsBasis of the proposal as the screen showed it, so an approval runs only that.</param>
        public void Decide(string conversationId, string proposalId, bool approve, Action<Proposal?>? done = null, string? argumentsBasis = null)
        {
            if (String.IsNullOrEmpty(conversationId) || String.IsNullOrEmpty(proposalId) || !_BusyProposals.Add(proposalId)) return;
            BusyProposalsVersion++;
            ApprovalItem? pending = Context.Approvals.Find(ApprovalKindEnum.Proposal, proposalId);
            TuiTelemetry.RecordApproval(ApprovalKindEnum.Proposal, approve ? "approve" : "deny", pending?.CreatedUtc, Context.Clock.UtcNow);
            ArmadaClient client = Context.Client;
            _ = Task.Run(async () =>
            {
                try
                {
                    Proposal? updated = approve
                        ? await client.Conversations.ApproveProposalAsync(conversationId, proposalId, null, argumentsBasis ?? ShownBasis(conversationId, proposalId)).ConfigureAwait(false)
                        : await client.Conversations.DenyProposalAsync(conversationId, proposalId).ConfigureAwait(false);
                    Context.Dispatcher.Post(() =>
                    {
                        ReleaseProposal(proposalId);
                        if (updated != null)
                        {
                            if (Conversation.ConversationId == conversationId) Conversation.ApplyProposal(updated);
                            TrackProposal(updated, false);
                        }

                        if (Conversation.ConversationId == conversationId)
                        {
                            _ = RefreshLatestAsync(conversationId);
                            _ = RefreshDetailAsync(conversationId);
                        }

                        done?.Invoke(updated);
                    });
                }
                catch (ArmadaApiException ex)
                {
                    Context.Dispatcher.Post(() =>
                    {
                        ReleaseProposal(proposalId);
                        Fail(approve ? "The action could not be approved." : "The action could not be denied.", ex);
                        // A proposal that changed since it was read is shown again as it is now, to be answered anew.
                        if (ex.Code == "ProposalChanged" && Conversation.ConversationId == conversationId) _ = RefreshDetailAsync(conversationId);
                        // Needs You reads it again too.
                        if (ex.Code == "ProposalChanged") RereadProposal(conversationId, proposalId);
                        done?.Invoke(null);
                    });
                }
                catch (Exception)
                {
                    Context.Dispatcher.Post(() =>
                    {
                        ReleaseProposal(proposalId);
                        Context.Notifications.Toast(NotificationSeverityEnum.Error, approve ? Context.Loc.T("The action could not be approved.") : Context.Loc.T("The action could not be denied."));
                        done?.Invoke(null);
                    });
                }
            });
        }

        /// <summary>
        /// Whether a decision on this CLI permission request is in flight.
        /// </summary>
        /// <param name="requestId">Request id.</param>
        /// <returns>True while the call is in flight.</returns>
        public bool IsCliPermissionBusy(string requestId)
        {
            return !String.IsNullOrEmpty(requestId) && _BusyCliPermissions.Contains(requestId);
        }

        /// <summary>
        /// Decide a CLI permission request from its Ask card with the Approvals center's flow: allow once at once, allow
        /// and remember through the rule dialog (admins), deny through the optional message dialog. The card shows the
        /// outcome as soon as the call returns.
        /// </summary>
        /// <param name="request">Pending request.</param>
        /// <param name="decision">AllowOnce, AllowAndRemember, AllowForConversation, or Deny.</param>
        /// <returns>True when the decision (or its dialog) started.</returns>
        public bool DecideCliPermission(CliPermissionRequest request, CliPermissionDecisionEnum decision)
        {
            if (request == null || request.Status != CliPermissionRequestStatusEnum.Pending || IsCliPermissionBusy(request.Id)) return false;
            ApprovalItem? item = Armada.Tui.Approvals.ApprovalSources.FromCliPermission(request, Context.Loc, Context.Session.Identity?.User?.Id);
            if (item == null) return false;
            Armada.Tui.Approvals.ApprovalActions actions = new Armada.Tui.Approvals.ApprovalActions(Context);
            string id = request.Id;
            Action<CliPermissionRequest?> finished = updated =>
            {
                if (_BusyCliPermissions.Remove(id)) BusyProposalsVersion++;
                if (updated != null) Conversation.ApplyCliPermission(updated);
                else if (Conversation.ConversationId != null) _ = RefreshDetailAsync(Conversation.ConversationId);
            };
            if (decision == CliPermissionDecisionEnum.AllowOnce)
            {
                if (!actions.AllowCliPermissionOnce(item, finished)) return false;
                _BusyCliPermissions.Add(id);
                BusyProposalsVersion++;
                return true;
            }

            if (decision == CliPermissionDecisionEnum.AllowAndRemember) return actions.RememberCliPermission(item, finished) != null;
            if (decision == CliPermissionDecisionEnum.AllowForConversation) return actions.AllowCliPermissionForConversation(item, finished) != null;
            return actions.DenyCliPermission(item, finished) != null;
        }

        /// <summary>
        /// Set or clear (null) the open conversation's CLI tool permission policy. Bypass needs an admin and the strong
        /// warning first (see <see cref="Armada.Tui.Approvals.CliPermissionPolicyChoice"/>); this call sends the change.
        /// </summary>
        /// <param name="target">Thread.</param>
        /// <param name="policy">Policy, or null to inherit.</param>
        /// <param name="done">Called on the UI loop with the updated thread (null on failure), or null.</param>
        public void SetCliPermissionPolicy(Conversation target, CliPermissionPolicyEnum? policy, Action<Conversation?>? done = null)
        {
            if (target == null) return;
            ArmadaClient client = Context.Client;
            _ = Task.Run(async () =>
            {
                try
                {
                    Conversation? updated = await client.Conversations.SetCommandPolicyAsync(target.Id, policy).ConfigureAwait(false);
                    Context.Dispatcher.Post(() =>
                    {
                        Conversation merged = updated ?? target;
                        merged.CliPermissionPolicy = updated?.CliPermissionPolicy ?? policy;
                        FoldThread(merged, Conversation.ConversationId);
                        Conversation.ApplyThread(merged);
                        LoadUnknownCaptain(merged);
                        if (policy == CliPermissionPolicyEnum.Bypass)
                            Context.Notifications.Toast(NotificationSeverityEnum.Warning, Context.Loc.T("CLI tools bypass is on: the captain runs any command in this conversation without asking."));
                        done?.Invoke(merged);
                    });
                }
                catch (ArmadaApiException ex)
                {
                    Context.Dispatcher.Post(() =>
                    {
                        Fail("The CLI tools policy could not be changed.", ex);
                        done?.Invoke(null);
                    });
                }
            });
        }

        /// <summary>
        /// Whether the user is looking at this thread right now (Ask open on it and the terminal focused); new prompts
        /// there do not ring or toast.
        /// </summary>
        /// <param name="conversationId">Thread id, or null.</param>
        /// <returns>True when watching.</returns>
        public bool IsWatchingThread(string? conversationId)
        {
            return !String.IsNullOrEmpty(conversationId) && IsWatching(conversationId!);
        }

        /// <summary>
        /// Whether an approve or deny call for this proposal is in flight. Decisions on other proposals are not
        /// blocked by it.
        /// </summary>
        /// <param name="proposalId">Proposal id.</param>
        /// <returns>True while the call is in flight.</returns>
        public bool IsProposalBusy(string proposalId)
        {
            return !String.IsNullOrEmpty(proposalId) && _BusyProposals.Contains(proposalId);
        }

        /// <summary>
        /// Update a thread (title, captain, pin, archive) and fold the result into the list and the open
        /// conversation.
        /// </summary>
        /// <param name="target">Thread.</param>
        /// <param name="patch">Changed fields.</param>
        /// <param name="done">Called on the UI loop with the merged thread (null on failure), or null.</param>
        public void UpdateThread(Conversation target, ConversationUpdateRequest patch, Action<Conversation?>? done = null)
        {
            if (target == null || patch == null) return;
            ArmadaClient client = Context.Client;
            _ = Task.Run(async () =>
            {
                try
                {
                    Conversation? updated = await client.Conversations.UpdateAsync(target.Id, patch).ConfigureAwait(false);
                    Context.Dispatcher.Post(() =>
                    {
                        Conversation merged = updated ?? Patched(target, patch);
                        FoldThread(merged, Conversation.ConversationId);
                        Conversation.ApplyThread(merged);
                        LoadUnknownCaptain(merged);
                        EnsureTools();
                        done?.Invoke(merged);
                    });
                }
                catch (ArmadaApiException ex)
                {
                    Context.Dispatcher.Post(() =>
                    {
                        Fail("The conversation could not be updated.", ex);
                        done?.Invoke(null);
                    });
                }
            });
        }

        /// <summary>
        /// Rename a thread (ignored when unchanged or blank).
        /// </summary>
        /// <param name="target">Thread.</param>
        /// <param name="title">New title.</param>
        public void Rename(Conversation target, string title)
        {
            string next = (title ?? "").Trim();
            if (target == null || next.Length == 0 || next == target.Title) return;
            ConversationUpdateRequest patch = new ConversationUpdateRequest();
            patch.Title = next.Length > 200 ? next.Substring(0, 200) : next;
            UpdateThread(target, patch);
        }

        /// <summary>
        /// Pin or unpin a thread.
        /// </summary>
        /// <param name="target">Thread.</param>
        public void TogglePin(Conversation target)
        {
            if (target == null) return;
            ConversationUpdateRequest patch = new ConversationUpdateRequest();
            patch.Pinned = !target.Pinned;
            UpdateThread(target, patch);
        }

        /// <summary>
        /// Archive or unarchive a thread.
        /// </summary>
        /// <param name="target">Thread.</param>
        public void ToggleArchive(Conversation target)
        {
            if (target == null) return;
            ConversationUpdateRequest patch = new ConversationUpdateRequest();
            patch.Archived = !target.Archived;
            UpdateThread(target, patch);
        }

        /// <summary>
        /// Choose the captain: for the open thread it updates the thread (empty clears it); for a new conversation it
        /// changes the remembered draft captain.
        /// </summary>
        /// <param name="captainId">Captain id, or empty for none.</param>
        public void SetCaptain(string? captainId)
        {
            string id = captainId ?? "";
            if (Conversation.Thread == null)
            {
                DraftCaptainId = id;
                Context.Prefs.Current.AskDraftCaptainId = id;
                Context.Prefs.Save();
                EnsureTools();
                return;
            }

            if (id.Length > 0)
            {
                Context.Prefs.Current.AskDraftCaptainId = id;
                Context.Prefs.Save();
            }

            ConversationUpdateRequest patch = new ConversationUpdateRequest();
            patch.CaptainId = id.Length > 0 ? id : null;
            patch.CaptainIdSpecified = true;
            UpdateThread(Conversation.Thread, patch);
        }

        /// <summary>
        /// Ask the server to summarize a thread.
        /// </summary>
        /// <param name="target">Thread.</param>
        public void Summarize(Conversation target)
        {
            if (target == null) return;
            ArmadaClient client = Context.Client;
            string title = String.IsNullOrEmpty(target.Title) ? Context.Loc.T("New conversation") : target.Title;
            _ = Task.Run(async () =>
            {
                try
                {
                    await client.Conversations.SummarizeAsync(target.Id).ConfigureAwait(false);
                    Context.Dispatcher.Post(() => Context.Notifications.Toast(NotificationSeverityEnum.Info,
                        Context.Loc.T("Summarizing \"{{title}}\". The summary will appear in the conversation.", LocalizationArgs.Of("title", title))));
                }
                catch (ArmadaApiException ex)
                {
                    Context.Dispatcher.Post(() => Fail("The conversation could not be summarized.", ex));
                }
            });
        }

        /// <summary>
        /// Delete a thread after the dashboard's confirmation.
        /// </summary>
        /// <param name="target">Thread.</param>
        /// <returns>The dialog, or null.</returns>
        public Modals.ConfirmDialog? Delete(Conversation target)
        {
            if (target == null) return null;
            string title = String.IsNullOrEmpty(target.Title) ? Context.Loc.T("New conversation") : target.Title;
            string message = Context.Loc.T("Delete \"{{title}}\"? Its messages and action history are removed. Work it started keeps running and stays visible on the normal pages.", LocalizationArgs.Of("title", title));
            return Context.Confirm("Delete conversation", message, () => DeleteNow(target), "Delete");
        }

        /// <summary>
        /// Delete a thread without confirmation.
        /// </summary>
        /// <param name="target">Thread.</param>
        public void DeleteNow(Conversation target)
        {
            ArmadaClient client = Context.Client;
            DeleteProgress.RunVoid(Context, "Deleting conversation", ct => client.Conversations.DeleteAsync(target.Id, ct), () =>
            {
                Folders.Remove(target.Id);
                Context.Notifications.Toast(NotificationSeverityEnum.Success, Context.Loc.T("Conversation deleted."));
                LeaveDeleted(target.Id);
            }, "The conversation could not be deleted.");
        }

        /// <summary>
        /// A conversation is gone: forget its draft and what it waits for, and when it is open start a new one.
        /// </summary>
        /// <param name="conversationId">Conversation id.</param>
        /// <exception cref="ArgumentNullException">Thrown when the id is null.</exception>
        public void LeaveDeleted(string conversationId)
        {
            ArgumentNullException.ThrowIfNull(conversationId);
            foreach (ApprovalItem item in Context.Approvals.Items.Where(i => i.Kind == ApprovalKindEnum.Proposal && i.ParentId == conversationId).ToList())
                Context.Approvals.Remove(ApprovalKindEnum.Proposal, item.EntityId);
            if (conversationId == Conversation.ConversationId)
            {
                // Navigate first: the screen saves its draft under the deleted thread, and the new conversation starts empty.
                if (Viewing) Context.Navigate(Executives.Route);
                Conversation.Reset(null);
                _Drafts[""] = "";
            }

            _Drafts.Remove(conversationId);
            foreach (string setId in _QuestionDrafts.Where(d => d.Value.ConversationId == conversationId).Select(d => d.Key).ToList()) _QuestionDrafts.Remove(setId);
        }

        /// <summary>
        /// Load the page before the oldest persisted message.
        /// </summary>
        /// <returns>True when a load started.</returns>
        public bool LoadOlder()
        {
            string? id = Conversation.ConversationId;
            if (id == null || LoadingOlder || !Conversation.HasMore) return false;
            ConversationMessage? oldest = Conversation.Messages.FirstOrDefault(m => !AskConversation.IsLocal(m));
            if (oldest == null) return false;
            LoadingOlder = true;
            OlderFailed = false;
            ArmadaClient client = Context.Client;
            ConversationMessageEnumerateQuery q = new ConversationMessageEnumerateQuery();
            q.BeforeSequence = oldest.Sequence;
            q.MaxResults = MessagePageSize;
            _ = Task.Run(async () =>
            {
                try
                {
                    ConversationMessagePage? page = await client.Conversations.EnumerateMessagesAsync(id, q).ConfigureAwait(false);
                    Context.Dispatcher.Post(() =>
                    {
                        LoadingOlder = false;
                        Conversation.Older(id, page?.Messages ?? new List<ConversationMessage>(), page?.HasMore ?? false);
                        FetchToolCalls(id);
                    });
                }
                catch (ArmadaApiException ex)
                {
                    Context.Dispatcher.Post(() =>
                    {
                        LoadingOlder = false;
                        if (Conversation.ConversationId == id) OlderFailed = true;
                        Fail("Failed to load earlier messages.", ex);
                    });
                }
            });
            return true;
        }

        /// <summary>
        /// Mark a thread read (never while the terminal is unfocused or the Ask screen is not showing).
        /// </summary>
        /// <param name="conversationId">Thread id.</param>
        /// <returns>True when the read call was made.</returns>
        public bool MarkRead(string conversationId)
        {
            if (!Viewing || !Context.Notifications.TerminalFocused) return false;
            bool counted = Folders.MarkedRead(conversationId);

            ArmadaClient client = Context.Client;
            _ = Task.Run(async () =>
            {
                try
                {
                    await client.Conversations.MarkReadAsync(conversationId).ConfigureAwait(false);
                    if (counted) Context.Dispatcher.Post(() => Folders.ScheduleReload(false));
                }
                catch (ArmadaApiException) { }
            });
            return true;
        }

        /// <summary>
        /// The terminal gained or lost focus: mark the open thread read when focus returns.
        /// </summary>
        /// <param name="focused">Focused.</param>
        public void OnTerminalFocusChanged(bool focused)
        {
            if (focused && Conversation.ConversationId != null) MarkRead(Conversation.ConversationId);
        }

        /// <summary>
        /// The context sentence "Ask about this" pre-fills for a route, for example
        /// <c>On vessel TUIKit (vsl_...): </c> (the entity name is used when known).
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="entityName">Entity name, or null.</param>
        /// <returns>Sentence, or empty for Ask itself.</returns>
        public static string ContextPrefix(Routing.RouteMatch? route, string? entityName)
        {
            if (route == null || route.Route.ScreenName == "AskScreen") return "";
            string? id = route.Param("id") ?? route.Param("runId") ?? route.Param("conversationId");
            string kind = EntityKind(route.Route.Pattern);
            if (id != null && kind.Length > 0)
                return "On " + kind + " " + (String.IsNullOrEmpty(entityName) ? id : entityName + " (" + id + ")") + ": ";
            if (id != null) return "On " + route.Route.Title + " " + id + ": ";
            return "On the " + route.Route.Title + " screen (" + route.FullPath + "): ";
        }

        /// <summary>
        /// Pre-fill the composer of a saved conversation, for when it is opened next ("Plan this" on a backlog item opens a
        /// conversation on the vessel with the plan prompt waiting). Nothing is sent until the user presses Enter.
        /// </summary>
        /// <param name="conversationId">Conversation.</param>
        /// <param name="prompt">Composer text.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public void SeedDraft(string conversationId, string prompt)
        {
            if (conversationId == null) throw new ArgumentNullException(nameof(conversationId));
            if (prompt == null) throw new ArgumentNullException(nameof(prompt));
            _Drafts[conversationId] = prompt;
        }

        /// <summary>
        /// Open a new conversation with <paramref name="prompt"/> pre-filled in the composer (the Failure tab's question
        /// about a failure). Nothing is sent until the user presses Enter.
        /// </summary>
        /// <param name="prompt">Composer text.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="prompt"/> is null.</exception>
        public void AskWithPrompt(string prompt)
        {
            if (prompt == null) throw new ArgumentNullException(nameof(prompt));
            if (Conversation.ConversationId == null && Context.Router.Current?.Route.ScreenName == "AskScreen")
            {
                // Already on a new conversation: the route does not change, so fill the composer in place.
                ComposerDraft = prompt;
                DraftChanged?.Invoke(this, prompt);
                return;
            }

            _NewDraftSeed = prompt;
            _DraftFolderId = null;
            Context.Navigate(Executives.Route);
        }

        /// <summary>
        /// The executive of the open conversation, or the chosen one; null for the built-in executive.
        /// </summary>
        public string? ConversationExecutiveId
        {
            get { return Conversation.Thread?.EmployeeId ?? DraftFolder?.EmployeeId ?? Executives.ActiveId; }
        }

        /// <summary>
        /// Show the conversations of one executive; new conversations are with that executive.
        /// </summary>
        /// <param name="executiveId">Employee id, or null for every executive.</param>
        public void ChooseExecutive(string? executiveId)
        {
            Executives.Choose(executiveId);
        }

        /// <summary>
        /// The switcher (<c>Alt+E</c>): choose the executive, then start a new conversation with it, on the screen or in the dock.
        /// </summary>
        /// <returns>The picker.</returns>
        public Modals.PickerModal<string> SwitchExecutive()
        {
            return Executives.Pick(id =>
            {
                Executives.Choose(id);
                if (Context.Prefs.Current.AskDockVisible && !Viewing) Open(null);
                else Context.Navigate(Executives.Route);
            });
        }

        /// <summary>
        /// Which executive the conversation is with, whether it is frozen, and the key that switches; empty while there is only
        /// one executive and nothing is frozen.
        /// </summary>
        /// <returns>The line, translated.</returns>
        public string ExecutiveLine()
        {
            string? id = ConversationExecutiveId;
            bool frozen = Context.Status.Freezes.Any(f => FreezeText.Covers(f, id));
            if (Executives.All.Count < 2 && !frozen) return "";
            return Context.Loc.T("Executive") + ": " + Executives.Label(id) + (frozen ? "  [" + Context.Loc.T("Frozen") + "]" : "") + "  [Alt+E]";
        }

        /// <summary>
        /// "Ask about this": open a new conversation with the current screen's context pre-filled in the composer
        /// (the entity's name is looked up for vessels, missions, voyages, captains, and fleets).
        /// </summary>
        /// <param name="route">Current route.</param>
        public void AskAbout(Routing.RouteMatch? route)
        {
            if (route == null || route.Route.ScreenName == "AskScreen")
            {
                Context.Navigate(Conversation.ConversationId != null ? TabLinks.Conversation(Conversation.ConversationId) : Executives.Route);
                return;
            }

            string? id = route.Param("id");
            string kind = EntityKind(route.Route.Pattern);
            _NewDraftSeed = ContextPrefix(route, null);
            _DraftFolderId = null;
            Context.Navigate(Executives.Route);
            if (id == null || kind.Length == 0) return;
            ArmadaClient client = Context.Client;
            _ = Task.Run(async () =>
            {
                string? name = null;
                try
                {
                    if (kind == "vessel") name = (await client.Vessels.GetAsync(id).ConfigureAwait(false))?.Name;
                    else if (kind == "mission") name = (await client.Missions.GetAsync(id).ConfigureAwait(false))?.Title;
                    else if (kind == "voyage") name = (await client.Voyages.GetDetailAsync(id).ConfigureAwait(false))?.Voyage?.Title;
                    else if (kind == "captain") name = (await client.Captains.GetAsync(id).ConfigureAwait(false))?.Name;
                    else if (kind == "fleet") name = (await client.Fleets.GetAsync(id).ConfigureAwait(false))?.Fleet?.Name;
                }
                catch (ArmadaApiException)
                {
                    name = null;
                }

                if (String.IsNullOrEmpty(name)) return;
                string plain = ContextPrefix(route, null);
                string named = ContextPrefix(route, name);
                Context.Dispatcher.Post(() =>
                {
                    if (Conversation.ConversationId != null || ComposerDraft != plain) return;
                    ComposerDraft = named;
                    DraftChanged?.Invoke(this, named);
                });
            });
        }

        /// <summary>
        /// Toggle "Show thinking".
        /// </summary>
        public void ToggleShowThinking()
        {
            Context.Prefs.Current.AskShowThinking = !Context.Prefs.Current.AskShowThinking;
            Context.Prefs.Save();
        }

        /// <summary>
        /// The display name of a captain id, or null.
        /// </summary>
        /// <param name="captainId">Captain id.</param>
        /// <returns>Name or null.</returns>
        public string? CaptainName(string? captainId)
        {
            if (String.IsNullOrEmpty(captainId)) return null;
            return Captains.FirstOrDefault(c => c.Id == captainId)?.Name;
        }

        /// <summary>
        /// Who speaks in the open conversation's replies: its executive by name, or the captain's name when the executive
        /// is not known (yet).
        /// </summary>
        /// <param name="captainId">Captain id of the reply, or null for the active captain.</param>
        /// <returns>Name, or null when neither is known.</returns>
        public string? SpeakerName(string? captainId)
        {
            return Executives.NameOf(ConversationExecutiveId) ?? CaptainName(captainId) ?? ActiveCaptain?.Name;
        }

        /// <summary>
        /// The captain that ran a reply, to show beside the executive's name; null when the speaker already is the captain
        /// or no captain is known.
        /// </summary>
        /// <param name="captainId">Captain id of the reply, or null for the active captain.</param>
        /// <returns>Captain name or null.</returns>
        public string? SpeakerCaptain(string? captainId)
        {
            if (Executives.NameOf(ConversationExecutiveId) == null) return null;
            return String.IsNullOrEmpty(captainId) ? ActiveCaptain?.Name : CaptainName(captainId);
        }

        /// <summary>
        /// The question a person is at in an open set, with the answers filled in so far. Call on the UI loop.
        /// </summary>
        /// <param name="set">Open set.</param>
        /// <returns>The kept draft, or one at question 1.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the set is null.</exception>
        public AskQuestionDraft QuestionDraft(ConversationQuestionSet set)
        {
            ArgumentNullException.ThrowIfNull(set);
            if (!_QuestionDrafts.TryGetValue(set.Id, out AskQuestionDraft? draft)) return new AskQuestionDraft { ConversationId = set.ConversationId };
            draft.Step = ConversationQuestionSteps.Restore(set, draft.Answers, draft.Step);
            return draft;
        }

        /// <summary>
        /// Keep what is filled in for one question, complete or not. Nothing is kept for a closed set. Call on the UI loop.
        /// </summary>
        /// <param name="set">Set.</param>
        /// <param name="answer">Answer with the number of its question.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public void KeepQuestionAnswer(ConversationQuestionSet set, ConversationQuestionAnswer answer)
        {
            ArgumentNullException.ThrowIfNull(set);
            ArgumentNullException.ThrowIfNull(answer);
            if (Conversation.IsQuestionSetClosed(set.Id)) return;
            AskQuestionDraft draft = QuestionDraft(set);
            draft.Answers.RemoveAll(a => a.Question == answer.Question);
            draft.Answers.Add(answer);
            _QuestionDrafts[set.Id] = draft;
        }

        /// <summary>
        /// Keep the answer of the current question and go to the next or the previous one. Call on the UI loop.
        /// </summary>
        /// <param name="set">Set.</param>
        /// <param name="answer">Answer of the current question.</param>
        /// <param name="forward">True for the next question, false for the one before.</param>
        /// <returns>An English error when the person stays at the question, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public string? StepQuestions(ConversationQuestionSet set, ConversationQuestionAnswer answer, bool forward)
        {
            KeepQuestionAnswer(set, answer);
            if (Conversation.IsQuestionSetClosed(set.Id)) return _QuestionsClosed;
            AskQuestionDraft draft = QuestionDraft(set);
            if (forward && !ConversationQuestionSteps.CanGoOn(set, draft.Answers, draft.Step)) return _QuestionUnanswered;
            draft.Step = forward ? ConversationQuestionSteps.Next(set, draft.Answers, draft.Step) : ConversationQuestionSteps.Back(set, draft.Step);
            return null;
        }

        /// <summary>
        /// Keep the answer of the last question, send all answers of the set and reconcile its authoritative state, including
        /// conflicts.
        /// </summary>
        /// <param name="set">Set.</param>
        /// <param name="last">Answer of the last question.</param>
        /// <returns>An English error, or null when the answers were taken.</returns>
        public async Task<string?> AnswerQuestionsAsync(ConversationQuestionSet set, ConversationQuestionAnswer last)
        {
            string? refusal = null;
            List<ConversationQuestionAnswer> answers = new List<ConversationQuestionAnswer>();
            await OnUiAsync(() =>
            {
                KeepQuestionAnswer(set, last);
                if (Conversation.IsQuestionSetClosed(set.Id))
                {
                    refusal = _QuestionsClosed;
                    return;
                }

                try { answers = ConversationQuestionRules.Normalize(set.Questions, QuestionDraft(set).Answers); }
                catch (ArgumentException) { refusal = _QuestionUnanswered; }
            }).ConfigureAwait(false);
            if (refusal != null) return refusal;
            try
            {
                ConversationQuestionAnswerResponse? response = await Context.Client.Conversations.AnswerQuestionsAsync(set.ConversationId, set.Id, answers).ConfigureAwait(false);
                if (response == null) return "No answer was returned. Try again.";
                await OnUiAsync(() => ApplyQuestions(response.QuestionSet)).ConfigureAwait(false);
                await RefreshLatestAsync(set.ConversationId).ConfigureAwait(false);
                return null;
            }
            catch (ArmadaApiException ex)
            {
                await RefreshLatestAsync(set.ConversationId).ConfigureAwait(false);
                // Any other conflict, such as a retired executive, leaves the questions open: the server says why.
                if (!IsQuestionClosed(ex)) return ex.Message;
                await ReadClosedQuestionsAsync(set).ConfigureAwait(false);
                return _QuestionsClosed;
            }
        }

        /// <summary>Dismiss a question card without starting a turn.</summary>
        public void DismissQuestions(ConversationQuestionSet set)
        {
            if (set.State != ConversationQuestionStateEnum.Open || !_DismissingQuestions.Add(set.Id)) return;
            _ = Task.Run(async () =>
            {
                bool refusedClosed = false;
                try
                {
                    ConversationQuestionSet? response = await Context.Client.Conversations.DismissQuestionsAsync(set.ConversationId, set.Id).ConfigureAwait(false);
                    if (response == null) throw new InvalidOperationException("No answer was returned. Try again.");
                    await OnUiAsync(() => ApplyQuestions(response)).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is ArmadaApiException || ex is InvalidOperationException)
                {
                    refusedClosed = ex is ArmadaApiException api && IsQuestionClosed(api);
                    await OnUiAsync(() => Context.Notifications.Toast(NotificationSeverityEnum.Error, Context.Loc.T(ex.Message))).ConfigureAwait(false);
                }
                finally
                {
                    await OnUiAsync(() => _DismissingQuestions.Remove(set.Id)).ConfigureAwait(false);
                }
                await RefreshLatestAsync(set.ConversationId).ConfigureAwait(false);
                if (refusedClosed) await ReadClosedQuestionsAsync(set).ConfigureAwait(false);
            });
        }

        /// <summary>
        /// After a socket reconnect: refetch the thread list and the open conversation so nothing missed while offline
        /// is lost.
        /// </summary>
        public void HandleReconnect()
        {
            if (!Context.Session.IsSignedIn) return;
            Folders.Load();
            string? id = Conversation.ConversationId;
            if (id != null) LoadConversation(id, true);
        }

        /// <summary>
        /// Handle a parsed Ask event (socket or scripted source).
        /// </summary>
        /// <param name="e">Event.</param>
        public void HandleEvent(AskEvent e)
        {
            if (e == null) return;
            AskThreadListLogic.ApplyActivity(Activity, e);
            string? openId = Conversation.ConversationId;
            if (e.Type == "proposal.changed" && e.Proposal != null) TrackProposal(e.Proposal, !IsWatching(e.ConversationId));
            if (e.Type == "conversation.changed" && e.Thread != null)
            {
                bool unread = e.Thread.UnreadCount > 0;
                FoldThread(e.Thread, openId);
                if (e.ConversationId == openId && unread) MarkRead(e.ConversationId);
            }

            if (e.ConversationId != openId) return;
            TrackedWork? prior = e.Type == "conversation.work" ? Conversation.Work(e.TrackedWorkId) : null;
            Conversation.Apply(e, Context.Clock.UtcNow);
            if (e.Type == "conversation.message") FetchToolCalls(e.ConversationId);
            if (e.Type == "conversation.work" && !String.IsNullOrEmpty(e.TrackedWorkId)) FetchWorkRows(e.ConversationId, e.TrackedWorkId!);
            if (e.Type == "turn.changed" && e.State != TurnPhaseEnum.Started)
            {
                _Stopping = false;
                _ = RefreshLatestAsync(e.ConversationId);
            }
            else if (e.Type == "conversation.work" && e.Snapshot != null && prior == null)
            {
                _ = RefreshDetailAsync(e.ConversationId);
            }
        }

        #endregion

        #region Private-Methods

        // The wait is part of it: a message that starts to wait asks again.
        private string ReadinessKey()
        {
            return ConversationExecutiveId + " " + ActiveCaptainId + " " + Conversation.WaitDetail;
        }

        private static string EntityKind(string pattern)
        {
            string p = pattern ?? "";
            if (p.StartsWith("/vessels/:id", StringComparison.Ordinal)) return "vessel";
            if (p.StartsWith("/missions/:id", StringComparison.Ordinal)) return "mission";
            if (p.StartsWith("/voyages/:id", StringComparison.Ordinal)) return "voyage";
            if (p.StartsWith("/captains/:id", StringComparison.Ordinal)) return "captain";
            if (p.StartsWith("/fleets/:id", StringComparison.Ordinal)) return "fleet";
            if (p.StartsWith("/deployments/:id", StringComparison.Ordinal)) return "deployment";
            if (p.StartsWith("/incidents/:id", StringComparison.Ordinal)) return "incident";
            if (p.StartsWith("/releases/:id", StringComparison.Ordinal)) return "release";
            if (p.StartsWith("/environments/:id", StringComparison.Ordinal)) return "environment";
            if (p.StartsWith("/backlog/:id", StringComparison.Ordinal)) return "backlog item";
            if (p.StartsWith("/checks/:id", StringComparison.Ordinal)) return "check run";
            if (p.StartsWith("/merge-queue/:id", StringComparison.Ordinal)) return "merge queue entry";
            if (p.StartsWith("/fleet-actions/runs/:id", StringComparison.Ordinal)) return "fleet action run";
            if (p.StartsWith("/runbooks/:id", StringComparison.Ordinal)) return "runbook";
            return "";
        }

        private void OnConversationEvent(ArmadaSocketMessage message)
        {
            if (message.Type == ArmadaEventTypes.ConversationFoldersChanged)
            {
                Folders.FoldersChanged(message.GetData<ConversationFoldersChangedEvent>()?.EmployeeId);
                return;
            }

            AskEvent? e = AskEventParser.Parse(message);
            if (e != null) HandleEvent(e);
        }

        private void OnQuestionEvent(ArmadaSocketMessage message)
        {
            ConversationQuestionEvent? data = message.GetData<ConversationQuestionEvent>();
            if (data?.ConversationId != Conversation.ConversationId) return;
            if (data?.QuestionSet != null) ApplyQuestions(data.QuestionSet);
            if (data?.ConversationId != null) _ = RefreshLatestAsync(data.ConversationId);
        }

        // A closed set shows its own answers, so what was filled in here is forgotten.
        private void ApplyQuestions(ConversationQuestionSet set)
        {
            Conversation.ApplyQuestionSet(set);
            if (Conversation.IsQuestionSetClosed(set.Id)) _QuestionDrafts.Remove(set.Id);
        }

        private static bool IsQuestionClosed(ArmadaApiException ex)
        {
            return ex.StatusCode == 409 && String.Equals(ex.Code, ConversationQuestionRefusedException.ClosedCode, StringComparison.Ordinal);
        }

        // The set closed on the server and its event did not come. The newest page does not hold a card further up, so its
        // own message is read.
        private async Task ReadClosedQuestionsAsync(ConversationQuestionSet set)
        {
            long? sequence = null;
            await OnUiAsync(() =>
            {
                if (Conversation.ConversationId == set.ConversationId && !Conversation.IsQuestionSetClosed(set.Id))
                    sequence = Conversation.Messages.FirstOrDefault(m => m.QuestionSet?.Id == set.Id)?.Sequence;
            }).ConfigureAwait(false);
            if (sequence == null) return;
            try
            {
                ConversationMessageEnumerateQuery q = new ConversationMessageEnumerateQuery();
                q.BeforeSequence = sequence.Value + 1;
                q.MaxResults = 1;
                ConversationMessagePage? page = await Context.Client.Conversations.EnumerateMessagesAsync(set.ConversationId, q).ConfigureAwait(false);
                ConversationQuestionSet? current = page?.Messages?.FirstOrDefault(m => m.QuestionSet?.Id == set.Id)?.QuestionSet;
                if (current != null) await OnUiAsync(() => ApplyQuestions(current)).ConfigureAwait(false);
            }
            catch (ArmadaApiException)
            {
                // Reconciliation only; the refusal itself is shown.
            }
        }

        private void OnCliPermissionEvent(ArmadaSocketMessage message)
        {
            CliPermissionEvent? data = message?.GetData<CliPermissionEvent>();
            CliPermissionRequest? request = data?.Request;
            if (request == null) return;
            if (String.IsNullOrEmpty(request.Id) && !String.IsNullOrEmpty(data!.RequestId)) request.Id = data.RequestId!;
            if (data!.Status.HasValue) request.Status = data.Status.Value;
            Conversation.ApplyCliPermission(request);
        }

        private bool IsWatching(string conversationId)
        {
            return Viewing && Context.Notifications.TerminalFocused && Conversation.ConversationId == conversationId;
        }

        private void FoldThread(Conversation thread, string? openId)
        {
            Folders.Apply(thread, openId);
        }

        private void RereadProposal(string conversationId, string proposalId)
        {
            Task.Run(async () =>
            {
                try
                {
                    EnumerationResult<Proposal>? page = await Context.Client.Conversations.EnumerateProposalsAsync(conversationId, new EnumerationQuery { MaxResults = 100 }).ConfigureAwait(false);
                    Proposal? now = page?.Objects?.FirstOrDefault(p => p.Id == proposalId);
                    Context.Dispatcher.Post(() =>
                    {
                        if (now != null && now.Status == ProposalStatusEnum.Pending) TrackProposal(now, false);
                        Context.Status.RefreshInbox();
                    });
                }
                catch (Exception)
                {
                    Context.Dispatcher.Post(() => Context.Status.RefreshInbox());
                }
            });
        }

        private void TrackProposal(Proposal proposal, bool notify)
        {
            if (proposal.Status != ProposalStatusEnum.Pending)
            {
                Context.Approvals.Remove(ApprovalKindEnum.Proposal, proposal.Id);
                return;
            }

            string threadTitle = ConversationFolderLogic.FindConversation(Folders.List, proposal.ConversationId)?.Title
                ?? (Conversation.Thread != null && Conversation.Thread.Id == proposal.ConversationId ? Conversation.Thread.Title : Context.Loc.T("a conversation"));
            ApprovalItem item = new ApprovalItem();
            item.Kind = ApprovalKindEnum.Proposal;
            item.EntityId = proposal.Id;
            item.ParentId = proposal.ConversationId;
            item.ToolName = proposal.ToolName;
            item.Arguments = proposal.ArgumentsText;
            item.ExpiresUtc = proposal.ExpiresUtc;
            item.EntityName = threadTitle;
            // The same words as the inbox of the Admiral; the name of the tool only when nothing says what it would do.
            bool described = !String.IsNullOrEmpty(proposal.SummaryText);
            item.Title = described
                ? Context.Loc.T("Waiting for your approval: {{summary}}", LocalizationArgs.Of("summary", proposal.SummaryText))
                : Context.Loc.T("Approval needed in {{title}}: {{tool}}", LocalizationArgs.Of("title", threadTitle, "tool", proposal.ToolName));
            item.Detail = described ? threadTitle : "";
            item.Route = proposal.ConversationId.Length > 0 ? TabLinks.Conversation(proposal.ConversationId) : proposal.MissionId != null ? "/missions/" + Uri.EscapeDataString(proposal.MissionId) : TabLinks.DecisionsPath;
            item.Urgency = 3;
            item.Source = Executives.NameOf(proposal.ExecutiveId) ?? Context.Names.Employee(proposal.EmployeeId ?? proposal.ExecutiveId) ?? "Executive";
            item.CreatedUtc = proposal.CreatedUtc;
            bool isNew = Context.Approvals.Find(ApprovalKindEnum.Proposal, proposal.Id) == null;
            Context.Approvals.Upsert(item, notify);
            if (isNew && notify)
            {
                string route = item.Route;
                Context.Notifications.Toast(NotificationSeverityEnum.Warning, item.Title + (String.IsNullOrEmpty(item.Detail) ? "" : " - " + item.Detail), "Open|verb", () => Context.Navigate(route), route);
            }
        }

        private void FetchToolCalls(string conversationId)
        {
            ArmadaClient client = Context.Client;
            foreach (string messageId in Conversation.MessagesNeedingToolCalls())
            {
                string key = conversationId + "/" + messageId;
                if (!_ToolCallFetches.Add(key)) continue;
                _ = Task.Run(async () =>
                {
                    List<ConversationToolCall> calls = new List<ConversationToolCall>();
                    try
                    {
                        // Every page of the message's tool calls, in the order they were made.
                        calls = await ArmadaPaging.ReadAllAsync(new ConversationToolCallQuery { MessageId = messageId, Order = EnumerationOrderEnum.CreatedAscending }, (query, t) => client.Conversations.EnumerateToolCallsAsync(conversationId, query, t)).ConfigureAwait(false);

                        Context.Dispatcher.Post(() =>
                        {
                            _ToolCallFetches.Remove(key);
                            Conversation.ApplyToolCalls(conversationId, messageId, calls);
                        });
                    }
                    catch (ArmadaApiException)
                    {
                        // The message shows no tool chips until the next reconciliation.
                        Context.Dispatcher.Post(() => _ToolCallFetches.Remove(key));
                    }
                });
            }
        }

        private void FetchWorkRows(string conversationId, string workId)
        {
            TrackedWork? work = Conversation.Work(workId);
            TrackedWorkSnapshot? snapshot = Conversation.SnapshotFor(workId);
            TrackedEntityTypeEnum type = snapshot?.EntityType ?? work?.EntityType ?? TrackedEntityTypeEnum.Voyage;
            if (type != TrackedEntityTypeEnum.Voyage && type != TrackedEntityTypeEnum.Mission && type != TrackedEntityTypeEnum.FleetActionRun) return;
            string key = conversationId + "/" + workId;
            if (!_WorkRowFetches.Add(key))
            {
                // A fetch is running; read again when it finishes so the card shows the newest rows.
                _WorkRowRefetch.Add(key);
                return;
            }

            ArmadaClient client = Context.Client;
            _ = Task.Run(async () =>
            {
                AskWorkRows? rows = null;
                try
                {
                    EnumerationQuery q = new EnumerationQuery();
                    q.MaxResults = AskWorkRows.PageSize;
                    q.Order = EnumerationOrderEnum.CreatedAscending;
                    rows = new AskWorkRows();
                    if (type == TrackedEntityTypeEnum.FleetActionRun)
                    {
                        EnumerationResult<TrackedWorkTargetSnapshot>? page = await client.Conversations.EnumerateWorkTargetsAsync(conversationId, workId, q).ConfigureAwait(false);
                        rows.Targets = page?.Objects ?? new List<TrackedWorkTargetSnapshot>();
                        rows.TotalRecords = page?.TotalRecords ?? rows.Targets.Count;
                    }
                    else
                    {
                        EnumerationResult<TrackedWorkMissionSnapshot>? page = await client.Conversations.EnumerateWorkMissionsAsync(conversationId, workId, q).ConfigureAwait(false);
                        rows.Missions = page?.Objects ?? new List<TrackedWorkMissionSnapshot>();
                        rows.TotalRecords = page?.TotalRecords ?? rows.Missions.Count;
                    }
                }
                catch (ArmadaApiException)
                {
                    rows = null;
                }

                Context.Dispatcher.Post(() =>
                {
                    _WorkRowFetches.Remove(key);
                    if (rows != null) Conversation.ApplyWorkRows(conversationId, workId, rows);
                    if (_WorkRowRefetch.Remove(key) && Conversation.ConversationId == conversationId) FetchWorkRows(conversationId, workId);
                });
            });
        }

        private void FetchSnapshots(string conversationId, List<TrackedWork> work)
        {
            List<TrackedWork> missing = work
                .Where(w => !Conversation.Snapshots.ContainsKey(w.Id) && w.Snapshot == null)
                .OrderByDescending(w => AskWorkLogic.IsActive(w) ? 1 : 0)
                .Take(SnapshotFetchLimit)
                .ToList();
            ArmadaClient client = Context.Client;
            foreach (TrackedWork item in missing)
            {
                string workId = item.Id;
                _ = Task.Run(async () =>
                {
                    try
                    {
                        TrackedWorkSnapshot? snapshot = await client.Conversations.GetWorkSnapshotAsync(conversationId, workId).ConfigureAwait(false);
                        Context.Dispatcher.Post(() =>
                        {
                            if (snapshot != null && Conversation.ConversationId == conversationId)
                            {
                                Conversation.ApplySnapshot(workId, snapshot);
                                FetchWorkRows(conversationId, workId);
                            }
                        });
                    }
                    catch (ArmadaApiException)
                    {
                        // The card shows its loading state until an conversation.work event arrives.
                    }
                });
            }
        }

        private void LoadCaptains()
        {
            ArmadaClient client = Context.Client;
            _ = Task.Run(async () =>
            {
                List<Captain> list;
                try
                {
                    ArmadaPageQuery q = new ArmadaPageQuery();
                    q.MaxResults = 200;
                    EnumerationResult<Captain>? result = await ArmadaPaging.ReadWholeAsync(q, client.Captains.ListAsync).ConfigureAwait(false);
                    list = result?.Objects ?? new List<Captain>();
                }
                catch (ArmadaApiException)
                {
                    list = new List<Captain>();
                }

                Context.Dispatcher.Post(() =>
                {
                    Captains = list;
                    string current = DraftCaptainId;
                    DraftCaptainId = current.Length > 0 && list.Any(c => c.Id == current) ? current : StartingCaptain(list)?.Id ?? "";
                    EnsureTools();
                });
            });
        }

        // A message that was not sent goes back in the message box, unless the person has typed something new.
        private void GiveBack(string? conversationId, string text)
        {
            if (Conversation.ConversationId != conversationId || ComposerDraft.Trim().Length > 0) return;
            ComposerDraft = text;
            DraftChanged?.Invoke(this, text);
        }

        // A captain that was made after the list was read (the setup wizard, another client) would show as its id.
        private void LoadUnknownCaptain(Conversation thread)
        {
            if (!String.IsNullOrEmpty(thread.CaptainId) && Captains.Count > 0 && CaptainName(thread.CaptainId) == null && _UnknownCaptainId != thread.CaptainId)
            {
                _UnknownCaptainId = thread.CaptainId;
                LoadCaptains();
            }
        }

        // A new conversation starts with a captain that can act for an executive, an idle one first and a quarantined one last, when the person has chosen none.
        private static Captain? StartingCaptain(List<Captain> captains)
        {
            List<Captain> hosts = captains.Where(c => c.Active && SetupFirstAnswer.CanHost(c)).ToList();
            return hosts.FirstOrDefault(c => c.State == CaptainStateEnum.Idle) ?? hosts.FirstOrDefault(c => c.State != CaptainStateEnum.Quarantined) ?? hosts.FirstOrDefault() ?? captains.FirstOrDefault();
        }

        private void LoadQuickActions()
        {
            ArmadaClient client = Context.Client;
            _ = Task.Run(async () =>
            {
                List<ConversationAction> merged;
                try
                {
                    merged = AskQuickActions.Merge(await client.Conversations.ListActionsAsync().ConfigureAwait(false));
                }
                catch (ArmadaApiException)
                {
                    merged = AskQuickActions.Defaults();
                }

                Context.Dispatcher.Post(() => QuickActions = merged);
            });
        }

        private async Task<string> CreateConversationAsync(ArmadaClient client, string draftCaptain, ConversationFolder? draftFolder)
        {
            ConversationCreateRequest req = new ConversationCreateRequest();
            req.CaptainId = String.IsNullOrEmpty(draftCaptain) ? null : draftCaptain;
            req.EmployeeId = draftFolder?.EmployeeId ?? Executives.ActiveId;
            req.FolderId = draftFolder?.Id;
            Conversation? created = await client.Conversations.CreateAsync(req).ConfigureAwait(false);
            if (created == null) throw new ArmadaApiException("The server returned no conversation.", 500, null, null, null, "POST", "/api/v1/conversations", null, null);
            await OnUiAsync(() =>
            {
                // The new conversation's draft (typed while it was being created) carries over to the saved thread.
                string carried = Conversation.ConversationId == null ? ComposerDraft : "";
                _DraftFolderId = null;
                _Drafts.Remove("");
                _Drafts[created.Id] = carried;
                Conversation.Reset(created.Id);
                Conversation.ApplyThread(created);
                LoadUnknownCaptain(created);
                FoldThread(created, created.Id);
                Context.Prefs.Current.LastAskThreadId = created.Id;
                ThreadCreated?.Invoke(this, created.Id);
                if (Viewing) Context.Router.Navigate(TabLinks.Conversation(created.Id), true);
            }).ConfigureAwait(false);
            return created.Id;
        }

        private void AddOptimistic(string conversationId, string localId, string text)
        {
            if (Conversation.ConversationId != conversationId) return;
            int maxSeq = Conversation.Messages.Count == 0 ? 0 : Conversation.Messages.Max(m => m.Sequence);
            ConversationMessage optimistic = new ConversationMessage();
            optimistic.Id = localId;
            optimistic.IsLocal = true;
            optimistic.ConversationId = conversationId;
            optimistic.Sequence = maxSeq + 1;
            optimistic.Role = ConversationMessageRoleEnum.User;
            optimistic.Kind = ConversationMessageKindEnum.Text;
            optimistic.ContentText = text;
            optimistic.CreatedUtc = Context.Clock.UtcNow;
            Conversation.OptimisticUser(optimistic);
        }

        private static Conversation Patched(Conversation target, ConversationUpdateRequest patch)
        {
            if (patch.Title != null) target.Title = patch.Title;
            if (patch.CaptainIdSpecified || patch.CaptainId != null) target.CaptainId = patch.CaptainId;
            if (patch.Pinned.HasValue) target.Pinned = patch.Pinned.Value;
            if (patch.Archived.HasValue) target.Archived = patch.Archived.Value;
            return target;
        }

        private Task OnUiAsync(Action action)
        {
            TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            Context.Dispatcher.Post(() =>
            {
                try
                {
                    action();
                    tcs.TrySetResult(true);
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
            });
            return tcs.Task;
        }

        private void ReleaseProposal(string proposalId)
        {
            if (_BusyProposals.Remove(proposalId)) BusyProposalsVersion++;
        }

        private string? ShownBasis(string conversationId, string proposalId)
        {
            if (Conversation.ConversationId == conversationId && Conversation.Proposals.TryGetValue(proposalId, out Proposal? shown)) return shown.ArgumentsBasis;
            return Context.Approvals.Find(ApprovalKindEnum.Proposal, proposalId)?.ArgumentsBasis;
        }

        private void Fail(string message, ArmadaApiException ex)
        {
            Context.ShowError(message, ex);
        }

        #endregion
    }
}
