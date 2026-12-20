namespace Armada.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Runtimes.Logins;
    using Avalonia.Threading;

    /// <summary>
    /// This computer's harness logins for the Logins tab and the tray warning (ML-10.2): discovery and probing here (the
    /// default location of each installed harness and the directories under the managed root), joined with the Admiral's
    /// records of the logins it tracks on this Harbor when the Admiral can be asked. Rescans on the RuntimeLogins verify
    /// interval and on request; carries out Verify, Sign in (a terminal on this desktop) and Adopt. Raises
    /// <see cref="Changed"/> on the UI thread. Never reads or shows a credential.
    /// </summary>
    public class HarborLoginMonitor
    {
        #region Public-Members

        /// <summary>
        /// Raised on the UI thread when the entries, the scan state or the warning change.
        /// </summary>
        public event EventHandler? Changed;

        /// <summary>
        /// The logins found at the last scan, ordered by harness. Replace-only: read it, do not edit it.
        /// </summary>
        public List<RuntimeLoginLocalEntry> Entries { get; private set; } = new List<RuntimeLoginLocalEntry>();

        /// <summary>
        /// When the last scan finished, or null before the first.
        /// </summary>
        public DateTime? LastScanUtc { get; private set; } = null;

        /// <summary>
        /// True while a scan runs.
        /// </summary>
        public bool Scanning { get; private set; } = false;

        /// <summary>
        /// Why the Admiral's view of this Harbor's logins is missing from the last scan, or null when it is included.
        /// </summary>
        public string? AdmiralNote { get; private set; } = null;

        /// <summary>
        /// Why the last scan failed, or null.
        /// </summary>
        public string? ScanError { get; private set; } = null;

        /// <summary>
        /// The tray warning (see <see cref="RuntimeLoginLocalInventory.SignedOutWarning"/>), or null.
        /// </summary>
        public string? Warning { get; private set; } = null;

        /// <summary>
        /// Whether the Admiral's view was part of the last scan, so Adopt and Admiral-side Verify can be offered.
        /// </summary>
        public bool AdmiralAvailable => LastScanUtc.HasValue && AdmiralNote == null;

        /// <summary>
        /// The 5-hour and weekly usage the Admiral reported for the logins it tracks on this Harbor, by login ID, from the
        /// last scan. Replace-only: read it, do not edit it.
        /// </summary>
        public Dictionary<string, RuntimeLoginUsageSummary> Usage { get; private set; } = new Dictionary<string, RuntimeLoginUsageSummary>(StringComparer.Ordinal);

        #endregion

        #region Private-Members

        private const int _FirstScanDelayMs = 15000;
        private const int _AdmiralPageSize = 500;
        private const int _AdmiralMaxPages = 10;

        private const string _NeedsPerson = "sign in to the Admiral first.";
        private readonly HarborSession _Session;
        private readonly RuntimeLoginHostOperations _Operations;
        private readonly RuntimeLoginLocalInventory _Inventory;
        private readonly RuntimeLoginTerminalLauncher _Terminal;
        private readonly SemaphoreSlim _ScanLock = new SemaphoreSlim(1, 1);
        private DispatcherTimer? _Timer = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate. Applies the Harbor's RuntimeLogins settings to this process's login planner.
        /// </summary>
        /// <param name="session">Harbor session.</param>
        /// <exception cref="ArgumentNullException">session is null.</exception>
        public HarborLoginMonitor(HarborSession session)
        {
            _Session = session ?? throw new ArgumentNullException(nameof(session));
            RuntimeLoginHost.Configure(_Session.Settings.RuntimeLogins, HarborAppSettings.LoginDataDirectory());
            _Operations = new RuntimeLoginHostOperations();
            _Inventory = new RuntimeLoginLocalInventory(_Operations);
            _Terminal = new RuntimeLoginTerminalLauncher(_Operations, Path.Combine(HarborAppSettings.SettingsDirectory(), "launchers"));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Start the periodic scan: once shortly after startup, then every RuntimeLogins.VerifyIntervalMinutes. Nothing is
        /// scheduled when RuntimeLogins.VerificationEnabled is false; the tab still scans when shown or refreshed.
        /// </summary>
        public void Start()
        {
            if (_Timer != null) return;
            if (!_Session.Settings.RuntimeLogins.VerificationEnabled) return;
            _Timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(_Session.Settings.RuntimeLogins.VerifyIntervalMinutes) };
            _Timer.Tick += (sender, args) => _ = RefreshAsync();
            _Timer.Start();
            DispatcherTimer.RunOnce(() => _ = RefreshAsync(), TimeSpan.FromMilliseconds(_FirstScanDelayMs));
        }

        /// <summary>
        /// Scan now: discover and probe on this computer, and read the Admiral's records when it can be asked. A scan
        /// already running is not repeated.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task RefreshAsync(CancellationToken token = default)
        {
            if (!await _ScanLock.WaitAsync(0, token).ConfigureAwait(true)) return;
            try
            {
                Scanning = true;
                RaiseChanged();
                HarborAdmiralLogins admiral = await ReadAdmiralAsync(token).ConfigureAwait(true);
                string? managedRoot = _Session.Settings.RuntimeLogins.ManagedRoot;
                int timeout = _Session.Settings.RuntimeLogins.ProbeTimeoutSeconds;
                try
                {
                    List<RuntimeLoginLocalEntry> entries = await Task.Run(() => _Inventory.ScanAsync(managedRoot, admiral.Logins, timeout, token), token).ConfigureAwait(true);
                    Entries = entries;
                    ScanError = null;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException)
                {
                    ScanError = HarborText.T("Could not scan this computer's logins: {{error}}", "error", ex.Message);
                }

                AdmiralNote = admiral.Note;
                Usage = UsageOf(admiral.Logins);
                LastScanUtc = DateTime.UtcNow;
                Warning = RuntimeLoginLocalInventory.SignedOutWarning(Entries);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                Scanning = false;
                _ScanLock.Release();
                RaiseChanged();
            }
        }

        /// <summary>
        /// Verify one login: probe it on this computer, and ask the Admiral to record a fresh verification when it tracks
        /// the login.
        /// </summary>
        /// <param name="entry">The login.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A sentence for the operator.</returns>
        /// <exception cref="ArgumentNullException">entry is null.</exception>
        public async Task<string> VerifyAsync(RuntimeLoginLocalEntry entry, CancellationToken token = default)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            int timeout = _Session.Settings.RuntimeLogins.ProbeTimeoutSeconds;
            await Task.Run(() => _Inventory.ProbeAsync(entry, timeout, token), token).ConfigureAwait(true);
            string result = HarborText.T("{{runtime}} {{login}}: {{status}}.", "runtime", RuntimeLoginLocalInventory.RuntimeName(entry.Runtime), "login", entry.Label, "status", HarborLoginText.Status(entry.Status));

            if (entry.IsTracked)
            {
                using (ArmadaClient? client = await PersonClientAsync().ConfigureAwait(true))
                {
                    if (client == null)
                    {
                        result += " " + HarborText.T("The Admiral did not record it: {{reason}}", "reason", HarborText.T(_NeedsPerson));
                    }
                    else
                    {
                        try
                        {
                            RuntimeLogin? verified = await client.RuntimeLogins.VerifyAsync(entry.LoginId!, token).ConfigureAwait(true);
                            if (verified != null)
                            {
                                entry.AdmiralStatus = verified.Status;
                                entry.AdmiralStatusDetail = verified.StatusDetail;
                                result += " " + HarborText.T("The Admiral recorded it.");
                            }
                        }
                        catch (ArmadaApiException ex)
                        {
                            result += " " + HarborText.T("The Admiral did not record it: {{reason}}", "reason", HarborLoginText.ApiError(ex, _Session.IsAdmiralLocal));
                        }
                    }
                }
            }

            Warning = RuntimeLoginLocalInventory.SignedOutWarning(Entries);
            RaiseChanged();
            return result;
        }

        /// <summary>
        /// Open a terminal on this desktop that runs the login's sign-in command in its directory.
        /// </summary>
        /// <param name="entry">The login.</param>
        /// <returns>What happened.</returns>
        /// <exception cref="ArgumentNullException">entry is null.</exception>
        public RuntimeLoginTerminalOutcome OpenSignIn(RuntimeLoginLocalEntry entry)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            return _Terminal.OpenSignIn(entry.Runtime, entry.Name, entry.Mode, entry.ConfigDirectory);
        }

        /// <summary>
        /// Ask the Admiral to track an untracked login on this Harbor (in place, never moved) and verify it, then rescan.
        /// </summary>
        /// <param name="entry">The login.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A sentence for the operator.</returns>
        /// <exception cref="ArgumentNullException">entry is null.</exception>
        public async Task<string> AdoptAsync(RuntimeLoginLocalEntry entry, CancellationToken token = default)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            if (entry.IsTracked) return HarborText.T("The Admiral already tracks this login.");

            RuntimeLoginAdoptRequest request = new RuntimeLoginAdoptRequest
            {
                Name = HarborLoginText.AdoptName(entry),
                Runtime = entry.Runtime,
                HarborId = _Session.Settings.HarborId,
                Mode = entry.Mode,
                ConfigDirectory = entry.Mode == RuntimeLoginModeEnum.HostDefault ? null : entry.ConfigDirectory
            };

            string result;
            using (ArmadaClient? client = await PersonClientAsync().ConfigureAwait(true))
            {
                if (client == null) return HarborText.T("Could not adopt the login: {{reason}}", "reason", HarborText.T(_NeedsPerson));
                try
                {
                    RuntimeLogin? adopted = await client.RuntimeLogins.AdoptAsync(request, token).ConfigureAwait(true);
                    result = adopted == null
                        ? HarborText.T("The Admiral did not answer the adopt request.")
                        : HarborText.T("The Admiral now tracks {{runtime}} login {{name}} ({{id}}).", "runtime", RuntimeLoginLocalInventory.RuntimeName(adopted.Runtime), "name", adopted.Name, "id", adopted.Id);
                }
                catch (ArmadaApiException ex)
                {
                    return HarborText.T("Could not adopt the login: {{reason}}", "reason", HarborLoginText.ApiError(ex, _Session.IsAdmiralLocal));
                }
            }

            await RefreshAsync(token).ConfigureAwait(true);
            return result;
        }

        /// <summary>
        /// Show a fixed state instead of scanning: the entries, the Admiral's usage by login ID, when the last scan
        /// finished, why the Admiral's view is missing, why the scan failed, and whether a scan is running. For
        /// screenshots (scripts/harbor/logins-capture) and tests; nothing on this computer is probed.
        /// </summary>
        /// <param name="entries">Entries, ordered by harness.</param>
        /// <param name="usage">Usage by login ID, or null for none.</param>
        /// <param name="lastScanUtc">When the shown scan finished, or null before the first.</param>
        /// <param name="admiralNote">Why the Admiral's view is missing, or null when included.</param>
        /// <param name="scanError">Why the scan failed, or null.</param>
        /// <param name="scanning">True to show a scan in progress.</param>
        /// <exception cref="ArgumentNullException">entries is null.</exception>
        public void ShowState(List<RuntimeLoginLocalEntry> entries, Dictionary<string, RuntimeLoginUsageSummary>? usage, DateTime? lastScanUtc, string? admiralNote, string? scanError, bool scanning)
        {
            Entries = entries ?? throw new ArgumentNullException(nameof(entries));
            Usage = usage ?? new Dictionary<string, RuntimeLoginUsageSummary>(StringComparer.Ordinal);
            LastScanUtc = lastScanUtc;
            AdmiralNote = admiralNote;
            ScanError = scanError;
            Scanning = scanning;
            Warning = RuntimeLoginLocalInventory.SignedOutWarning(Entries);
            RaiseChanged();
        }

        #endregion

        #region Private-Methods

        // A Harbor credential may not change logins, so these two run as the person, who is asked to sign in when needed.
        private async Task<ArmadaClient?> PersonClientAsync()
        {
            await HarborSignInDialog.EnsureAsync(_Session.Window, _Session.Person).ConfigureAwait(true);
            return _Session.Person.CreateClient();
        }

        private static Dictionary<string, RuntimeLoginUsageSummary> UsageOf(List<RuntimeLogin>? logins)
        {
            Dictionary<string, RuntimeLoginUsageSummary> usage = new Dictionary<string, RuntimeLoginUsageSummary>(StringComparer.Ordinal);
            foreach (RuntimeLogin login in logins ?? new List<RuntimeLogin>())
            {
                if (login.Usage != null && login.Usage.SnapshotCount > 0) usage[login.Id] = login.Usage;
            }

            return usage;
        }

        private async Task<HarborAdmiralLogins> ReadAdmiralAsync(CancellationToken token)
        {
            HarborAdmiralLogins result = new HarborAdmiralLogins();
            using (ArmadaClient? client = _Session.CreateClient(10000))
            {
                if (client == null)
                {
                    result.Note = HarborText.T("The Admiral address is not a ws:// or wss:// address, so only this computer's view is shown.");
                    return result;
                }

                List<RuntimeLogin> logins = new List<RuntimeLogin>();
                try
                {
                    RuntimeLoginQuery query = new RuntimeLoginQuery { HarborId = _Session.Settings.HarborId, MaxResults = _AdmiralPageSize, IncludeUsage = true };
                    for (int page = 1; page <= _AdmiralMaxPages; page++)
                    {
                        EnumerationResult<RuntimeLogin>? found = await client.RuntimeLogins.EnumerateAsync(query, token).ConfigureAwait(true);
                        if (found == null) break;
                        logins.AddRange(found.Objects);
                        if (!query.MoveNext(found)) break;
                    }
                }
                catch (ArmadaApiException ex)
                {
                    result.Note = HarborText.T("The Admiral's records are not shown: {{reason}}", "reason", HarborLoginText.ApiError(ex, _Session.IsAdmiralLocal));
                    return result;
                }

                result.Logins = logins;
                return result;
            }
        }

        private void RaiseChanged()
        {
            if (Dispatcher.UIThread.CheckAccess()) Changed?.Invoke(this, EventArgs.Empty);
            else Dispatcher.UIThread.Post(() => Changed?.Invoke(this, EventArgs.Empty));
        }

        #endregion
    }
}
