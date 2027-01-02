namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Runtime.CompilerServices;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Storage;
    using SyslogLogging;

    /// <summary>
    /// Tracks the set of live Harbor links and applies the runtime state they report. Handshakes register
    /// or refresh a Harbor and are acknowledged with the advertised MCP base URL; heartbeats advance
    /// liveness and the per-Harbor live-job set; disconnects mark the Harbor offline. A Harbor's jobs survive a link drop:
    /// on reconnect the handshake lists the jobs still running, the acknowledgement names the jobs the Admiral still owns
    /// (the Harbor stops the rest), and the Harbor replays the job messages it could not deliver, which are deduplicated
    /// by their outbox sequence. A job the Harbor no longer lists (in its handshake or a heartbeat) and whose exit does
    /// not arrive within <see cref="VanishedJobGrace"/> is reported to its listener as failed, so its mission is recovered
    /// at once. A launch is sent only after its job row is stored, and an exit is acknowledged (in the answer to a
    /// heartbeat, or with <see cref="HarborJobAck"/> when the Harbor's heartbeats are off) only after its end is stored:
    /// on a link that acknowledges job messages a refused write ends the link and the Harbor sends the exit again, on any other
    /// link the exit is kept here and written again by the sweep. A periodic sweep (<see cref="SweepAsync"/>) also drops
    /// links that have gone silent for about three heartbeat intervals. The manager is deliberately independent of the web-server transport, so the WebSocket handler
    /// simply feeds it typed messages and supplies a send channel.
    /// </summary>
    public class HarborConnectionManager
    {
        #region Public-Members

        /// <summary>
        /// Snapshot of the identifiers of Harbors with a live link.
        /// </summary>
        public IReadOnlyCollection<string> ConnectedHarborIds => new List<string>(_Connections.Keys);

        /// <summary>
        /// Recorder for the Harbor metrics (job lifecycle, link transitions, heartbeat round trips), or null to record
        /// nothing.
        /// </summary>
        public HarborMetricsRecorder? Metrics { get; set; } = null;

        /// <summary>
        /// UTC clock for link liveness and the vanished-job grace; defaults to <see cref="DateTime.UtcNow"/>.
        /// </summary>
        public Func<DateTime> Clock
        {
            get => _Clock;
            set => _Clock = value ?? throw new ArgumentNullException(nameof(Clock));
        }

        /// <summary>
        /// How often the manager runs <see cref="SweepAsync"/> on its own while any Harbor is linked or a vanished job is
        /// pending. <see cref="TimeSpan.Zero"/> (or less) turns the automatic sweep off; the caller then runs
        /// <see cref="SweepAsync"/> itself. Defaults to 5 seconds.
        /// </summary>
        public TimeSpan SweepInterval { get; set; } = TimeSpan.FromSeconds(5);

        /// <summary>
        /// Lower bound of the time a link may stay silent before the sweep treats it as dead; the timeout is otherwise
        /// three of the Harbor's heartbeat intervals. Minimum 1 second; defaults to 45 seconds.
        /// </summary>
        public TimeSpan MinimumStaleLinkTimeout
        {
            get => _MinimumStaleLinkTimeout;
            set => _MinimumStaleLinkTimeout = value < TimeSpan.FromSeconds(1) ? TimeSpan.FromSeconds(1) : value;
        }

        /// <summary>
        /// How long after a Harbor stops listing a started job (in its handshake or a heartbeat) the manager waits for the
        /// job's exit (which the Harbor may still be replaying from its outbox) before it reports the job to its listener as
        /// failed. Each message of the job starts the wait again. Minimum zero; defaults to 20 seconds.
        /// </summary>
        public TimeSpan VanishedJobGrace
        {
            get => _VanishedJobGrace;
            set => _VanishedJobGrace = value < TimeSpan.Zero ? TimeSpan.Zero : value;
        }

        /// <summary>Startup grace for a restored job to reconnect before normal stall recovery resumes.</summary>
        public TimeSpan RestoredJobReconnectGrace { get; set; } = TimeSpan.FromSeconds(45);

        /// <summary>
        /// How long the stop of a mission's job waits for the Harbor to confirm the exit. Longer than the 10 seconds a Harbor has
        /// for the stop. Positive; default 20 seconds.
        /// </summary>
        public TimeSpan StopConfirmTimeout
        {
            get { return _StopConfirmTimeout; }
            set { _StopConfirmTimeout = value > TimeSpan.Zero ? value : throw new ArgumentOutOfRangeException(nameof(StopConfirmTimeout)); }
        }

        #endregion

        /// <summary>Admin inventory sink for reports bound to an authenticated Harbor link.</summary>
        public Action<string, StorageHostReport>? StorageReportReceived { get; set; }

        /// <summary>
        /// Which running jobs a freeze holds, told to each Harbor with its heartbeats, or null to say nothing.
        /// </summary>
        public HarborHeldJobs? HeldJobs { get; set; } = null;

        #region Private-Members

        private const int _CancelSendTimeoutMs = 5000;
        private readonly string _Header = "[HarborConnectionManager] ";
        private readonly HarborService _Harbors;
        private readonly LoggingModule _Logging;
        private readonly string? _AdvertisedMcpBaseUrl;
        private readonly ConcurrentDictionary<string, HarborConnection> _Connections = new ConcurrentDictionary<string, HarborConnection>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, TaskCompletionSource<HarborGitResult>> _PendingGit = new ConcurrentDictionary<string, TaskCompletionSource<HarborGitResult>>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, TaskCompletionSource<HarborDeferredLaunchAck>> _PendingDeferredLaunch = new ConcurrentDictionary<string, TaskCompletionSource<HarborDeferredLaunchAck>>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, TaskCompletionSource<HarborDockResult>> _PendingDock = new ConcurrentDictionary<string, TaskCompletionSource<HarborDockResult>>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, TaskCompletionSource<HarborFileResult>> _PendingFile = new ConcurrentDictionary<string, TaskCompletionSource<HarborFileResult>>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, TaskCompletionSource<HarborRuntimeLoginSetSecretResult>> _PendingLoginSecret = new ConcurrentDictionary<string, TaskCompletionSource<HarborRuntimeLoginSetSecretResult>>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, TaskCompletionSource<HarborRuntimeLoginCleanupResult>> _PendingLoginCleanup = new ConcurrentDictionary<string, TaskCompletionSource<HarborRuntimeLoginCleanupResult>>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, TaskCompletionSource<HarborRuntimeLoginReply>> _PendingRuntimeLogin = new ConcurrentDictionary<string, TaskCompletionSource<HarborRuntimeLoginReply>>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, TaskCompletionSource<HarborRegistryProbeResult>> _PendingRegistryProbe = new ConcurrentDictionary<string, TaskCompletionSource<HarborRegistryProbeResult>>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, TaskCompletionSource<HarborCommitCheckResult>> _PendingCommitCheck = new ConcurrentDictionary<string, TaskCompletionSource<HarborCommitCheckResult>>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, TaskCompletionSource<HarborReleaseResult>> _PendingRelease = new ConcurrentDictionary<string, TaskCompletionSource<HarborReleaseResult>>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, string> _PendingOwners = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, IHarborJobListener> _JobListeners = new ConcurrentDictionary<string, IHarborJobListener>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<int, HarborJobHandle> _JobsByProcessId = new ConcurrentDictionary<int, HarborJobHandle>();
        private readonly ConcurrentDictionary<string, string> _JobOwners = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, byte> _StartedJobs = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, DateTime> _RestoredSince = new ConcurrentDictionary<string, DateTime>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, DateTime> _VanishedSince = new ConcurrentDictionary<string, DateTime>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, HarborUnstoredExit> _UnstoredExits = new ConcurrentDictionary<string, HarborUnstoredExit>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, string> _UnconfirmedLinks = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, HarborJobSequenceState> _JobSequences = new ConcurrentDictionary<string, HarborJobSequenceState>(StringComparer.Ordinal);
        // Every accepted link for as long as its transport lives, also after a newer one replaced it.
        private readonly ConditionalWeakTable<HarborSendDelegate, HarborConnection> _Links = new ConditionalWeakTable<HarborSendDelegate, HarborConnection>();
        private readonly ConcurrentDictionary<string, DateTime> _UnlinkedUtc = new ConcurrentDictionary<string, DateTime>(StringComparer.Ordinal);
        private TaskCompletionSource<bool> _NextLink = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        private Func<DateTime> _Clock = () => DateTime.UtcNow;
        private TimeSpan _MinimumStaleLinkTimeout = TimeSpan.FromSeconds(45);
        private TimeSpan _VanishedJobGrace = TimeSpan.FromSeconds(20);
        private int _SweepRunning = 0;
        private int _NextProcessHandle = 1000000000;
        private readonly Dictionary<string, HarborPendingStop> _PendingStops = new Dictionary<string, HarborPendingStop>(StringComparer.Ordinal);
        private readonly object _StopLock = new object();
        private const int _StopGraceMs = 10000;
        private TimeSpan _StopConfirmTimeout = TimeSpan.FromSeconds(20);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="harbors">Harbor service.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="advertisedMcpBaseUrl">MCP base URL advertised to Harbors so launched captains can
        /// reach the Admiral, or null to omit it.</param>
        public HarborConnectionManager(HarborService harbors, LoggingModule logging, string? advertisedMcpBaseUrl)
        {
            _Harbors = harbors ?? throw new ArgumentNullException(nameof(harbors));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _AdvertisedMcpBaseUrl = advertisedMcpBaseUrl;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register or refresh a Harbor from its handshake and return the acknowledgement to send back. The
        /// tenant and user are resolved from the Harbor's credential by the transport and passed in.
        /// </summary>
        /// <param name="handshake">Handshake message.</param>
        /// <param name="tenantId">Owning tenant identifier.</param>
        /// <param name="userId">Owning user identifier.</param>
        /// <param name="send">Channel used to send messages to the Harbor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <param name="closeLink">Closes the transport behind the link, used when the sweep finds the link dead; null when
        /// the transport cannot be closed from here.</param>
        /// <returns>The acknowledgement to send to the Harbor; not accepted, with the reason, when the Harbor speaks another
        /// protocol major, is registered to another identity, or is past a limit. Besides acceptance it names the jobs the Admiral still owns on
        /// the Harbor and the last job message received from it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when required arguments are missing.</exception>
        /// <exception cref="ArgumentException">Thrown when the handshake has no Harbor id or name.</exception>
        public async Task<HarborHandshakeAck> OnHandshakeAsync(
            HarborHandshake handshake,
            string? tenantId,
            string? userId,
            HarborSendDelegate send,
            CancellationToken token = default,
            Action? closeLink = null)
        {
            if (handshake == null) throw new ArgumentNullException(nameof(handshake));
            if (send == null) throw new ArgumentNullException(nameof(send));
            if (String.IsNullOrWhiteSpace(handshake.HarborId)) throw new ArgumentException("Handshake is missing a harbor id.");
            if (String.IsNullOrWhiteSpace(handshake.Name)) throw new ArgumentException("Handshake is missing a harbor name.");

            // Another protocol major is refused before anything is stored: the two ends would misread each other's messages.
            string? versionRefusal = HarborProtocolVersion.RefuseHarbor(handshake.ProtocolVersion);
            if (versionRefusal != null)
            {
                _Logging.Warn(_Header + "refused harbor " + handshake.HarborId + " (" + handshake.Name + "): " + versionRefusal);
                return new HarborHandshakeAck
                {
                    CorrelationId = handshake.CorrelationId,
                    ProtocolVersion = HarborProtocol.Version,
                    Accepted = false,
                    Reason = versionRefusal
                };
            }

            // Register (or re-link) first: a Harbor id registered to another identity is refused before the live
            // connection is replaced, so another credential cannot take over the link.
            Harbor registered;
            try
            {
                registered = await _Harbors.UpsertFromHandshakeAsync(
                    handshake.HarborId,
                    tenantId,
                    userId,
                    handshake.Name,
                    handshake.ProtocolVersion,
                    handshake.OsPlatform,
                    handshake.Architecture,
                    handshake.MaxConcurrentJobs,
                    handshake.Capabilities,
                    token).ConfigureAwait(false);
            }
            catch (UnauthorizedAccessException ex)
            {
                _Logging.Warn(_Header + "refused harbor " + handshake.HarborId + ": " + ex.Message);
                return new HarborHandshakeAck
                {
                    CorrelationId = handshake.CorrelationId,
                    ProtocolVersion = HarborProtocol.Version,
                    Accepted = false,
                    Reason = String.IsNullOrEmpty(userId)
                        ? "This Harbor belongs to an account. Choose Pair This Harbor in Settings > General."
                        : "Harbor ID is registered to a different identity."
                };
            }
            catch (TenantLimitExceededException ex)
            {
                // 2.0.0: a new Harbor past the tenant's MaxHarbors is refused with a reason the Harbor window, its tray menu
                // and its Status page show.
                _Logging.Warn(_Header + "refused harbor " + handshake.HarborId + ": " + ex.Message);
                return new HarborHandshakeAck
                {
                    CorrelationId = handshake.CorrelationId,
                    ProtocolVersion = HarborProtocol.Version,
                    Accepted = false,
                    Reason = ex.Message
                };
            }
            catch (CollectionLimitExceededException ex)
            {
                // Reject, never truncate: the Harbor must advertise a bounded capability list.
                _Logging.Warn(_Header + "refused harbor " + handshake.HarborId + ": " + ex.Message);
                return new HarborHandshakeAck
                {
                    CorrelationId = handshake.CorrelationId,
                    ProtocolVersion = HarborProtocol.Version,
                    Accepted = false,
                    Reason = ex.Message
                };
            }

            DateTime now = _Clock();
            HarborConnection connection = new HarborConnection(handshake.HarborId, registered.TenantId, registered.UserId, send);
            connection.SetLiveJobs(handshake.LiveJobIds);
            connection.HostsDocks = HasAvailableCapability(handshake.Capabilities, HarborProtocol.DockCapability);
            connection.HostsCheckouts = connection.HostsDocks && HasAvailableCapability(handshake.Capabilities, HarborProtocol.CheckoutCapability);
            connection.OpensTerminals = connection.HostsCheckouts && HasAvailableCapability(handshake.Capabilities, HarborProtocol.OpenTerminalCapability);
            connection.HostsUsageProbes = HasAvailableCapability(handshake.Capabilities, HarborProtocol.UsageProbeCapability);
            connection.DiscoversContext = HasAvailableCapability(handshake.Capabilities, HarborCapabilityFlags.ContextDiscovery);
            connection.PromptRuntimes = ReadPromptRuntimes(handshake.Capabilities);
            connection.Capabilities = handshake.Capabilities != null ? new List<HarborCapability>(handshake.Capabilities) : new List<HarborCapability>();
            connection.Name = handshake.Name;
            connection.Host = handshake.Host;
            connection.HeartbeatIntervalMs = handshake.HeartbeatIntervalMs;
            bool jobAcks = !String.IsNullOrWhiteSpace(handshake.JobOutboxEpoch) && HasAvailableCapability(handshake.Capabilities, HarborCapabilityFlags.JobAck);
            connection.SendsJobAcks = jobAcks && !(handshake.HeartbeatIntervalMs > 0);
            connection.LastSeenUtc = now;
            connection.LinkedUtc = now;
            connection.CloseLink = closeLink;

            // Requests sent over the link this handshake replaces can never be answered (the Harbor does not replay RPC
            // replies, and the old link's own disconnect is ignored once it is no longer current): fail them now so their
            // callers retry or report at once instead of waiting out their full timeout.
            if (_Connections.ContainsKey(handshake.HarborId))
            {
                int superseded = FailPendingRequests(handshake.HarborId);
                if (superseded > 0) _Logging.Info(_Header + "failed " + superseded + " pending request(s) of Harbor " + handshake.HarborId + " whose link was replaced");
            }

            long? lastJobSequence = null;
            if (!String.IsNullOrWhiteSpace(handshake.JobOutboxEpoch))
            {
                // A new epoch is a new Harbor process, whose outbox counts from 1 again. It gets a state of its own, so a message of
                // the earlier process that is still being handled cannot count in it.
                connection.JobSequences = _JobSequences.AddOrUpdate(
                    handshake.HarborId,
                    _ => new HarborJobSequenceState { Epoch = handshake.JobOutboxEpoch },
                    (_, state) => String.Equals(state.Epoch, handshake.JobOutboxEpoch, StringComparison.Ordinal) ? state : new HarborJobSequenceState { Epoch = handshake.JobOutboxEpoch });
                lastJobSequence = LastJobSequence(connection.JobSequences);
            }
            else
            {
                _JobSequences.TryRemove(handshake.HarborId, out HarborJobSequenceState? _);
            }

            // The Harbor keeps a sent exit only when heartbeat answers or jobAck confirm it. Without them the Admiral has the only copy.
            string? unconfirmed = lastJobSequence == null ? "the Harbor does not number its job messages (an older version)"
                : handshake.HeartbeatIntervalMs == 0 && !jobAcks ? "the Harbor's heartbeats are off" : null;
            connection.UnconfirmedReason = unconfirmed;

            _Links.AddOrUpdate(send, connection);
            _Connections[handshake.HarborId] = connection;

            // A job marked missing on the earlier link starts its grace again: the new link replays the outbox (which
            // may carry the job's exit) before its first heartbeat says what still runs.
            foreach (KeyValuePair<string, string> owner in _JobOwners)
            {
                if (String.Equals(owner.Value, handshake.HarborId, StringComparison.Ordinal))
                    _VanishedSince.TryRemove(owner.Key, out DateTime _);
            }

            List<string> missingCapabilities = HarborCapabilityFlags.Missing(handshake.Capabilities);

            if (unconfirmed == null)
            {
                _UnconfirmedLinks.TryRemove(handshake.HarborId, out string? _);
            }
            else
            {
                _UnconfirmedLinks[handshake.HarborId] = unconfirmed;
                _Logging.Warn(_Header + "the link of harbor " + handshake.HarborId + " does not confirm results: " + unconfirmed
                    + "; a result that cannot be stored is lost when the Admiral restarts before it is");
            }

            // Jobs started over an earlier link that the Harbor no longer runs ended while the link was down; their exit
            // may still arrive from the Harbor's outbox, so they are settled after the grace (see SweepAsync).
            if (handshake.LiveJobIds != null) TrackReportedJobs(handshake.HarborId, handshake.LiveJobIds, now);
            List<string> owned = OwnedJobIds(handshake.HarborId);

            _Logging.Info(_Header + "harbor " + handshake.HarborId + " linked (" + handshake.Name + ")"
                + (handshake.LiveJobIds != null ? "; running " + handshake.LiveJobIds.Count + " job(s), " + owned.Count + " owned by this Admiral" : ""));
            if (Metrics != null) await Metrics.OnLinkConnectedAsync(handshake.HarborId, token).ConfigureAwait(false);
            EnsureSweepLoop();
            Interlocked.Exchange(ref _NextLink, new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously)).TrySetResult(true);
            NotifyLinked(handshake.HarborId);
            return new HarborHandshakeAck
            {
                CorrelationId = handshake.CorrelationId,
                ProtocolVersion = HarborProtocol.Version,
                Accepted = true,
                McpBaseUrl = _AdvertisedMcpBaseUrl,
                OwnedJobIds = owned,
                LastJobSequence = lastJobSequence,
                JobAcks = jobAcks ? true : null,
                MissingCapabilities = missingCapabilities.Count > 0 ? missingCapabilities : null
            };
        }

        /// <summary>
        /// The jobs this Admiral still tracks on a Harbor: launched there and waiting on their lifecycle (not exited, failed,
        /// stopped, or given up on).
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <returns>Job identifiers.</returns>
        public List<string> OwnedJobIds(string harborId)
        {
            List<string> owned = new List<string>();
            if (String.IsNullOrWhiteSpace(harborId)) return owned;
            foreach (KeyValuePair<string, string> owner in _JobOwners)
            {
                if (String.Equals(owner.Value, harborId, StringComparison.Ordinal) && _JobListeners.ContainsKey(owner.Key)) owned.Add(owner.Key);
            }

            return owned;
        }

        /// <summary>
        /// Periodic upkeep, run on its own every <see cref="SweepInterval"/> while a Harbor is linked (and callable
        /// directly). A link not heard from for longer than its stale timeout (three heartbeat intervals, at least
        /// <see cref="MinimumStaleLinkTimeout"/>; links without heartbeats are never judged) is treated as closed: it is
        /// removed, its transport is closed, and waiting requests fail. A started job its Harbor stopped listing more than
        /// <see cref="VanishedJobGrace"/> ago, and whose exit never arrived, is reported to its listener as failed. An exit that
        /// could not be stored and that the Harbor will not send again is written again, and then reported to its listener.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of links dropped plus jobs reported and kept exits stored.</returns>
        public async Task<int> SweepAsync(CancellationToken token = default)
        {
            DateTime now = _Clock();
            int acted = 0;

            foreach (KeyValuePair<string, HarborConnection> pair in _Connections)
            {
                TimeSpan? staleAfter = pair.Value.StaleAfter(_MinimumStaleLinkTimeout);
                if (!staleAfter.HasValue || now - pair.Value.LastSeenUtc <= staleAfter.Value) continue;
                _Logging.Warn(_Header + "harbor " + pair.Key + " not heard from for " + (int)(now - pair.Value.LastSeenUtc).TotalSeconds
                    + "s (timeout " + (int)staleAfter.Value.TotalSeconds + "s); treating its link as closed");
                if (await DropLinkAsync(pair.Key, pair.Value, token).ConfigureAwait(false)) acted++;
            }

            acted += await ReportVanishedJobsAsync(now, token).ConfigureAwait(false);
            acted += await StoreKeptExitsAsync(token).ConfigureAwait(false);
            return acted;
        }

        /// <summary>
        /// Apply an inbound message from a linked Harbor. Heartbeats advance liveness and the live-job set;
        /// errors are logged. Job lifecycle events (started/output/exited/gitResult) are routed to pending
        /// job handlers once the remote executor is attached; until then they are recorded and ignored.
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <param name="message">Inbound message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <param name="link">Send delegate of the link the message arrived on, as given to the handshake, so that its sequence
        /// counts in the outbox that link named, and an exit that cannot be stored is judged by whether that link confirms
        /// results and its Harbor process still runs, even when a restarted Harbor has linked since. Null takes the latest link.</param>
        public async Task OnMessageAsync(string harborId, HarborMessage message, CancellationToken token = default, HarborSendDelegate? link = null)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            if (message == null) throw new ArgumentNullException(nameof(message));

            // Settled before anything is awaited: a Harbor that restarts meanwhile has another outbox, and its link may confirm
            // results when this one does not.
            HarborJobSequenceState? sequences;
            string? unconfirmed;
            if (link != null && _Links.TryGetValue(link, out HarborConnection? origin))
            {
                sequences = origin.JobSequences;
                unconfirmed = origin.UnconfirmedReason;
            }
            else
            {
                _JobSequences.TryGetValue(harborId, out sequences);
                _UnconfirmedLinks.TryGetValue(harborId, out unconfirmed);
            }

            // Any message shows the link is alive.
            if (_Connections.TryGetValue(harborId, out HarborConnection? seen)) seen!.LastSeenUtc = _Clock();

            // A job identifier is not authority. Check the authenticated sender before lifecycle callbacks or
            // durable metrics, including replayed exits that arrive before their runtime is restored in memory.
            string? referencedJob = message switch
            {
                HarborStarted startedEvent => startedEvent.JobId,
                HarborOutput outputEvent => outputEvent.JobId,
                HarborActivity activityEvent => activityEvent.JobId,
                HarborExited exitedEvent => exitedEvent.JobId,
                HarborError errorEvent => errorEvent.JobId,
                _ => null
            };
            if (referencedJob != null)
            {
                bool ownsJob;
                try
                {
                    ownsJob = !String.IsNullOrWhiteSpace(referencedJob)
                        && (_JobOwners.TryGetValue(referencedJob, out string? owner)
                            ? String.Equals(owner, harborId, StringComparison.Ordinal)
                            : Metrics != null && await Metrics.JobRecords.IsOwnedByHarborAsync(harborId, referencedJob, token).ConfigureAwait(false));
                }
                catch (Exception e) when (message is HarborExited && UnconfirmedExitReason(harborId, message, sequences, unconfirmed) is string why)
                {
                    KeepExit(harborId, (HarborExited)message, false, why, e);
                    return;
                }

                if (!ownsJob)
                {
                    // Deliberately discarded obsolete/unauthorized frames may drain from this sender's outbox.
                    // A failed ownership lookup throws before acknowledgement, so a valid exit is not lost on a DB fault.
                    await AcceptJobMessageAsync(harborId, sequences, message, token).ConfigureAwait(false);
                    _Logging.Warn(_Header + "ignored " + message.GetType().Name + " from Harbor " + harborId + " because it does not own the referenced job");
                    return;
                }
            }

            // A job that the Harbor no longer lists is still reporting: its exit comes after the output that is replayed
            // now, so the wait for it starts again.
            if (referencedJob != null && _VanishedSince.TryGetValue(referencedJob, out DateTime since))
                _VanishedSince.TryUpdate(referencedJob, _Clock(), since);

            // Pending host operations are authorized by the requested Harbor, not by knowing a correlation ID.
            string? referencedRequest = message switch
            {
                HarborGitResult gitReply => gitReply.RequestId ?? String.Empty,
                HarborDockResult dockReply => dockReply.RequestId ?? String.Empty,
                HarborFileResult fileReply => fileReply.RequestId ?? String.Empty,
                HarborRuntimeLoginSetSecretResult secretReply => secretReply.RequestId ?? String.Empty,
                HarborRuntimeLoginCleanupResult cleanupReply => cleanupReply.RequestId ?? String.Empty,
                HarborRuntimeLoginReply loginReply => loginReply.RequestId ?? String.Empty,
                HarborRegistryProbeResult probeReply => probeReply.RequestId ?? String.Empty,
                HarborCommitCheckResult commitReply => commitReply.RequestId ?? String.Empty,
                HarborReleaseResult releaseReply => releaseReply.RequestId ?? String.Empty,
                HarborDeferredLaunchAck deferredReply => deferredReply.RequestId ?? String.Empty,
                _ => null
            };
            if (referencedRequest != null && (!_PendingOwners.TryGetValue(referencedRequest, out string? requestedHarbor)
                || !String.Equals(requestedHarbor, harborId, StringComparison.Ordinal)))
            {
                await AcceptJobMessageAsync(harborId, sequences, message, token).ConfigureAwait(false);
                _Logging.Warn(_Header + "ignored " + message.GetType().Name + " from Harbor " + harborId + " because it does not own the pending request");
                return;
            }

            // A job message the Harbor replays after a reconnect may have arrived over the earlier link already.
            if (message.OutboxSequence.HasValue && IsReplayedJobSequence(sequences, message.OutboxSequence.Value))
            {
                _Logging.Debug(_Header + "harbor " + harborId + " replayed job message " + message.OutboxSequence.Value + " already received; dropped");
                await ConfirmJobMessagesAsync(harborId, sequences, token).ConfigureAwait(false);
                return;
            }

            // The sequence is acknowledged (through the next heartbeat's LastJobSequence, or a jobAck) only after its handler finished.
            // A handler that throws leaves it unacknowledged and ends the link, so the Harbor replays it on reconnect
            // instead of dropping it from its outbox: an exit is never lost to a database fault.
            if (message is HarborExited exited)
            {
                if (!await ApplyExitAsync(harborId, exited, sequences, unconfirmed, token).ConfigureAwait(false)) return;
            }
            else
            {
                await ApplyMessageAsync(harborId, message, token).ConfigureAwait(false);
            }

            await AcceptJobMessageAsync(harborId, sequences, message, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Send a git/gh request to a connected Harbor and await its result. Returns null when the Harbor
        /// does not reply within the timeout, and then tells it to stop the command.
        /// </summary>
        /// <param name="harborId">Target Harbor identifier.</param>
        /// <param name="request">Git request (its RequestId correlates the reply).</param>
        /// <param name="timeoutMs">Timeout in milliseconds; values below 1 mean wait indefinitely.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The git result, or null on timeout.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the Harbor is not connected, or its link closes before it
        /// replies (the request fails at once instead of waiting out the timeout).</exception>
        /// <exception cref="OperationCanceledException">Thrown when the token is cancelled; the Harbor is told to stop the command.</exception>
        public async Task<HarborGitResult?> SendGitAsync(string harborId, HarborGitRequest request, int timeoutMs, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (String.IsNullOrWhiteSpace(request.RequestId)) throw new ArgumentException("Git request is missing a request id.");
            if (!_Connections.TryGetValue(harborId, out HarborConnection? connection))
                throw new InvalidOperationException("Harbor " + harborId + " is not connected.");

            bool answered = false;
            try
            {
                HarborGitResult? result = await SendAndWaitAsync(harborId, connection!, request, request.RequestId, _PendingGit, timeoutMs, token).ConfigureAwait(false);
                answered = result != null;
                return result;
            }
            catch (InvalidOperationException)
            {
                // The link is gone, and the Harbor stopped the command with it.
                answered = true;
                throw;
            }
            finally
            {
                if (!answered) _ = CancelCommandAsync(harborId, connection!, request.RequestId);
            }
        }

        /// <summary>
        /// Send a usage probe request to a connected Harbor and await its reply, with request-specific
        /// cancellation: when <paramref name="token"/> is cancelled while the probe is outstanding, the Harbor
        /// is sent a cancel message naming this request only (<see cref="HarborGitRequest.CancelsRequestId"/>),
        /// so it stops that probe's process tree while unrelated concurrent requests keep running, and this
        /// method keeps waiting up to <paramref name="cancelConfirmMs"/> for the cancelled probe's own reply,
        /// which confirms the remote execution ended. Returns the reply (after a cancellation, the Harbor's
        /// confirmation, normally ProbeCancelled), or null when the round-trip deadline passed or the
        /// cancellation was not confirmed in time; the caller tells them apart by its token.
        /// </summary>
        /// <param name="harborId">Target Harbor identifier.</param>
        /// <param name="request">Usage probe request (its RequestId correlates the reply).</param>
        /// <param name="timeoutMs">Round-trip deadline in milliseconds; values below 1 mean wait indefinitely.</param>
        /// <param name="cancelConfirmMs">How long to wait for the Harbor to confirm a cancellation, in milliseconds.</param>
        /// <param name="token">Cancellation token; cancelling it cancels the probe on the Harbor.</param>
        /// <returns>The probe reply, or null on timeout or an unconfirmed cancellation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the Harbor id or request is missing.</exception>
        /// <exception cref="ArgumentException">Thrown when the request has no request id.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the Harbor is not connected, or its link closes before it
        /// replies.</exception>
        public async Task<HarborGitResult?> SendUsageProbeAsync(string harborId, HarborGitRequest request, int timeoutMs, int cancelConfirmMs, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (String.IsNullOrWhiteSpace(request.RequestId)) throw new ArgumentException("Usage probe request is missing a request id.");
            if (!_Connections.TryGetValue(harborId, out HarborConnection? connection))
                throw new InvalidOperationException("Harbor " + harborId + " is not connected.");

            TaskCompletionSource<HarborGitResult> completion = new TaskCompletionSource<HarborGitResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            _PendingGit[request.RequestId] = completion;
            _PendingOwners[request.RequestId] = harborId;

            try
            {
                try
                {
                    // The probe request is written in full (never abandoned half-written): a cancellation that
                    // arrives during the send is handled below as a cancellation of a delivered probe.
                    await connection!.SendAsync(request, CancellationToken.None).ConfigureAwait(false);

                    Task delay = Task.Delay(timeoutMs < 1 ? Timeout.Infinite : timeoutMs, token);
                    Task finished = await Task.WhenAny(completion.Task, delay).ConfigureAwait(false);
                    if (finished == completion.Task)
                        return await completion.Task.ConfigureAwait(false);
                    if (!token.IsCancellationRequested)
                        return null;
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                }

                // Cancelled while the Harbor still runs the probe: cancel exactly this request there, then wait
                // (bounded) for the probe's own reply so the caller learns the remote process tree is stopped
                // before it releases any slot the probe held.
                if (completion.Task.IsCompleted) return await completion.Task.ConfigureAwait(false);
                if (!_Connections.TryGetValue(harborId, out HarborConnection? current)) return null;
                HarborGitRequest cancel = new HarborGitRequest
                {
                    RequestId = Guid.NewGuid().ToString("N"),
                    Kind = request.Kind,
                    Label = request.Label,
                    CancelsRequestId = request.RequestId
                };
                using (CancellationTokenSource confirm = new CancellationTokenSource(Math.Max(1, cancelConfirmMs)))
                {
                    try
                    {
                        await current!.SendAsync(cancel, confirm.Token).ConfigureAwait(false);
                        return await completion.Task.WaitAsync(confirm.Token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        _Logging.Warn(_Header + "Harbor " + harborId + " did not confirm cancellation of usage probe " + request.RequestId + " within " + cancelConfirmMs + "ms");
                        return null;
                    }
                }
            }
            finally
            {
                _PendingGit.TryRemove(request.RequestId, out TaskCompletionSource<HarborGitResult>? _);
                _PendingOwners.TryRemove(request.RequestId, out string? _);
            }
        }

        /// <summary>
        /// Send a dock request (resolve a vessel's repository, create or remove a dock) to a connected Harbor and await
        /// its result. Returns null when the Harbor does not reply within the timeout.
        /// </summary>
        /// <param name="harborId">Target Harbor identifier.</param>
        /// <param name="request">Dock request (its RequestId correlates the reply).</param>
        /// <param name="timeoutMs">Timeout in milliseconds; values below 1 mean wait indefinitely.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result, or null on timeout.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the Harbor is not connected, does not create docks, or its
        /// link closes before it replies.</exception>
        public async Task<HarborDockResult?> SendDockAsync(string harborId, HarborDockRequest request, int timeoutMs, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (String.IsNullOrWhiteSpace(request.RequestId)) throw new ArgumentException("Dock request is missing a request id.");
            HarborConnection connection = RequireDockHost(harborId);
            return await SendAndWaitAsync(harborId, connection, request, request.RequestId, _PendingDock, timeoutMs, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Send a file request (stat, read, or write a file in one of the Harbor's docks, or add a git exclude entry) to a
        /// connected Harbor and await its result. Returns null when the Harbor does not reply within the timeout.
        /// </summary>
        /// <param name="harborId">Target Harbor identifier.</param>
        /// <param name="request">File request (its RequestId correlates the reply).</param>
        /// <param name="timeoutMs">Timeout in milliseconds; values below 1 mean wait indefinitely.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result, or null on timeout.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the Harbor is not connected, does not create docks, or its
        /// link closes before it replies.</exception>
        public async Task<HarborFileResult?> SendFileAsync(string harborId, HarborFileRequest request, int timeoutMs, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (String.IsNullOrWhiteSpace(request.RequestId)) throw new ArgumentException("File request is missing a request id.");
            HarborConnection connection = RequireDockHost(harborId);
            return await SendAndWaitAsync(harborId, connection, request, request.RequestId, _PendingFile, timeoutMs, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Send a runtime login's API key to the login's Harbor (<c>runtimeLoginSetSecret</c>, ML-2.18) and await the
        /// result, which carries only the key's preview. The key is never logged. Returns null when the Harbor does not
        /// reply within the timeout.
        /// </summary>
        /// <param name="harborId">The login's Harbor.</param>
        /// <param name="request">The request (its RequestId correlates the reply).</param>
        /// <param name="timeoutMs">Timeout in milliseconds; values below 1 mean wait indefinitely.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result, or null on timeout.</returns>
        /// <exception cref="ArgumentNullException">harborId or request is null.</exception>
        /// <exception cref="ArgumentException">The request has no request id.</exception>
        /// <exception cref="InvalidOperationException">The Harbor is not connected, does not support runtime logins, or its
        /// link closes before it replies.</exception>
        public async Task<HarborRuntimeLoginSetSecretResult?> SendRuntimeLoginSecretAsync(string harborId, HarborRuntimeLoginSetSecretRequest request, int timeoutMs, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (String.IsNullOrWhiteSpace(request.RequestId)) throw new ArgumentException("Runtime login secret request is missing a request id.");
            HarborConnection connection = RequireRuntimeLoginHost(harborId);
            return await SendAndWaitAsync(harborId, connection, request, request.RequestId, _PendingLoginSecret, timeoutMs, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Records what a Harbor says about the secrets it holds (AG-8.33) and gives the list to answer with. Null ignores it.
        /// </summary>
        public Func<string, HarborHeldSecretReport, CancellationToken, Task<HarborHeldSecretList?>>? HeldSecretsReported { get; set; } = null;

        /// <summary>
        /// Tell a Harbor which secrets belong on its computer. Nothing is sent to one that is not connected or cannot hold any; it
        /// gets the list when it next reports.
        /// </summary>
        /// <param name="harborId">The Harbor.</param>
        /// <param name="list">The list.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">harborId or list is null.</exception>
        public async Task SendHeldSecretListAsync(string harborId, HarborHeldSecretList list, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            ArgumentNullException.ThrowIfNull(list);
            if (_Connections.TryGetValue(harborId, out HarborConnection? connection) && HarborCapabilityFlags.Supports(connection.Capabilities, HarborCapabilityFlags.HeldSecrets))
                await connection.SendAsync(list, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Ask a Harbor to remove what a deleted runtime login left on its host outside its directory
        /// (<c>runtimeLoginCleanup</c>: the scoped Keychain item of a Claude Code login) and await the result. Returns null
        /// when the Harbor does not reply within the timeout.
        /// </summary>
        /// <param name="harborId">The login's Harbor.</param>
        /// <param name="request">The request (its RequestId correlates the reply).</param>
        /// <param name="timeoutMs">Timeout in milliseconds; values below 1 mean wait indefinitely.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result, or null on timeout.</returns>
        /// <exception cref="ArgumentNullException">harborId or request is null.</exception>
        /// <exception cref="ArgumentException">The request has no request id.</exception>
        /// <exception cref="InvalidOperationException">The Harbor is not connected, does not support runtime logins, or its
        /// link closes before it replies.</exception>
        public async Task<HarborRuntimeLoginCleanupResult?> SendRuntimeLoginCleanupAsync(string harborId, HarborRuntimeLoginCleanupRequest request, int timeoutMs, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (String.IsNullOrWhiteSpace(request.RequestId)) throw new ArgumentException("Runtime login cleanup request is missing a request id.");
            HarborConnection connection = RequireRuntimeLoginHost(harborId);
            return await SendAndWaitAsync(harborId, connection, request, request.RequestId, _PendingLoginCleanup, timeoutMs, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Send a runtime login request (probe, discover, sign-in or import) to a connected Harbor that advertises
        /// <see cref="HarborCapabilityFlags.RuntimeLogins"/> and await its reply. Returns null when the Harbor does not reply
        /// within the timeout.
        /// </summary>
        /// <param name="harborId">Target Harbor identifier.</param>
        /// <param name="request">Request (its RequestId correlates the reply).</param>
        /// <param name="timeoutMs">Timeout in milliseconds; values below 1 mean wait indefinitely.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The reply, or null on timeout.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null or empty.</exception>
        /// <exception cref="ArgumentException">Thrown when the request has no request id.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the Harbor is not connected, does not support runtime
        /// logins, or its link closes before it replies.</exception>
        public async Task<HarborRuntimeLoginReply?> SendRuntimeLoginAsync(string harborId, HarborRuntimeLoginRequest request, int timeoutMs, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (String.IsNullOrWhiteSpace(request.RequestId)) throw new ArgumentException("Runtime login request is missing a request id.", nameof(request));
            if (!_Connections.TryGetValue(harborId, out HarborConnection? connection) || connection == null)
                throw new InvalidOperationException("Harbor " + harborId + " is not connected.");
            if (!HarborCapabilityFlags.Supports(connection.Capabilities, HarborCapabilityFlags.RuntimeLogins))
                throw new InvalidOperationException("Harbor " + harborId + " does not support runtime logins (capability '" + HarborCapabilityFlags.RuntimeLogins + "'); update it.");
            return await SendAndWaitAsync(harborId, connection, request, request.RequestId, _PendingRuntimeLogin, timeoutMs, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Have a connected Harbor ask a package registry with a key it holds. Returns null when it does not answer in time.
        /// </summary>
        /// <param name="harborId">The Harbor.</param>
        /// <param name="request">The request. It names the key and never carries its value.</param>
        /// <param name="timeoutMs">Timeout in milliseconds; values below 1 mean wait indefinitely.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer, or null on timeout.</returns>
        /// <exception cref="ArgumentNullException">harborId or request is null.</exception>
        /// <exception cref="InvalidOperationException">The Harbor is not connected, cannot do it, or its link closes first.</exception>
        public async Task<HarborRegistryProbeResult?> SendRegistryProbeAsync(string harborId, HarborRegistryProbeRequest request, int timeoutMs, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            ArgumentNullException.ThrowIfNull(request);
            if (!_Connections.TryGetValue(harborId, out HarborConnection? connection) || connection == null)
                throw new InvalidOperationException("Harbor " + harborId + " is not connected.");
            if (!HarborCapabilityFlags.Supports(connection.Capabilities, HarborCapabilityFlags.RegistryProbe))
                throw new InvalidOperationException("Harbor " + harborId + " cannot ask a registry (capability '" + HarborCapabilityFlags.RegistryProbe + "'); update it.");
            return await SendAndWaitAsync(harborId, connection, request, request.RequestId, _PendingRegistryProbe, timeoutMs, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Have a connected Harbor carry out a step of a release. Returns null when it does not answer in time.
        /// </summary>
        /// <param name="harborId">The Harbor.</param>
        /// <param name="request">The step. It names the key and never carries its value.</param>
        /// <param name="timeoutMs">Timeout in milliseconds; values below 1 mean wait indefinitely.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer, or null on timeout.</returns>
        /// <exception cref="ArgumentNullException">harborId or request is null.</exception>
        /// <exception cref="InvalidOperationException">The Harbor is not connected, cannot do it, or its link closes first.</exception>
        public async Task<HarborReleaseResult?> SendReleaseAsync(string harborId, HarborReleaseRequest request, int timeoutMs, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            ArgumentNullException.ThrowIfNull(request);
            if (!_Connections.TryGetValue(harborId, out HarborConnection? connection) || connection == null)
                throw new InvalidOperationException("Harbor " + harborId + " is not connected.");
            if (!HarborCapabilityFlags.Supports(connection.Capabilities, HarborCapabilityFlags.ReleasePublish))
                throw new InvalidOperationException("Harbor " + harborId + " cannot publish a release (capability '" + HarborCapabilityFlags.ReleasePublish + "'); update it.");
            return await SendAndWaitAsync(harborId, connection, request, request.RequestId, _PendingRelease, timeoutMs, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Have a connected Harbor look through commits for the values of secrets. Returns null when it does not answer in time.
        /// </summary>
        /// <param name="harborId">The Harbor.</param>
        /// <param name="request">The commits and the secrets, by reference.</param>
        /// <param name="timeoutMs">Timeout in milliseconds; values below 1 mean wait indefinitely.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer, or null on timeout.</returns>
        /// <exception cref="ArgumentNullException">harborId or request is null.</exception>
        /// <exception cref="InvalidOperationException">The Harbor is not connected, cannot do it, or its link closes first.</exception>
        public async Task<HarborCommitCheckResult?> SendCommitCheckAsync(string harborId, HarborCommitCheckRequest request, int timeoutMs, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            ArgumentNullException.ThrowIfNull(request);
            if (!_Connections.TryGetValue(harborId, out HarborConnection? connection) || connection == null)
                throw new InvalidOperationException("Harbor " + harborId + " is not connected.");
            if (!HarborCapabilityFlags.Supports(connection.Capabilities, HarborCapabilityFlags.CommitCheck))
                throw new InvalidOperationException("Harbor " + harborId + " cannot look through commits (capability '" + HarborCapabilityFlags.CommitCheck + "'); update it.");
            return await SendAndWaitAsync(harborId, connection, request, request.RequestId, _PendingCommitCheck, timeoutMs, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The connected Harbors and where each runs, for the containment level.
        /// </summary>
        /// <returns>The Harbors, by name.</returns>
        public List<Containment.ContainmentHarbor> ReadHosts()
        {
            List<Containment.ContainmentHarbor> hosts = new List<Containment.ContainmentHarbor>();
            foreach (HarborConnection connection in _Connections.Values)
                hosts.Add(new Containment.ContainmentHarbor { Id = connection.HarborId, TenantId = connection.TenantId, Name = connection.Name, Host = connection.Host });
            hosts.Sort((left, right) => String.CompareOrdinal(left.Name, right.Name));
            return hosts;
        }

        /// <summary>
        /// A Harbor as people know it, for messages: "Name (id)" while it is connected, else its identifier.
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <returns>The description.</returns>
        public string Describe(string harborId)
        {
            if (!String.IsNullOrWhiteSpace(harborId) && _Connections.TryGetValue(harborId, out HarborConnection? connection)
                && !String.IsNullOrWhiteSpace(connection!.Name) && !String.Equals(connection.Name, harborId, StringComparison.Ordinal))
                return connection.Name + " (" + harborId + ")";
            return harborId ?? String.Empty;
        }

        /// <summary>
        /// Whether a connected Harbor creates mission docks on its own host (it advertised
        /// <see cref="HarborProtocol.DockCapability"/>).
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <returns>True when connected and hosting docks.</returns>
        public bool HostsDocks(string harborId)
        {
            return !String.IsNullOrWhiteSpace(harborId) && _Connections.TryGetValue(harborId, out HarborConnection? connection) && connection!.HostsDocks;
        }

        /// <summary>
        /// Whether a connected Harbor serves operations in vessel checkouts on its host (it advertised
        /// <see cref="HarborProtocol.CheckoutCapability"/>).
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <returns>True when connected and serving checkout operations.</returns>
        public bool HostsCheckouts(string harborId)
        {
            return !String.IsNullOrWhiteSpace(harborId) && _Connections.TryGetValue(harborId, out HarborConnection? connection) && connection!.HostsCheckouts;
        }

        /// <summary>
        /// Whether a connected Harbor can open a terminal on its desktop in a vessel checkout (it advertised
        /// <see cref="HarborProtocol.OpenTerminalCapability"/>).
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <returns>True when connected and able to open terminals.</returns>
        public bool OpensTerminals(string harborId)
        {
            return !String.IsNullOrWhiteSpace(harborId) && _Connections.TryGetValue(harborId, out HarborConnection? connection) && connection!.OpensTerminals;
        }

        /// <summary>
        /// Whether a connected Harbor advertised a capability flag (see <see cref="HarborCapabilityFlags"/>) in its handshake
        /// on the current link. False for a Harbor that is not connected.
        /// </summary>
        /// <param name="harborId">Harbor ID.</param>
        /// <param name="flag">Flag name.</param>
        /// <returns>True when the Harbor is connected and advertises the flag.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="flag"/> is null or empty.</exception>
        public bool Supports(string? harborId, string flag)
        {
            if (String.IsNullOrWhiteSpace(flag)) throw new ArgumentNullException(nameof(flag));
            if (String.IsNullOrWhiteSpace(harborId) || !_Connections.TryGetValue(harborId, out HarborConnection? connection)) return false;
            return HarborCapabilityFlags.Supports(connection.Capabilities, flag);
        }

        /// <summary>
        /// Whether a connected Harbor lacks a capability flag this Admiral expects, so it runs earlier behavior and an
        /// update is recommended. False for a Harbor that is not connected.
        /// </summary>
        /// <param name="harborId">Harbor ID.</param>
        /// <returns>True when the connected Harbor is missing an expected flag.</returns>
        public bool UpdateRecommended(string? harborId)
        {
            if (String.IsNullOrWhiteSpace(harborId) || !_Connections.TryGetValue(harborId, out HarborConnection? connection)) return false;
            return HarborCapabilityFlags.Missing(connection.Capabilities).Count > 0;
        }

        /// <summary>
        /// Whether any Harbor is currently connected.
        /// </summary>
        /// <returns>True when at least one Harbor link is up.</returns>
        public bool HasConnectedHarbors()
        {
            return !_Connections.IsEmpty;
        }

        /// <summary>
        /// Whether a connected Harbor can run account usage capture probes on its host (it advertised
        /// <see cref="HarborProtocol.UsageProbeCapability"/> in its handshake). An Admiral sends a usage
        /// probe request only to such a Harbor; for an older Harbor the capture answers Unsupported with
        /// HostUpgradeRequired instead of probing.
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <returns>True when connected and able to probe.</returns>
        public bool HostsUsageProbes(string harborId)
        {
            return !String.IsNullOrWhiteSpace(harborId) && _Connections.TryGetValue(harborId, out HarborConnection? connection) && connection!.HostsUsageProbes;
        }

        /// <summary>
        /// Called (on a background task, after the handshake is acknowledged) each time a Harbor links, with its id. An
        /// exception it throws is logged and ignored.
        /// </summary>
        public Action<string>? OnLinked { get; set; } = null;

        /// <summary>
        /// Whether a connected Harbor can send a captain's permission prompts to Armada for a runtime (it advertised
        /// <see cref="HarborProtocol.CliPermissionPromptCapability"/> listing the runtime).
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <param name="runtime">Captain runtime.</param>
        /// <returns>True when connected and able to prompt for the runtime.</returns>
        public bool CanPrompt(string harborId, AgentRuntimeEnum runtime)
        {
            return !String.IsNullOrWhiteSpace(harborId) && _Connections.TryGetValue(harborId, out HarborConnection? connection) && connection!.PromptRuntimes.Contains(runtime);
        }

        /// <summary>
        /// Whether any connected Harbor a tenant may use (one owned by the tenant, or a shared Harbor) can send permission
        /// prompts to Armada for a runtime. Used where the launch host is not chosen yet, such as a conversation turn's policy.
        /// </summary>
        /// <param name="tenantId">Tenant identifier, or null/empty for every Harbor.</param>
        /// <param name="runtime">Captain runtime.</param>
        /// <returns>True when such a Harbor is connected.</returns>
        public bool AnyHarborCanPrompt(string? tenantId, AgentRuntimeEnum runtime)
        {
            foreach (HarborConnection connection in _Connections.Values)
            {
                if (!connection.PromptRuntimes.Contains(runtime)) continue;
                if (String.IsNullOrEmpty(tenantId) || String.IsNullOrEmpty(connection.TenantId) || String.Equals(connection.TenantId, tenantId, StringComparison.Ordinal)) return true;
            }

            return false;
        }

        /// <summary>
        /// The registered Harbors a request of a tenant may use, by the same rules as launch routing: one owned by the
        /// tenant or a shared (unassigned) Harbor, and, when <paramref name="restrictToOwner"/> is set, only Harbors owned by
        /// <paramref name="ownerUserId"/>. Connection state is not considered.
        /// </summary>
        /// <param name="tenantId">Tenant identifier, or null/empty for every Harbor.</param>
        /// <param name="restrictToOwner">Whether only the owner's Harbors count.</param>
        /// <param name="ownerUserId">Owner user identifier (with <paramref name="restrictToOwner"/>).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The candidates.</returns>
        public async Task<List<Harbor>> ListCandidatesAsync(string? tenantId, bool restrictToOwner, string? ownerUserId, CancellationToken token = default)
        {
            AuthContext adminAuth = new AuthContext { IsAuthenticated = true, IsAdmin = true };
            List<Harbor> all = await _Harbors.EnumerateAsync(adminAuth, token).ConfigureAwait(false);
            return FilterCandidates(all, tenantId, restrictToOwner, ownerUserId);
        }

        /// <summary>
        /// Send a deferred-launch instruction to a Harbor and await its acknowledgement. The Harbor arms the
        /// instruction (to launch a new slot after the Admiral exits, with health-gated rollback) and replies;
        /// the reply confirms it is safe for the Admiral to exit. Returns null when the Harbor does not reply
        /// within the timeout.
        /// </summary>
        /// <param name="harborId">Target Harbor identifier.</param>
        /// <param name="request">Deferred-launch request (its RequestId correlates the reply).</param>
        /// <param name="timeoutMs">Timeout in milliseconds; values below 1 mean wait indefinitely.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The acknowledgement, or null on timeout.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the Harbor is not connected.</exception>
        public async Task<HarborDeferredLaunchAck?> SendDeferredLaunchAsync(string harborId, HarborDeferredLaunchRequest request, int timeoutMs, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (String.IsNullOrWhiteSpace(request.RequestId)) throw new ArgumentException("Deferred-launch request is missing a request id.");
            if (!_Connections.TryGetValue(harborId, out HarborConnection? connection))
                throw new InvalidOperationException("Harbor " + harborId + " is not connected.");

            return await SendAndWaitAsync(harborId, connection!, request, request.RequestId, _PendingDeferredLaunch, timeoutMs, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Register a listener for a delegated job's lifecycle, then send the launch request to the Harbor.
        /// The listener receives started/output/exited as the Harbor reports them. Throws when the Harbor is
        /// not connected, and when the job's row cannot be stored: then nothing was sent, no job is tracked, and the failure is
        /// marked as proof that no agent started (<see cref="LaunchEvidence"/>).
        /// </summary>
        /// <param name="harborId">Target Harbor identifier.</param>
        /// <param name="request">Launch request (its JobId keys the lifecycle).</param>
        /// <param name="listener">Listener for the job's lifecycle.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="InvalidOperationException">Thrown when the Harbor is not connected.</exception>
        /// <exception cref="HarborLaunchUnavailableException">Thrown when the job's row cannot be stored. A mission's first
        /// launch then backs off; a recovery relaunch keeps its dock and waits, as for a Harbor that is away.</exception>
        public async Task LaunchAsync(string harborId, HarborLaunchRequest request, IHarborJobListener listener, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (listener == null) throw new ArgumentNullException(nameof(listener));
            if (String.IsNullOrWhiteSpace(request.JobId)) throw new ArgumentException("Launch request is missing a job id.");
            if (!_Connections.TryGetValue(harborId, out HarborConnection? connection))
                throw new InvalidOperationException("Harbor " + harborId + " is not connected.");

            _JobListeners[request.JobId] = listener;
            _JobOwners[request.JobId] = harborId;
            HeldJobs?.OnLaunch(request);

            // The row comes before the launch and is a condition for it: after a restart it is the only proof that the Admiral
            // owns the job, and a Harbor that starts the job at once finds it.
            bool sending = false;
            try
            {
                if (Metrics != null) await Metrics.JobRecords.StoreLaunchAsync(harborId, connection!.TenantId, request, token).ConfigureAwait(false);
                sending = true;
                await connection!.SendAsync(request, token).ConfigureAwait(false);
            }
            catch (Exception e)
            {
                _JobListeners.TryRemove(request.JobId, out IHarborJobListener? _);
                ForgetJob(request.JobId);
                // Also after a refused row: a write that timed out may have been stored all the same.
                if (Metrics != null) await Metrics.JobRecords.RecordLaunchFailedAsync(request.JobId, CancellationToken.None).ConfigureAwait(false);
                if (sending) throw;
                _Logging.Warn(_Header + "did not send job " + request.JobId + " to harbor " + harborId + ": its row could not be stored: " + e.Message);
                Exception refused = e is OperationCanceledException ? e
                    : new HarborLaunchUnavailableException(harborId, false, "The launch was not sent to Harbor " + Describe(harborId) + ": its job record could not be stored: " + e.Message);
                LaunchEvidence.MarkNotStarted(refused);
                if (ReferenceEquals(refused, e)) throw;
                throw refused;
            }
        }

        /// <summary>
        /// Restore a durable mission job before accepting Harbor reconnects. No launch is sent.
        /// </summary>
        /// <param name="harborId">Owning Harbor.</param>
        /// <param name="jobId">Persisted launch identifier.</param>
        /// <param name="processId">Persisted Harbor process identifier.</param>
        /// <param name="listener">Reconstructed lifecycle listener.</param>
        /// <param name="stopRequested">Whether the earlier Admiral asked for the job's stop. It may have been sent, so it stands.</param>
        /// <returns>Unique Admiral process handle, remapped if a different restored job already owns this id.</returns>
        public int RestoreJob(string harborId, string jobId, int processId, IHarborJobListener listener, bool stopRequested = false)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            if (String.IsNullOrWhiteSpace(jobId)) throw new ArgumentNullException(nameof(jobId));
            if (processId <= 0) throw new ArgumentOutOfRangeException(nameof(processId));
            if (listener == null) throw new ArgumentNullException(nameof(listener));
            if (!_JobListeners.TryAdd(jobId, listener)) throw new InvalidOperationException("Job already tracked: " + jobId);
            _JobOwners[jobId] = harborId;
            _StartedJobs[jobId] = 0;
            _RestoredSince[jobId] = _Clock();
            if (stopRequested)
            {
                lock (_StopLock) _PendingStops[jobId] = new HarborPendingStop { IntentNoted = true, Sent = true };
            }

            return RegisterProcessId(processId, harborId, jobId);
        }

        /// <summary>
        /// Stop a delegated job: the Admiral stops tracking it at once, and a connected Harbor is sent a stop request. When
        /// the Harbor is not connected the request cannot be delivered, but the job is not gone: a Harbor's jobs keep
        /// running through a link drop. The Harbor stops it when it reconnects, because the handshake acknowledgement no
        /// longer lists it among the jobs the Admiral owns (<see cref="HarborHandshakeAck.OwnedJobIds"/>). The stop is sent even
        /// when the intent to stop cannot be stored: the job is no longer tracked, so nothing else would stop it.
        /// </summary>
        /// <param name="harborId">Target Harbor identifier.</param>
        /// <param name="jobId">Job identifier to stop.</param>
        /// <param name="gracefulTimeoutMs">Graceful window before a forced kill.</param>
        /// <param name="token">Cancellation token.</param>
        public async Task KillJobAsync(string harborId, string jobId, int gracefulTimeoutMs, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            if (String.IsNullOrWhiteSpace(jobId)) throw new ArgumentNullException(nameof(jobId));
            _JobListeners.TryRemove(jobId, out IHarborJobListener? _);
            ForgetJob(jobId);
            try
            {
                if (Metrics != null) await Metrics.JobRecords.StoreStopIntentAsync(jobId, token).ConfigureAwait(false);
            }
            catch (Exception e) when (!(e is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "could not store the intent to stop job " + jobId + " on harbor " + harborId + "; sending the stop anyway: " + e.Message);
            }

            if (!_Connections.TryGetValue(harborId, out HarborConnection? connection)) return;
            await connection!.SendAsync(new HarborKillRequest { JobId = jobId, GracefulTimeoutMs = gracefulTimeoutMs }, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Request a stop and retain ownership until the owning Harbor confirms actual process exit. Without a link nothing is
        /// recorded. Otherwise the intent is stored before the request is sent; a request is sent even when the intent cannot be
        /// stored (it is then known in memory only). A stop that is not confirmed stands until the exit, or until
        /// <see cref="WithdrawStopAsync"/> takes it back.
        /// </summary>
        /// <param name="harborId">Owning Harbor.</param>
        /// <param name="jobId">Job to stop.</param>
        /// <param name="timeout">Maximum wait for exit confirmation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="InvalidOperationException">Thrown when the Harbor does not own the job.</exception>
        /// <exception cref="HarborStopNotSentException">Thrown when the request could not be sent.</exception>
        /// <exception cref="TimeoutException">Thrown when the exit was not confirmed in time.</exception>
        public async Task StopJobAndConfirmAsync(string harborId, string jobId, TimeSpan timeout, CancellationToken token = default)
        {
            if (!_JobOwners.TryGetValue(jobId, out string? owner) || owner != harborId)
                throw new InvalidOperationException("Cannot confirm stop: the Harbor does not own this tracked job.");
            if (!_Connections.ContainsKey(harborId)) throw NoLinkForStop();
            using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
            deadline.CancelAfter(timeout);
            HarborPendingStop? stop = null;
            try
            {
                stop = await AwaitStopAsync(harborId, jobId, deadline.Token).ConfigureAwait(false);
                lock (_StopLock) stop.IntentNoted = true;
                try
                {
                    if (Metrics != null) await Metrics.JobRecords.StoreStopIntentAsync(jobId, deadline.Token).ConfigureAwait(false);
                }
                catch (Exception e) when (!deadline.IsCancellationRequested)
                {
                    _Logging.Warn(_Header + "could not store the intent to stop job " + jobId + " on harbor " + harborId + "; sending the stop anyway: " + e.Message);
                }

                await SendStopAsync(harborId, jobId, stop, deadline.Token).ConfigureAwait(false);
                await stop.Confirmed.Task.WaitAsync(deadline.Token).ConfigureAwait(false);
                LeaveStop(jobId, stop);
            }
            catch (Exception e)
            {
                // An exit that arrived while this call was registered is left to it, whatever ended the wait.
                if (stop != null && LeaveStop(jobId, stop))
                {
                    await stop.Confirmed.Task.ConfigureAwait(false);
                    return;
                }

                if (e is OperationCanceledException && !token.IsCancellationRequested)
                    throw new TimeoutException("The owning Harbor did not confirm process exit before the stop deadline. Ownership is retained; reconnect the Harbor before recovery.");
                throw;
            }
        }

        /// <summary>Stop a tracked remote process handle and require an owning Harbor exit report.</summary>
        /// <param name="processId">Admiral process handle.</param>
        /// <param name="token">Cancellation token.</param>
        public async Task StopProcessAndConfirmAsync(int processId, CancellationToken token = default)
        {
            if (!_JobsByProcessId.TryGetValue(processId, out HarborJobHandle? job))
                throw new InvalidOperationException("Remote process is no longer tracked; reconcile its lifecycle before recovery.");
            await StopJobAndConfirmAsync(job.HarborId, job.JobId, _StopConfirmTimeout, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Take back a stop whose agent works on, so that nothing of it is left: the job's row, the note for its exit, and the
        /// wait for that exit, in this order (<see cref="IsStopRequested"/> then answers false). A stop that was sent is taken
        /// back only while the Harbor lists the job as running: over the link that carried it, only when the Harbor's time for the
        /// stop is over and a later heartbeat still lists the job. Never once the job's exit has arrived, whether or not that
        /// exit could be stored yet, and never while a caller waits for the stop.
        /// </summary>
        /// <param name="jobId">Job identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when no stop stands any more. False when it still stands, because it may not be taken back now or its row
        /// could not be written; try again later.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the job identifier is missing.</exception>
        public async Task<bool> WithdrawStopAsync(string jobId, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(jobId)) throw new ArgumentNullException(nameof(jobId));
            _JobOwners.TryGetValue(jobId, out string? harborId);
            HarborPendingStop? stop;
            TaskCompletionSource<bool> withdrawal = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            lock (_StopLock)
            {
                if (!_PendingStops.TryGetValue(jobId, out stop)) return true;
                if (stop.Waiters > 0 || stop.Withdrawal != null || (stop.Sent && !OutlivedStop(harborId, jobId, stop))) return false;
                stop.Withdrawal = withdrawal;
            }

            bool withdrawn = false;
            try
            {
                if (Metrics != null) await Metrics.JobRecords.WithdrawStopIntentAsync(jobId, token).ConfigureAwait(false);
                withdrawn = true;
                _Logging.Info(_Header + "withdrew the stop of job " + jobId + "; its agent works on");
            }
            catch (Exception e) when (!(e is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "could not withdraw the stop of job " + jobId + "; it stands until its row can be written: " + e.Message);
            }
            finally
            {
                lock (_StopLock)
                {
                    stop.Withdrawal = null;
                    if (withdrawn) _PendingStops.Remove(jobId);
                }

                withdrawal.TrySetResult(true);
            }

            return withdrawn;
        }

        /// <summary>Take back the stop of a tracked remote process handle (see <see cref="WithdrawStopAsync"/>).</summary>
        /// <param name="processId">Admiral process handle.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when no stop stands any more, also for a handle that is not tracked; false when it still stands.</returns>
        public async Task<bool> WithdrawProcessStopAsync(int processId, CancellationToken token = default)
        {
            if (!_JobsByProcessId.TryGetValue(processId, out HarborJobHandle? job)) return true;
            return await WithdrawStopAsync(job.JobId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Whether a stop of the job was requested and stands: not withdrawn, and its exit not handled yet.
        /// </summary>
        /// <param name="jobId">Job identifier.</param>
        /// <returns>True while the stop stands.</returns>
        public bool IsStopRequested(string jobId)
        {
            lock (_StopLock) return _PendingStops.TryGetValue(jobId, out HarborPendingStop? stop) && stop.IntentNoted;
        }

        /// <summary>
        /// Whether the exit that is being handled belongs to a caller that waits for the job's stop.
        /// </summary>
        /// <param name="jobId">Job identifier.</param>
        /// <returns>True when that caller decides what follows the exit.</returns>
        public bool IsExitClaimedByStop(string jobId)
        {
            lock (_StopLock) return _PendingStops.TryGetValue(jobId, out HarborPendingStop? stop) && stop.ExitClaimed;
        }

        /// <summary>
        /// Whether a delegated job is currently tracked (its Harbor is expected to be running it).
        /// </summary>
        /// <param name="jobId">Job identifier.</param>
        /// <returns>True when the job is tracked.</returns>
        public bool IsJobTracked(string jobId)
        {
            if (String.IsNullOrWhiteSpace(jobId)) return false;
            return _JobListeners.ContainsKey(jobId);
        }

        /// <summary>
        /// Associate a reported host process id with the Harbor and job running it, so a later stop or
        /// liveness check by process id can be routed correctly.
        /// </summary>
        /// <param name="processId">Host process id reported by the Harbor.</param>
        /// <param name="harborId">Harbor running the job.</param>
        /// <param name="jobId">Job identifier.</param>
        /// <returns>Admiral process handle; differs from the native id when another Harbor already uses it.</returns>
        public int RegisterProcessId(int processId, string harborId, string jobId)
        {
            if (processId <= 0) return processId;
            lock (_JobsByProcessId)
            {
                foreach (KeyValuePair<int, HarborJobHandle> existing in _JobsByProcessId)
                    if (existing.Value.HarborId == harborId && existing.Value.JobId == jobId) return existing.Key;
                int handle = processId;
                while (_JobsByProcessId.ContainsKey(handle))
                {
                    handle = Interlocked.Increment(ref _NextProcessHandle);
                    if (handle <= 0) throw new InvalidOperationException("Remote process handle space exhausted.");
                }
                _JobsByProcessId[handle] = new HarborJobHandle(harborId, jobId);
                return handle;
            }
        }

        /// <summary>
        /// Allocate the Admiral's process handle for a newly started Harbor job. The handle comes from a range of its own
        /// (from 1,000,000,000), so it can never equal an operating-system process id on the Admiral host or an API
        /// captain's in-process id (from 2,000,000,000), and the Admiral's process maps cannot confuse a Harbor job with a
        /// local process (L6). The Harbor's own process id is not used. A job already registered keeps its handle.
        /// </summary>
        /// <param name="harborId">Harbor running the job.</param>
        /// <param name="jobId">Job identifier.</param>
        /// <returns>The Admiral process handle.</returns>
        /// <exception cref="ArgumentNullException">Thrown when harborId or jobId is null or empty.</exception>
        public int RegisterLaunchedJob(string harborId, string jobId)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            if (String.IsNullOrWhiteSpace(jobId)) throw new ArgumentNullException(nameof(jobId));
            lock (_JobsByProcessId)
            {
                foreach (KeyValuePair<int, HarborJobHandle> existing in _JobsByProcessId)
                    if (existing.Value.HarborId == harborId && existing.Value.JobId == jobId) return existing.Key;
                int handle;
                do
                {
                    handle = Interlocked.Increment(ref _NextProcessHandle);
                    if (handle <= 0 || handle >= 2000000000) throw new InvalidOperationException("Remote process handle space exhausted.");
                } while (_JobsByProcessId.ContainsKey(handle));
                _JobsByProcessId[handle] = new HarborJobHandle(harborId, jobId);
                return handle;
            }
        }

        /// <summary>
        /// Forget a host process id (its job exited).
        /// </summary>
        /// <param name="processId">Host process id.</param>
        public void UnregisterProcessId(int processId)
        {
            _JobsByProcessId.TryRemove(processId, out HarborJobHandle? _);
        }

        /// <summary>Whether a restored process is within its bounded wait for the Harbor's first report.</summary>
        /// <param name="processId">Persisted process identifier.</param>
        /// <returns>True only during startup reconnect grace.</returns>
        public bool IsProcessAwaitingReconnect(int processId)
        {
            return _JobsByProcessId.TryGetValue(processId, out HarborJobHandle? job)
                && _RestoredSince.TryGetValue(job.JobId, out DateTime restored)
                && _Clock() - restored < RestoredJobReconnectGrace;
        }

        /// <summary>
        /// Whether a delegated job is still tracked by its reported process id.
        /// </summary>
        /// <param name="processId">Host process id.</param>
        /// <returns>True when tracked.</returns>
        public bool IsProcessTracked(int processId)
        {
            return _JobsByProcessId.ContainsKey(processId);
        }

        /// <summary>
        /// Resolve the Harbor running a delegated job by its reported process id.
        /// </summary>
        /// <param name="processId">Host process id.</param>
        /// <param name="harborId">The owning Harbor identifier when found.</param>
        /// <returns>True when the process id maps to a delegated job.</returns>
        public bool TryGetHarborForProcess(int processId, out string? harborId)
        {
            harborId = null;
            if (!_JobsByProcessId.TryGetValue(processId, out HarborJobHandle? handle)) return false;
            harborId = handle!.HarborId;
            return true;
        }

        /// <summary>
        /// Whether any Harbor currently has a live link.
        /// </summary>
        /// <returns>True when at least one Harbor is connected.</returns>
        public bool HasConnectedHarbor()
        {
            return !_Connections.IsEmpty;
        }

        /// <summary>
        /// Choose a Harbor for a launch by dock affinity, vessel preference, capability match, and load. The
        /// caller supplies the owning tenant so only that tenant's Harbors are considered (an empty tenant
        /// enumerates all Harbors as an admin); <see cref="HarborRoutingRequest.RestrictToOwner"/> further limits the
        /// candidates to one user's Harbors. Returns a decision whose <see cref="HarborRoutingDecision.Success"/> is
        /// false when no eligible Harbor is available; the caller may then run locally only when the dock is not
        /// pinned to a Harbor and no Harbor is required by policy.
        /// </summary>
        /// <param name="tenantId">Owning tenant identifier, or null/empty to enumerate all Harbors.</param>
        /// <param name="request">Routing inputs.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The routing decision.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the request is null.</exception>
        public async Task<HarborRoutingDecision> SelectHarborAsync(string? tenantId, HarborRoutingRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            // Routing is a system operation: enumerate every Harbor, then keep those a mission of this tenant
            // may use -- one owned by the tenant, or a globally shared (unassigned) Harbor. This preserves
            // tenant isolation while letting a single shared Harbor serve a local, single-tenant deployment
            // where the mission carries a tenant but the Harbor registered without one.
            AuthContext adminAuth = new AuthContext { IsAuthenticated = true, IsAdmin = true };
            List<Harbor> all = await _Harbors.EnumerateAsync(adminAuth, token).ConfigureAwait(false);

            List<Harbor> candidates = FilterCandidates(all, tenantId, request.RestrictToOwner, request.OwnerUserId);

            HarborRouter router = new HarborRouter();
            return router.Select(candidates, IsConnected, InFlightJobs, request);
        }

        /// <summary>
        /// Whether an eligible Harbor owned by the given user is currently connected and able to serve the
        /// request. Used to enforce the "require the requesting user's Harbor" launch policy: only a Harbor
        /// whose owner matches the user counts (shared or other users' Harbors do not).
        /// </summary>
        /// <param name="userId">Owning user identifier the Harbor must belong to (null matches Harbors with no
        /// owner, e.g. a local single-user install).</param>
        /// <param name="request">Routing inputs (runtime/capabilities/capacity).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when at least one Harbor owned by the user is eligible right now.</returns>
        public async Task<bool> HasEligibleHarborForUserAsync(string? userId, HarborRoutingRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            AuthContext adminAuth = new AuthContext { IsAuthenticated = true, IsAdmin = true };
            List<Harbor> all = await _Harbors.EnumerateAsync(adminAuth, token).ConfigureAwait(false);

            List<Harbor> candidates = new List<Harbor>();
            foreach (Harbor harbor in all)
            {
                if (String.Equals(harbor.UserId, userId, StringComparison.Ordinal)) candidates.Add(harbor);
            }

            HarborRouter router = new HarborRouter();
            HarborRoutingDecision decision = router.Select(candidates, IsConnected, InFlightJobs, request);
            return decision.Success;
        }

        /// <summary>
        /// Stop a delegated job by the process id the Harbor reported. No-op when the process id is unknown.
        /// </summary>
        /// <param name="processId">Host process id.</param>
        /// <param name="gracefulTimeoutMs">Graceful window before a forced kill.</param>
        /// <param name="token">Cancellation token.</param>
        public async Task KillByProcessIdAsync(int processId, int gracefulTimeoutMs, CancellationToken token = default)
        {
            if (!_JobsByProcessId.TryRemove(processId, out HarborJobHandle? handle)) return;
            await KillJobAsync(handle!.HarborId, handle.JobId, gracefulTimeoutMs, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Close every live link of a tenant's Harbors (2.0.0: the tenant was suspended or scheduled for deletion).
        /// A Harbor's credential is checked only at the handshake, so this ends links already open; the Harbor's
        /// reconnects are then refused until the tenant is Active again.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Links closed.</returns>
        /// <exception cref="ArgumentNullException">The tenant id is missing.</exception>
        public async Task<int> CloseTenantLinksAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            int closed = 0;
            foreach (KeyValuePair<string, HarborConnection> entry in _Connections.ToArray())
            {
                if (!String.Equals(entry.Value.TenantId, tenantId, StringComparison.Ordinal)) continue;
                if (await DropLinkAsync(entry.Key, entry.Value, token).ConfigureAwait(false)) closed++;
            }
            if (closed > 0) _Logging.Info(_Header + "closed " + closed + " Harbor link(s) of tenant " + tenantId);
            return closed;
        }

        /// <summary>
        /// Record that a Harbor's link has closed. Its running jobs remain on the host; the Harbor is marked
        /// disconnected until it reconnects.
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <param name="token">Cancellation token.</param>
        public Task OnDisconnectedAsync(string harborId, CancellationToken token = default)
        {
            return OnDisconnectedAsync(harborId, null, token);
        }

        /// <summary>
        /// Record that one link of a Harbor has closed. When <paramref name="link"/> is given and the Harbor has since
        /// reconnected on a different link, the close is stale and the live connection is left alone. Otherwise the
        /// connection is removed, the Harbor is marked disconnected, and requests still waiting for its reply (git
        /// commands, deferred-launch acknowledgements) fail immediately instead of waiting out their timeouts. Running
        /// jobs remain on the host.
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <param name="link">Send delegate of the link that closed, or null to close whatever link is registered.</param>
        /// <param name="token">Cancellation token.</param>
        public async Task OnDisconnectedAsync(string harborId, HarborSendDelegate? link, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));

            if (_Connections.TryGetValue(harborId, out HarborConnection? current) && link != null && !current!.IsSameLink(link))
            {
                _Logging.Info(_Header + "harbor " + harborId + " superseded link closed; the newer link stays connected");
                return;
            }

            bool removed;
            if (current != null && link != null)
            {
                removed = _Connections.TryRemove(new KeyValuePair<string, HarborConnection>(harborId, current));
            }
            else
            {
                removed = _Connections.TryRemove(harborId, out HarborConnection? _);
            }

            if (removed) _UnlinkedUtc[harborId] = _Clock();
            int failed = FailPendingRequests(harborId);
            _Logging.Info(_Header + "harbor " + harborId + " link closed" + (failed > 0 ? "; failed " + failed + " pending request(s)" : ""));
            await _Harbors.MarkConnectionAsync(harborId, HarborConnectionStatusEnum.Disconnected, false, token).ConfigureAwait(false);
            // Only a link that was open closes: a repeated close of a Harbor that is already gone is not another drop.
            if (removed && Metrics != null) await Metrics.OnLinkClosedAsync(harborId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Try to get the live connection for a Harbor.
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <param name="connection">The connection, when linked.</param>
        /// <returns>True when the Harbor has a live link.</returns>
        public bool TryGetConnection(string harborId, out HarborConnection? connection)
        {
            connection = null;
            if (String.IsNullOrWhiteSpace(harborId)) return false;
            return _Connections.TryGetValue(harborId, out connection);
        }

        /// <summary>
        /// Whether a Harbor currently has a live link.
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <returns>True when linked.</returns>
        public bool IsConnected(string harborId)
        {
            if (String.IsNullOrWhiteSpace(harborId)) return false;
            return _Connections.ContainsKey(harborId);
        }

        /// <summary>
        /// Whether a Harbor is linked, or was until recently: its link closed within the window, or its stored last-seen time
        /// (which survives an Admiral restart) falls within it.
        /// </summary>
        /// <param name="harbor">Registered Harbor.</param>
        /// <param name="window">How far back counts as recent.</param>
        /// <returns>True when it is or recently was linked.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the Harbor is null.</exception>
        public bool WasLinkedWithin(Harbor harbor, TimeSpan window)
        {
            if (harbor == null) throw new ArgumentNullException(nameof(harbor));
            if (IsConnected(harbor.Id)) return true;
            DateTime since = _Clock() - window;
            if (_UnlinkedUtc.TryGetValue(harbor.Id, out DateTime closed) && closed >= since) return true;
            return harbor.LastSeenUtc.HasValue && harbor.LastSeenUtc.Value >= since;
        }

        /// <summary>
        /// Wait until one of the given Harbors has a live link. Returns at once when one already has. Holds no lock and no
        /// database connection while it waits.
        /// </summary>
        /// <param name="harborIds">Harbor identifiers.</param>
        /// <param name="timeout">Longest wait; zero or less only checks.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when one is linked; false when the time ran out.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the list is null.</exception>
        /// <exception cref="OperationCanceledException">Thrown when the token is cancelled during the wait.</exception>
        public async Task<bool> WaitForLinkAsync(IReadOnlyCollection<string> harborIds, TimeSpan timeout, CancellationToken token = default)
        {
            if (harborIds == null) throw new ArgumentNullException(nameof(harborIds));
            System.Diagnostics.Stopwatch waited = System.Diagnostics.Stopwatch.StartNew();
            while (true)
            {
                token.ThrowIfCancellationRequested();

                // Take the signal before looking, so a link made in between is not missed.
                Task next = Volatile.Read(ref _NextLink).Task;
                if (harborIds.Any(IsConnected)) return true;
                TimeSpan left = timeout - waited.Elapsed;
                if (left <= TimeSpan.Zero) return false;
                try
                {
                    await next.WaitAsync(left, token).ConfigureAwait(false);
                }
                catch (TimeoutException)
                {
                    return harborIds.Any(IsConnected);
                }
            }
        }

        /// <summary>
        /// The state of a Harbor's link right now: Linked when it was heard from recently, Silent when it has been quiet
        /// for more than half of its stale-link timeout (the sweep drops it at the full timeout), NotLinked otherwise.
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <returns>The link state.</returns>
        public HarborLinkStateEnum GetLinkState(string harborId)
        {
            if (String.IsNullOrWhiteSpace(harborId)) return HarborLinkStateEnum.Unknown;
            if (!_Connections.TryGetValue(harborId, out HarborConnection? connection) || connection == null) return HarborLinkStateEnum.NotLinked;
            TimeSpan? staleAfter = connection.StaleAfter(_MinimumStaleLinkTimeout);
            if (!staleAfter.HasValue) return HarborLinkStateEnum.Linked;
            TimeSpan silence = _Clock() - connection.LastSeenUtc;
            return silence > TimeSpan.FromTicks(staleAfter.Value.Ticks / 2) ? HarborLinkStateEnum.Silent : HarborLinkStateEnum.Linked;
        }

        /// <summary>
        /// When a linked Harbor was last heard from, or null when it is not linked.
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <returns>The last time the link carried a message (UTC), or null.</returns>
        public DateTime? GetLinkLastSeenUtc(string harborId)
        {
            if (String.IsNullOrWhiteSpace(harborId)) return null;
            if (_Connections.TryGetValue(harborId, out HarborConnection? connection) && connection != null) return connection.LastSeenUtc;
            return null;
        }

        /// <summary>
        /// When the current link of a Harbor was established by its handshake, or null when it is not linked.
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <returns>The time the link was established (UTC), or null.</returns>
        public DateTime? GetLinkedSinceUtc(string harborId)
        {
            if (String.IsNullOrWhiteSpace(harborId)) return null;
            if (_Connections.TryGetValue(harborId, out HarborConnection? connection) && connection != null) return connection.LinkedUtc;
            return null;
        }

        /// <summary>
        /// Whether a linked Harbor has sent a heartbeat on its current link. The Harbor replays its job outbox (which may
        /// carry a job's exit) before its first heartbeat, so a first heartbeat means the Admiral has heard everything the
        /// Harbor queued while the link was down and knows which jobs still run.
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <returns>True when a heartbeat arrived on the current link.</returns>
        public bool HasReportedSinceLink(string harborId)
        {
            if (String.IsNullOrWhiteSpace(harborId)) return false;
            return _Connections.TryGetValue(harborId, out HarborConnection? connection) && connection != null && connection.LastHeartbeatUtc.HasValue;
        }

        /// <summary>
        /// Whether the Harbor running a delegated job reports it running right now, by the job's Admiral process handle.
        /// </summary>
        /// <param name="processId">Admiral process handle of the job.</param>
        /// <returns>True when the owning Harbor is linked and lists the job as running, false when it is linked and does
        /// not, null when the handle is unknown or the Harbor is not linked.</returns>
        public bool? IsProcessLive(int processId)
        {
            if (!_JobsByProcessId.TryGetValue(processId, out HarborJobHandle? job) || job == null) return null;
            if (!_Connections.TryGetValue(job.HarborId, out HarborConnection? connection) || connection == null) return null;
            return connection.HasJob(job.JobId);
        }

        /// <summary>
        /// Number of jobs a linked Harbor has: those it reports running and those sent to it since, or 0 when it is not
        /// linked.
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <returns>In-flight job count.</returns>
        public int InFlightJobs(string harborId)
        {
            if (!String.IsNullOrWhiteSpace(harborId) && _Connections.TryGetValue(harborId, out HarborConnection? connection))
            {
                HashSet<string> jobs = new HashSet<string>(connection!.LiveJobIds(), StringComparer.Ordinal);
                foreach (KeyValuePair<string, string> owner in _JobOwners)
                    if (String.Equals(owner.Value, harborId, StringComparison.Ordinal)) jobs.Add(owner.Key);
                return jobs.Count;
            }

            return 0;
        }

        #endregion

        #region Private-Methods

        private async Task ApplyMessageAsync(string harborId, HarborMessage message, CancellationToken token)
        {
            if (message is HarborHeartbeat heartbeat)
            {
                bool linked = false;
                if (_Connections.TryGetValue(harborId, out HarborConnection? connection))
                {
                    linked = true;
                    // Acknowledge first, before any database work, so the Harbor's round-trip time measures the link.
                    if (heartbeat.Sequence.HasValue)
                    {
                        try
                        {
                            await connection!.SendAsync(new HarborHeartbeatAck { Sequence = heartbeat.Sequence.Value, LastJobSequence = LastJobSequence(connection.JobSequences), HeldJobIds = HeldJobs?.Current(harborId), AllWorkHeld = HeldJobs?.AllHeld(harborId) }, token).ConfigureAwait(false);
                        }
                        catch (Exception e) when (!(e is OperationCanceledException))
                        {
                            _Logging.Debug(_Header + "could not acknowledge heartbeat of harbor " + harborId + ": " + e.Message);
                        }
                    }

                    DateTime now = _Clock();
                    connection!.RecordHeartbeat(now);
                    connection.SetLiveJobs(heartbeat.LiveJobIds);
                    TrackReportedJobs(harborId, heartbeat.LiveJobIds ?? new List<string>(), now);
                }

                if (linked && HeldJobs != null) await HeldJobs.RefreshAsync(harborId, heartbeat.LiveJobIds ?? new List<string>(), connection!.TenantId, token).ConfigureAwait(false);
                if (linked && heartbeat.StorageReport != null) StorageReportReceived?.Invoke(harborId, heartbeat.StorageReport);
                if (Metrics != null) await Metrics.OnHeartbeatAsync(harborId, heartbeat, token).ConfigureAwait(false);

                // A heartbeat that arrives on a link already dropped (the sweep found it dead) must not mark the Harbor
                // connected again; its next handshake does.
                if (linked) await _Harbors.MarkConnectionAsync(harborId, HarborConnectionStatusEnum.Connected, true, token).ConfigureAwait(false);
                await ReportVanishedJobsAsync(_Clock(), token).ConfigureAwait(false);
                return;
            }

            if (message is HarborGitResult gitResult)
            {
                if (_PendingGit.TryRemove(gitResult.RequestId, out TaskCompletionSource<HarborGitResult>? pending))
                    pending.TrySetResult(gitResult);
                return;
            }

            if (message is HarborDockResult dockResult)
            {
                if (_PendingDock.TryRemove(dockResult.RequestId, out TaskCompletionSource<HarborDockResult>? pendingDock))
                    pendingDock.TrySetResult(dockResult);
                return;
            }

            if (message is HarborFileResult fileResult)
            {
                if (_PendingFile.TryRemove(fileResult.RequestId, out TaskCompletionSource<HarborFileResult>? pendingFile))
                    pendingFile.TrySetResult(fileResult);
                return;
            }

            if (message is HarborHeldSecretReport held)
            {
                HarborHeldSecretList? list = HeldSecretsReported == null ? null : await HeldSecretsReported(harborId, held, token).ConfigureAwait(false);
                if (list != null) await SendHeldSecretListAsync(harborId, list, token).ConfigureAwait(false);
                return;
            }

            if (message is HarborRuntimeLoginSetSecretResult secretResult)
            {
                if (_PendingLoginSecret.TryRemove(secretResult.RequestId, out TaskCompletionSource<HarborRuntimeLoginSetSecretResult>? pendingSecret))
                    pendingSecret.TrySetResult(secretResult);
                return;
            }

            if (message is HarborRuntimeLoginCleanupResult cleanupResult)
            {
                if (_PendingLoginCleanup.TryRemove(cleanupResult.RequestId, out TaskCompletionSource<HarborRuntimeLoginCleanupResult>? pendingCleanup))
                    pendingCleanup.TrySetResult(cleanupResult);
                return;
            }

            if (message is HarborReleaseResult releaseResult)
            {
                if (_PendingRelease.TryRemove(releaseResult.RequestId, out TaskCompletionSource<HarborReleaseResult>? pendingRelease))
                    pendingRelease.TrySetResult(releaseResult);
                return;
            }

            if (message is HarborCommitCheckResult commitResult)
            {
                if (_PendingCommitCheck.TryRemove(commitResult.RequestId, out TaskCompletionSource<HarborCommitCheckResult>? pendingCommit))
                    pendingCommit.TrySetResult(commitResult);
                return;
            }

            if (message is HarborRegistryProbeResult probeResult)
            {
                if (_PendingRegistryProbe.TryRemove(probeResult.RequestId, out TaskCompletionSource<HarborRegistryProbeResult>? pendingProbe))
                    pendingProbe.TrySetResult(probeResult);
                return;
            }

            if (message is HarborRuntimeLoginReply loginResult)
            {
                if (_PendingRuntimeLogin.TryRemove(loginResult.RequestId, out TaskCompletionSource<HarborRuntimeLoginReply>? pendingLogin))
                    pendingLogin.TrySetResult(loginResult);
                return;
            }

            if (message is HarborDeferredLaunchAck deferredAck)
            {
                if (_PendingDeferredLaunch.TryRemove(deferredAck.RequestId, out TaskCompletionSource<HarborDeferredLaunchAck>? pendingDeferred))
                    pendingDeferred.TrySetResult(deferredAck);
                return;
            }

            if (message is HarborStarted started)
            {
                if (Metrics != null) await Metrics.OnStartedAsync(started.JobId, token).ConfigureAwait(false);
                if (_JobListeners.TryGetValue(started.JobId, out IHarborJobListener? startListener))
                {
                    _StartedJobs[started.JobId] = 0;
                    startListener.OnStarted(started.ProcessId);
                }
                return;
            }

            if (message is HarborOutput output)
            {
                Metrics?.JobRecords.NoteOutput(output.JobId);
                if (_JobListeners.TryGetValue(output.JobId, out IHarborJobListener? outputListener))
                    outputListener.OnOutput(output.Stream, output.Data);
                return;
            }

            if (message is HarborActivity activity)
            {
                // Structured activity is output too: it counts toward the job's time to first output.
                Metrics?.JobRecords.NoteOutput(activity.JobId);
                if (activity.Activity != null && _JobListeners.TryGetValue(activity.JobId, out IHarborJobListener? activityListener))
                    activityListener.OnActivity(activity.Activity);
                return;
            }

            if (message is HarborError error)
            {
                _Logging.Warn(_Header + "harbor " + harborId + " reported error"
                    + (String.IsNullOrEmpty(error.JobId) ? "" : " (job " + error.JobId + ")") + ": " + error.Message);

                // A job-scoped error ends the job (the Harbor could not launch it): tell its listener at once so the
                // launch fails with the Harbor's reason instead of waiting out the start timeout.
                if (!String.IsNullOrEmpty(error.JobId) && Metrics != null)
                    await Metrics.JobRecords.RecordLaunchFailedAsync(error.JobId!, token).ConfigureAwait(false);
                if (!String.IsNullOrEmpty(error.JobId)) ForgetJob(error.JobId!);
                if (!String.IsNullOrEmpty(error.JobId) && _JobListeners.TryRemove(error.JobId!, out IHarborJobListener? failedListener))
                {
                    try { failedListener.OnFailed(String.IsNullOrEmpty(error.Message) ? "The Harbor could not run the job." : error.Message, error.Code); }
                    finally { ForgetStop(error.JobId!); }
                }
                return;
            }

            // started/output/exited are consumed by the remote process executor's pending-job handlers.
            _Logging.Debug(_Header + "harbor " + harborId + " message " + message.GetType().Name);
        }

        // Store the end of a job, then forget it and tell its listener. False when the exit was kept for a later try.
        private async Task<bool> ApplyExitAsync(string harborId, HarborExited exited, HarborJobSequenceState? sequences, string? unconfirmed, CancellationToken token)
        {
            DropUnsupportedContext(harborId, exited);

            // The exit has arrived: from here on the job has not vanished, whether or not its end can be stored now. The next
            // handshake starts that clock again for an exit the Harbor has to send again.
            _VanishedSince.TryRemove(exited.JobId, out DateTime _);
            await NoteExitArrivedAsync(exited.JobId, token).ConfigureAwait(false);
            if (Metrics != null)
            {
                _Connections.TryGetValue(harborId, out HarborConnection? connection);
                try
                {
                    await Metrics.JobRecords.StoreExitAsync(harborId, connection?.TenantId, exited, token).ConfigureAwait(false);
                }
                catch (Exception e) when (UnconfirmedExitReason(harborId, exited, sequences, unconfirmed) is string why)
                {
                    KeepExit(harborId, exited, true, why, e);
                    return false;
                }
                catch (Exception e)
                {
                    _Logging.Warn(_Header + "could not store the exit of job " + exited.JobId + " of harbor " + harborId + "; not confirming it, so the Harbor sends it again: " + e.Message);
                    throw;
                }
            }

            _UnstoredExits.TryRemove(exited.JobId, out HarborUnstoredExit? _);
            await CompleteExitAsync(exited, token).ConfigureAwait(false);
            return true;
        }

        private async Task CompleteExitAsync(HarborExited exited, CancellationToken token)
        {
            ForgetJob(exited.JobId);
            HarborPendingStop? stop;
            lock (_StopLock)
            {
                // Decided once, before the listener asks: a caller that gives up now still gets this exit.
                if (_PendingStops.TryGetValue(exited.JobId, out stop)) stop.ExitClaimed = stop.Waiters > 0;
            }

            try
            {
                if (_JobListeners.TryRemove(exited.JobId, out IHarborJobListener? listener))
                    listener.OnExited(exited.ExitCode);
            }
            finally
            {
                ForgetStop(exited.JobId);
                stop?.Confirmed.TrySetResult(true);
            }

            if (Metrics != null) await Metrics.OnExitedAsync(exited, token).ConfigureAwait(false);
        }

        // RS-7.8: a discovered window is taken only from a Harbor that advertised context discovery.
        private void DropUnsupportedContext(string harborId, HarborExited exited)
        {
            if (!exited.DiscoveredContextLength.HasValue) return;
            if (_Connections.TryGetValue(harborId, out HarborConnection? reporter) && reporter!.DiscoversContext) return;
            exited.DiscoveredContextLength = null;
            exited.DiscoveredContextSource = null;
        }

        // Why the Harbor will not send this exit again, so that the Admiral has the only copy, or null when an error here makes it
        // send the exit again. Decided by the link the exit arrived on (its sequences, and the reason it does not confirm results),
        // and by whether the process behind that link is still the Harbor's: an outbox ends with its process.
        private string? UnconfirmedExitReason(string harborId, HarborMessage message, HarborJobSequenceState? sequences, string? unconfirmed)
        {
            if (unconfirmed != null) return unconfirmed;
            if (!message.OutboxSequence.HasValue) return "the message has no sequence";
            return _JobSequences.TryGetValue(harborId, out HarborJobSequenceState? latest) && ReferenceEquals(latest, sequences)
                ? null : "the Harbor restarted since, and its earlier outbox is gone";
        }

        private void KeepExit(string harborId, HarborExited exited, bool ownerChecked, string unconfirmed, Exception reason)
        {
            DropUnsupportedContext(harborId, exited);
            _UnstoredExits[exited.JobId] = new HarborUnstoredExit(harborId, exited, ownerChecked);
            _Logging.Warn(_Header + "could not store the exit of job " + exited.JobId + " of harbor " + harborId + ", and nothing confirms it to the Harbor (" + unconfirmed
                + "); keeping the exit in memory and writing it again until it is stored: " + reason.Message);
            EnsureSweepLoop();
        }

        private async Task<int> StoreKeptExitsAsync(CancellationToken token)
        {
            int stored = 0;
            foreach (KeyValuePair<string, HarborUnstoredExit> kept in _UnstoredExits)
            {
                HarborUnstoredExit exit = kept.Value;
                try
                {
                    if (Metrics != null)
                    {
                        if (!exit.OwnerChecked && !await Metrics.JobRecords.IsOwnedByHarborAsync(exit.HarborId, kept.Key, token).ConfigureAwait(false))
                        {
                            _UnstoredExits.TryRemove(kept);
                            _Logging.Warn(_Header + "ignored the exit of job " + kept.Key + " from Harbor " + exit.HarborId + " because it does not own the referenced job");
                            continue;
                        }

                        _Connections.TryGetValue(exit.HarborId, out HarborConnection? connection);
                        await Metrics.JobRecords.StoreExitOnceAsync(exit.HarborId, connection?.TenantId, exit.Exited, token).ConfigureAwait(false);
                    }
                }
                catch (Exception e) when (!(e is OperationCanceledException && token.IsCancellationRequested))
                {
                    _Logging.Warn(_Header + "the exit of job " + kept.Key + " of harbor " + exit.HarborId + " still cannot be stored: " + e.Message);
                    continue;
                }

                if (!_UnstoredExits.TryRemove(kept)) continue;
                _Logging.Info(_Header + "stored the kept exit of job " + kept.Key + " of harbor " + exit.HarborId);
                try
                {
                    await CompleteExitAsync(exit.Exited, token).ConfigureAwait(false);
                }
                catch (Exception e) when (!(e is OperationCanceledException && token.IsCancellationRequested))
                {
                    _Logging.Warn(_Header + "listener of job " + kept.Key + " failed on its exit: " + e.Message);
                }

                stored++;
            }

            return stored;
        }

        private static bool IsReplayedJobSequence(HarborJobSequenceState? state, long sequence)
        {
            if (state == null) return false;
            lock (state) return sequence <= state.LastSequence;
        }

        // The message is handled, and the end of a job in it is stored: count it as received and tell a Harbor without heartbeats.
        private async Task AcceptJobMessageAsync(string harborId, HarborJobSequenceState? state, HarborMessage message, CancellationToken token)
        {
            if (!message.OutboxSequence.HasValue) return;
            if (state != null)
            {
                lock (state) state.LastSequence = Math.Max(state.LastSequence, message.OutboxSequence.Value);
            }

            await ConfirmJobMessagesAsync(harborId, state, token).ConfigureAwait(false);
        }

        // A confirmation that is lost costs nothing: the next one, or the next handshake, carries the same or a higher sequence.
        // Nothing is sent when the Harbor restarted since: the open link then belongs to another outbox.
        private async Task ConfirmJobMessagesAsync(string harborId, HarborJobSequenceState? state, CancellationToken token)
        {
            if (!_Connections.TryGetValue(harborId, out HarborConnection? connection) || !connection.SendsJobAcks || !ReferenceEquals(connection.JobSequences, state)) return;
            long? sequence = LastJobSequence(state);
            if (!sequence.HasValue) return;
            try
            {
                await connection.SendAsync(new HarborJobAck { LastJobSequence = sequence.Value }, token).ConfigureAwait(false);
            }
            catch (Exception e) when (!(e is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Debug(_Header + "could not confirm job messages of harbor " + harborId + ": " + e.Message);
            }
        }

        private static long? LastJobSequence(HarborJobSequenceState? state)
        {
            if (state == null) return null;
            lock (state) return state.LastSequence;
        }

        // From here on a stop that was sent can no longer be taken back. A withdrawal that runs now began while the job was still
        // listed: it ends first, so that the row and the listener agree on whether the stop stands.
        private async Task NoteExitArrivedAsync(string jobId, CancellationToken token)
        {
            Task? withdrawal;
            lock (_StopLock)
            {
                if (!_PendingStops.TryGetValue(jobId, out HarborPendingStop? stop)) return;
                stop.ExitArrived = true;
                withdrawal = stop.Withdrawal?.Task;
            }

            if (withdrawal != null) await withdrawal.WaitAsync(token).ConfigureAwait(false);
        }

        // Whether the job still runs although the Harbor had its chance to stop it. Called under the stop lock.
        private bool OutlivedStop(string? harborId, string jobId, HarborPendingStop stop)
        {
            // The Harbor's list of running jobs may be older than an exit that is here and waits for the database.
            if (stop.ExitArrived || _UnstoredExits.ContainsKey(jobId)) return false;
            if (harborId == null || !_Connections.TryGetValue(harborId, out HarborConnection? connection) || !connection.HasJob(jobId)) return false;
            if (!stop.SentUtc.HasValue || !ReferenceEquals(connection, stop.SentOver)) return true;
            DateTime due = stop.SentUtc.Value.AddMilliseconds(_StopGraceMs);
            // The list of running jobs is as old as the last heartbeat. A link without heartbeats never sends a newer one.
            return _Clock() >= due && (connection.HeartbeatIntervalMs == 0 || connection.LastHeartbeatUtc >= due);
        }

        // Register a caller that waits for the job's exit, once a withdrawal that runs now has ended.
        private async Task<HarborPendingStop> AwaitStopAsync(string harborId, string jobId, CancellationToken token)
        {
            while (true)
            {
                Task withdrawal;
                lock (_StopLock)
                {
                    if (!_JobOwners.TryGetValue(jobId, out string? owner) || owner != harborId)
                        throw new InvalidOperationException("Cannot confirm stop: the Harbor does not own this tracked job.");
                    if (!_PendingStops.TryGetValue(jobId, out HarborPendingStop? stop))
                    {
                        stop = new HarborPendingStop();
                        _PendingStops[jobId] = stop;
                    }

                    if (stop.Withdrawal == null)
                    {
                        stop.Waiters++;
                        return stop;
                    }

                    withdrawal = stop.Withdrawal.Task;
                }

                await withdrawal.WaitAsync(token).ConfigureAwait(false);
            }
        }

        // Unregister a caller. True when the exit arrived while it was registered: then it is this caller's to act on.
        private bool LeaveStop(string jobId, HarborPendingStop stop)
        {
            lock (_StopLock)
            {
                stop.Waiters--;
                if (stop.ExitClaimed) return true;
                if (stop.Waiters == 0 && !stop.IntentNoted && _PendingStops.TryGetValue(jobId, out HarborPendingStop? current) && ReferenceEquals(current, stop))
                    _PendingStops.Remove(jobId);
                return false;
            }
        }

        private async Task SendStopAsync(string harborId, string jobId, HarborPendingStop stop, CancellationToken token)
        {
            if (!_Connections.TryGetValue(harborId, out HarborConnection? connection)) throw NoLinkForStop();
            bool sent = false;
            try
            {
                await connection.SendAsync(new HarborKillRequest { JobId = jobId, GracefulTimeoutMs = _StopGraceMs }, token).ConfigureAwait(false);
                sent = true;
            }
            catch (Exception e) when (!(e is OperationCanceledException))
            {
                throw new HarborStopNotSentException("Cannot confirm stop: the request could not be sent to Harbor " + Describe(harborId) + ": " + e.Message, e);
            }
            catch (OperationCanceledException)
            {
                // Given up in the middle: the Harbor may have it.
                sent = true;
                throw;
            }
            finally
            {
                if (sent)
                {
                    lock (_StopLock)
                    {
                        stop.Sent = true;
                        stop.SentUtc = _Clock();
                        stop.SentOver = connection;
                    }
                }
            }
        }

        private static HarborStopNotSentException NoLinkForStop()
        {
            return new HarborStopNotSentException("Cannot confirm stop: Harbor is disconnected. Reconnect the Harbor before recovery.");
        }

        private void ForgetStop(string jobId)
        {
            lock (_StopLock) _PendingStops.Remove(jobId);
        }

        private void ForgetJob(string jobId)
        {
            if (String.IsNullOrEmpty(jobId)) return;
            _JobOwners.TryRemove(jobId, out string? _);
            _StartedJobs.TryRemove(jobId, out byte _);
            _VanishedSince.TryRemove(jobId, out DateTime _);
            _RestoredSince.TryRemove(jobId, out DateTime _);
            HeldJobs?.Forget(jobId);
        }

        private void TrackReportedJobs(string harborId, List<string> liveJobIds, DateTime now)
        {
            HashSet<string> live = new HashSet<string>(liveJobIds ?? new List<string>(), StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> owner in _JobOwners)
            {
                if (!String.Equals(owner.Value, harborId, StringComparison.Ordinal)) continue;

                // A job that has not reported its start may not be in the Harbor's live set yet; the launch's start timeout
                // covers one that never starts.
                if (!_StartedJobs.ContainsKey(owner.Key)) continue;
                // Its exit is here and waits for the database: it ended, it did not vanish.
                if (_UnstoredExits.ContainsKey(owner.Key)) continue;
                if (live.Contains(owner.Key))
                {
                    _VanishedSince.TryRemove(owner.Key, out DateTime _);
                    _RestoredSince.TryRemove(owner.Key, out DateTime _);
                }
                else _VanishedSince.TryAdd(owner.Key, now);
            }
        }

        private async Task<int> ReportVanishedJobsAsync(DateTime now, CancellationToken token)
        {
            int reported = 0;
            foreach (KeyValuePair<string, DateTime> vanished in _VanishedSince)
            {
                if (now - vanished.Value < _VanishedJobGrace || _UnstoredExits.ContainsKey(vanished.Key)) continue;
                if (!_VanishedSince.TryRemove(new KeyValuePair<string, DateTime>(vanished.Key, vanished.Value))) continue;

                string jobId = vanished.Key;
                _JobOwners.TryGetValue(jobId, out string? harborId);
                ForgetJob(jobId);
                if (!_JobListeners.TryRemove(jobId, out IHarborJobListener? listener)) continue;

                _Logging.Warn(_Header + "harbor " + (harborId ?? "(unknown)") + " no longer runs job " + jobId
                    + " and its exit did not arrive within " + (int)_VanishedJobGrace.TotalSeconds + "s; reporting it as failed");
                if (Metrics != null) await Metrics.JobRecords.RecordLostAsync(jobId, token).ConfigureAwait(false);
                try
                {
                    listener!.OnFailed("Harbor " + Describe(harborId ?? String.Empty) + " no longer runs job " + jobId
                        + " (it ended while the link to the Harbor was down, and its exit was not reported).");
                }
                catch (Exception e)
                {
                    _Logging.Warn(_Header + "listener of vanished job " + jobId + " failed: " + e.Message);
                }

                ForgetStop(jobId);

                reported++;
            }

            return reported;
        }

        private async Task<bool> DropLinkAsync(string harborId, HarborConnection connection, CancellationToken token)
        {
            if (!_Connections.TryRemove(new KeyValuePair<string, HarborConnection>(harborId, connection))) return false;
            _UnlinkedUtc[harborId] = _Clock();
            int failed = FailPendingRequests(harborId);
            _Logging.Info(_Header + "harbor " + harborId + " link dropped as dead" + (failed > 0 ? "; failed " + failed + " pending request(s)" : ""));
            try { connection.CloseLink?.Invoke(); }
            catch (Exception e) { _Logging.Debug(_Header + "closing the dead link of harbor " + harborId + " failed: " + e.Message); }
            await _Harbors.MarkConnectionAsync(harborId, HarborConnectionStatusEnum.Disconnected, false, token).ConfigureAwait(false);
            if (Metrics != null) await Metrics.OnLinkClosedAsync(harborId, token).ConfigureAwait(false);
            return true;
        }

        private void EnsureSweepLoop()
        {
            if (SweepInterval <= TimeSpan.Zero) return;
            if (Interlocked.CompareExchange(ref _SweepRunning, 1, 0) != 0) return;
            _ = Task.Run(SweepLoopAsync);
        }

        private async Task SweepLoopAsync()
        {
            while (true)
            {
                TimeSpan interval = SweepInterval;
                if (interval <= TimeSpan.Zero)
                {
                    Interlocked.Exchange(ref _SweepRunning, 0);
                    return;
                }

                await Task.Delay(interval).ConfigureAwait(false);
                try
                {
                    await SweepAsync(CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception e)
                {
                    _Logging.Warn(_Header + "harbor link sweep failed: " + e.Message);
                }

                // The loop runs only while there is something to watch, and starts again with the next link.
                if (IsIdle())
                {
                    Interlocked.Exchange(ref _SweepRunning, 0);
                    if (IsIdle() || Interlocked.CompareExchange(ref _SweepRunning, 1, 0) != 0) return;
                }
            }
        }

        private bool IsIdle()
        {
            return _Connections.IsEmpty && _VanishedSince.IsEmpty && _UnstoredExits.IsEmpty;
        }

        private static List<Harbor> FilterCandidates(List<Harbor> all, string? tenantId, bool restrictToOwner, string? ownerUserId)
        {
            List<Harbor> candidates = new List<Harbor>();
            foreach (Harbor harbor in all)
            {
                bool shared = String.IsNullOrEmpty(harbor.TenantId);
                bool sameTenant = !String.IsNullOrEmpty(tenantId) && String.Equals(harbor.TenantId, tenantId, StringComparison.Ordinal);
                if (!(String.IsNullOrEmpty(tenantId) || shared || sameTenant)) continue;
                if (restrictToOwner && !String.Equals(harbor.UserId, ownerUserId, StringComparison.Ordinal)) continue;
                candidates.Add(harbor);
            }

            return candidates;
        }

        private void NotifyLinked(string harborId)
        {
            Action<string>? linked = OnLinked;
            if (linked == null) return;
            _ = Task.Run(async () =>
            {
                // Let the acknowledgement reach the Harbor before anything is asked of it.
                await Task.Delay(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
                try
                {
                    linked(harborId);
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "the link handler for harbor " + harborId + " failed: " + ex.Message);
                }
            });
        }

        private static HashSet<AgentRuntimeEnum> ReadPromptRuntimes(List<HarborCapability>? capabilities)
        {
            HashSet<AgentRuntimeEnum> runtimes = new HashSet<AgentRuntimeEnum>();
            if (capabilities == null) return runtimes;
            foreach (HarborCapability capability in capabilities)
            {
                if (capability == null || !capability.Available || !String.Equals(capability.Name, HarborProtocol.CliPermissionPromptCapability, StringComparison.OrdinalIgnoreCase)) continue;
                if (String.IsNullOrWhiteSpace(capability.Detail)) continue;
                foreach (string name in capability.Detail!.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (Enum.TryParse<AgentRuntimeEnum>(name, true, out AgentRuntimeEnum runtime) && runtime != AgentRuntimeEnum.ApiEndpoint) runtimes.Add(runtime);
                }
            }

            return runtimes;
        }

        private static bool HasAvailableCapability(List<HarborCapability>? capabilities, string name)
        {
            if (capabilities == null) return false;
            foreach (HarborCapability capability in capabilities)
                if (capability != null && capability.Available && String.Equals(capability.Name, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private HarborConnection RequireRuntimeLoginHost(string harborId)
        {
            if (!_Connections.TryGetValue(harborId, out HarborConnection? connection))
                throw new InvalidOperationException("Harbor " + harborId + " is not connected; its runtime logins are unavailable until it reconnects.");
            if (!HarborCapabilityFlags.Supports(connection!.Capabilities, HarborCapabilityFlags.RuntimeLogins))
                throw new InvalidOperationException("Harbor " + harborId + " does not support runtime logins (capability '" + HarborCapabilityFlags.RuntimeLogins + "'); update it.");
            return connection;
        }

        private HarborConnection RequireDockHost(string harborId)
        {
            if (!_Connections.TryGetValue(harborId, out HarborConnection? connection))
                throw new InvalidOperationException("Harbor " + harborId + " is not connected.");
            if (!connection!.HostsDocks)
                throw new InvalidOperationException("Harbor " + harborId + " does not create mission docks on its host (it predates Harbor-side docks); update it.");
            return connection;
        }

        // Nobody waits for the command any more: the Harbor stops it, or never starts it when it is still queued. The message has
        // the kind of a probe's cancellation, which a Harbor that cannot cancel a command ignores.
        private async Task CancelCommandAsync(string harborId, HarborConnection connection, string requestId)
        {
            try
            {
                using CancellationTokenSource limit = new CancellationTokenSource(_CancelSendTimeoutMs);
                await connection.SendAsync(new HarborGitRequest { RequestId = Guid.NewGuid().ToString("N"), Kind = HostCommandKindEnum.UsageProbe, CancelsRequestId = requestId }, limit.Token).ConfigureAwait(false);
            }
            catch (Exception e)
            {
                _Logging.Warn(_Header + "could not cancel command " + requestId + " on Harbor " + harborId + ": " + e.ToString());
            }
        }

        private async Task<TResult?> SendAndWaitAsync<TResult>(
            string harborId,
            HarborConnection connection,
            HarborMessage request,
            string requestId,
            ConcurrentDictionary<string, TaskCompletionSource<TResult>> pending,
            int timeoutMs,
            CancellationToken token) where TResult : class
        {
            TaskCompletionSource<TResult> completion = new TaskCompletionSource<TResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            pending[requestId] = completion;
            _PendingOwners[requestId] = harborId;

            try
            {
                await connection.SendAsync(request, token).ConfigureAwait(false);

                if (timeoutMs < 1)
                    return await completion.Task.WaitAsync(token).ConfigureAwait(false);

                Task delay = Task.Delay(timeoutMs, token);
                Task finished = await Task.WhenAny(completion.Task, delay).ConfigureAwait(false);
                if (finished == completion.Task)
                    return await completion.Task.ConfigureAwait(false);

                token.ThrowIfCancellationRequested();
                return null;
            }
            finally
            {
                pending.TryRemove(requestId, out TaskCompletionSource<TResult>? _);
                _PendingOwners.TryRemove(requestId, out string? _);
            }
        }

        private int FailPendingRequests(string harborId)
        {
            int failed = 0;
            foreach (KeyValuePair<string, string> owner in _PendingOwners)
            {
                if (!String.Equals(owner.Value, harborId, StringComparison.Ordinal)) continue;
                InvalidOperationException reason = new InvalidOperationException("Harbor " + harborId + " disconnected before replying to request " + owner.Key + ".");
                if (_PendingGit.TryGetValue(owner.Key, out TaskCompletionSource<HarborGitResult>? git) && git.TrySetException(reason)) failed++;
                if (_PendingDeferredLaunch.TryGetValue(owner.Key, out TaskCompletionSource<HarborDeferredLaunchAck>? deferred) && deferred.TrySetException(reason)) failed++;
                if (_PendingDock.TryGetValue(owner.Key, out TaskCompletionSource<HarborDockResult>? dock) && dock.TrySetException(reason)) failed++;
                if (_PendingFile.TryGetValue(owner.Key, out TaskCompletionSource<HarborFileResult>? file) && file.TrySetException(reason)) failed++;
                if (_PendingLoginSecret.TryGetValue(owner.Key, out TaskCompletionSource<HarborRuntimeLoginSetSecretResult>? secret) && secret.TrySetException(reason)) failed++;
                if (_PendingLoginCleanup.TryGetValue(owner.Key, out TaskCompletionSource<HarborRuntimeLoginCleanupResult>? cleanup) && cleanup.TrySetException(reason)) failed++;
                if (_PendingRuntimeLogin.TryGetValue(owner.Key, out TaskCompletionSource<HarborRuntimeLoginReply>? login) && login.TrySetException(reason)) failed++;
                if (_PendingRelease.TryGetValue(owner.Key, out TaskCompletionSource<HarborReleaseResult>? release) && release.TrySetException(reason)) failed++;
                if (_PendingRegistryProbe.TryGetValue(owner.Key, out TaskCompletionSource<HarborRegistryProbeResult>? probe) && probe.TrySetException(reason)) failed++;
                if (_PendingCommitCheck.TryGetValue(owner.Key, out TaskCompletionSource<HarborCommitCheckResult>? commit) && commit.TrySetException(reason)) failed++;
            }
            return failed;
        }

        #endregion
    }
}
