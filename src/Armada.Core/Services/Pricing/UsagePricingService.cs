namespace Armada.Core.Services.Pricing
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// The Weathertop rate catalog and usage pricing (ArmadaSettings.Weathertop). While enabled it fetches the rate cards
    /// (GET /v1/rates, every provider, deprecated models included) on start and then every RefreshIntervalMinutes, and
    /// fetches a model's rate history (GET .../history) the first time a record older than the model's current rate is
    /// priced. A failed refresh keeps the last good catalog (state Stale) and is retried after at most five minutes. While
    /// disabled it makes no request and holds no rates. Settings changes apply through <see cref="Reconfigure"/>: enabling
    /// starts fetching, disabling stops and clears the cache, and a BaseUrl change drops the cache and refetches. Usage is
    /// never sent anywhere: cost is computed locally from the rates.
    /// </summary>
    public class UsagePricingService : IUsageCostEstimator, IDisposable
    {
        #region Public-Members

        /// <summary>
        /// Whether pricing is enabled.
        /// </summary>
        public bool Enabled => _Settings.Enabled;

        /// <summary>
        /// The settings object this service reads (held by reference; changes apply on <see cref="Reconfigure"/>).
        /// </summary>
        public WeathertopSettings Settings => _Settings;

        #endregion

        #region Private-Members

        private const string _Header = "[UsagePricingService] ";
        private const int _MaxHistoryFetchesPerPrepare = 25;
        private const int _HistoryParallelism = 4;
        private static readonly TimeSpan _FailureRetry = TimeSpan.FromMinutes(5);

        private readonly WeathertopSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly HttpMessageHandler? _Handler;
        private readonly object _Lock = new object();
        private readonly SemaphoreSlim _Wake = new SemaphoreSlim(0, 1);
        private readonly SemaphoreSlim _RefreshGate = new SemaphoreSlim(1, 1);
        private readonly CancellationTokenSource _Stop = new CancellationTokenSource();
        private readonly ConcurrentDictionary<string, List<PricingRateVersion>> _History = new ConcurrentDictionary<string, List<PricingRateVersion>>(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, DateTime> _HistoryFailures = new ConcurrentDictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        private PricingCatalog? _Catalog = null;
        private string? _AppliedBaseUrl = null;
        private DateTime? _LastAttemptUtc = null;
        private string? _LastError = null;
        private DateTime _NextRefreshUtc = DateTime.MinValue;
        private Task? _Loop = null;
        private long _Generation = 0;
        private bool _Disposed = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate. Nothing is fetched until <see cref="Start"/> (or <see cref="RefreshNowAsync"/>) runs.
        /// </summary>
        /// <param name="settings">Weathertop settings, held by reference.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="handler">Optional HTTP message handler (tests use a stub); null uses the default handler.</param>
        /// <exception cref="ArgumentNullException">Thrown when settings or logging is null.</exception>
        public UsagePricingService(WeathertopSettings settings, LoggingModule logging, HttpMessageHandler? handler = null)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Handler = handler;
            _AppliedBaseUrl = settings.Enabled ? settings.BaseUrl : null;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Start the background refresh loop. Calling it again does nothing.
        /// </summary>
        public void Start()
        {
            lock (_Lock)
            {
                if (_Disposed || _Loop != null) return;
                _Loop = Task.Run(() => LoopAsync(_Stop.Token));
            }
        }

        /// <summary>
        /// Apply the current settings: disabled clears the catalog and history, a new BaseUrl drops them and refetches,
        /// enabling fetches now, and a new interval reschedules the next refresh.
        /// </summary>
        public void Reconfigure()
        {
            lock (_Lock)
            {
                if (!_Settings.Enabled)
                {
                    if (_AppliedBaseUrl != null) _Logging.Info(_Header + "Weathertop pricing disabled; rate cache cleared");
                    ClearLocked();
                    _AppliedBaseUrl = null;
                }
                else if (!String.Equals(_AppliedBaseUrl, _Settings.BaseUrl, StringComparison.Ordinal))
                {
                    _Logging.Info(_Header + "Weathertop pricing enabled with " + _Settings.BaseUrl);
                    ClearLocked();
                    _AppliedBaseUrl = _Settings.BaseUrl;
                    _NextRefreshUtc = DateTime.MinValue;
                }
                else if (_LastAttemptUtc.HasValue)
                {
                    _NextRefreshUtc = _LastAttemptUtc.Value.AddMinutes(_Settings.RefreshIntervalMinutes);
                }
            }

            WakeLoop();
        }

        /// <summary>
        /// Refresh the rate cards now (when enabled) and return the status. A failure is reported in the status, not thrown.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Status after the attempt.</returns>
        public async Task<UsagePricingStatus> RefreshNowAsync(CancellationToken token = default)
        {
            if (_Settings.Enabled) await RefreshAsync(token).ConfigureAwait(false);
            return Status();
        }

        /// <summary>
        /// Current status of the catalog.
        /// </summary>
        /// <returns>Status.</returns>
        public UsagePricingStatus Status()
        {
            lock (_Lock)
            {
                UsagePricingStatus status = new UsagePricingStatus();
                status.Enabled = _Settings.Enabled;
                status.BaseUrl = _Settings.BaseUrl;
                status.RefreshIntervalMinutes = _Settings.RefreshIntervalMinutes;
                status.State = StateLocked();
                if (!_Settings.Enabled) return status;
                status.LastAttemptUtc = _LastAttemptUtc;
                status.LastSuccessUtc = _Catalog?.RetrievedUtc;
                status.LastError = _LastError;
                status.AsOf = _Catalog?.AsOf;
                status.ProviderCount = _Catalog?.Providers.Count ?? 0;
                status.ModelCount = _Catalog?.ModelCount ?? 0;
                status.HistoryModelCount = _History.Count;
                return status;
            }
        }

        /// <inheritdoc />
        public UsagePricingAttribution Attribution()
        {
            lock (_Lock)
            {
                string state = StateLocked();
                return new UsagePricingAttribution
                {
                    SourceUrl = _Settings.BaseUrl,
                    State = state == "Disabled" ? "Pending" : state,
                    RetrievedUtc = _Catalog?.RetrievedUtc,
                    AsOf = _Catalog?.AsOf
                };
            }
        }

        /// <inheritdoc />
        public async Task PrepareAsync(IReadOnlyList<TokenUsageRecord> records, CancellationToken token = default)
        {
            if (!_Settings.Enabled || records == null || records.Count == 0) return;
            PricingCatalog? catalog;
            string baseUrl;
            long generation;
            lock (_Lock)
            {
                catalog = _Catalog;
                baseUrl = _Settings.BaseUrl;
                generation = _Generation;
            }

            if (catalog == null) return;

            Dictionary<string, PricingModelEntry> needed = new Dictionary<string, PricingModelEntry>(StringComparer.OrdinalIgnoreCase);
            DateTime now = DateTime.UtcNow;
            foreach (TokenUsageRecord record in records)
            {
                if (record == null) continue;
                string? provider = PricingProviderResolver.Resolve(record.Provider, record.Runtime, record.Model, catalog.Providers);
                if (provider == null) continue;
                PricingModelEntry? entry = catalog.Find(provider, record.Model, out PricingModelMatch? _);
                if (entry == null || entry.Current.Covers(record.CreatedUtc)) continue;
                string key = HistoryKey(entry);
                if (_History.ContainsKey(key) || needed.ContainsKey(key)) continue;
                if (_HistoryFailures.TryGetValue(key, out DateTime failedUtc) && now - failedUtc < _FailureRetry) continue;
                needed[key] = entry;
                if (needed.Count >= _MaxHistoryFetchesPerPrepare) break;
            }

            if (needed.Count == 0) return;

            using (CancellationTokenSource bounded = CancellationTokenSource.CreateLinkedTokenSource(token, _Stop.Token))
            using (WeathertopClient client = new WeathertopClient(baseUrl, _Settings.RequestTimeoutSeconds, _Handler))
            using (SemaphoreSlim parallel = new SemaphoreSlim(_HistoryParallelism, _HistoryParallelism))
            {
                bounded.CancelAfter(TimeSpan.FromSeconds(_Settings.RequestTimeoutSeconds * 2));
                List<Task> fetches = new List<Task>();
                foreach (KeyValuePair<string, PricingModelEntry> pair in needed)
                    fetches.Add(FetchHistoryAsync(client, parallel, pair.Key, pair.Value, generation, bounded.Token));
                await Task.WhenAll(fetches).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public RecordCostEstimate Estimate(TokenUsageRecord record)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));
            RecordCostEstimate estimate = new RecordCostEstimate();
            if (record.ReportedCost.HasValue && String.Equals(record.CostCurrency, "USD", StringComparison.Ordinal)
                && record.ReportedCost.Value >= 0 && record.ReportedCost.Value < 1e12)
            {
                estimate.ReportedUsd = (decimal)record.ReportedCost.Value;
            }

            PricingCatalog? catalog;
            lock (_Lock) catalog = _Settings.Enabled ? _Catalog : null;
            if (catalog == null)
            {
                estimate.UnpricedReason = "CatalogUnavailable";
                return estimate;
            }

            string? provider = PricingProviderResolver.Resolve(record.Provider, record.Runtime, record.Model, catalog.Providers);
            estimate.Provider = provider;
            if (provider == null)
            {
                estimate.UnpricedReason = "UnknownProvider";
                return estimate;
            }

            PricingModelEntry? entry = catalog.Find(provider, record.Model, out PricingModelMatch? match);
            if (entry == null)
            {
                estimate.UnpricedReason = "UnknownModel";
                return estimate;
            }

            estimate.MatchedModel = entry.Model;
            estimate.Rule = match?.Rule;
            PricingRateVersion? version = SelectVersion(entry, record.CreatedUtc);
            if (version == null)
            {
                estimate.UnpricedReason = "NoRateForDate";
                return estimate;
            }

            decimal? cost = TokenCostCalculator.Calculate(record.InputTokens, record.OutputTokens, record.CachedTokens, version, out string? reason);
            estimate.EstimatedCost = cost;
            estimate.UnpricedReason = reason;
            return estimate;
        }

        /// <summary>
        /// Install a catalog directly (tests and tools); the history cache is cleared.
        /// </summary>
        /// <param name="catalog">Catalog, or null to clear.</param>
        public void SetCatalog(PricingCatalog? catalog)
        {
            lock (_Lock)
            {
                ClearLocked();
                _Catalog = catalog;
                if (catalog != null) _AppliedBaseUrl = _Settings.BaseUrl;
            }
        }

        /// <summary>
        /// Stop the refresh loop.
        /// </summary>
        public void Dispose()
        {
            Task? loop;
            lock (_Lock)
            {
                if (_Disposed) return;
                _Disposed = true;
                loop = _Loop;
            }

            try { _Stop.Cancel(); } catch (ObjectDisposedException) { }
            try { loop?.Wait(TimeSpan.FromSeconds(5)); } catch (AggregateException) { }
            _Stop.Dispose();
            _Wake.Dispose();
            _RefreshGate.Dispose();
        }

        #endregion

        #region Private-Methods

        private async Task LoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                TimeSpan wait = Timeout.InfiniteTimeSpan;
                try
                {
                    bool due;
                    lock (_Lock) due = _Settings.Enabled && DateTime.UtcNow >= _NextRefreshUtc;
                    if (due) await RefreshAsync(token).ConfigureAwait(false);
                    lock (_Lock)
                    {
                        if (_Settings.Enabled)
                        {
                            TimeSpan untilNext = _NextRefreshUtc - DateTime.UtcNow;
                            wait = untilNext < TimeSpan.FromSeconds(1) ? TimeSpan.FromSeconds(1) : untilNext;
                        }
                    }

                    await _Wake.WaitAsync(wait, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    return;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "refresh loop error: " + ex.Message);
                    try { await Task.Delay(TimeSpan.FromSeconds(5), token).ConfigureAwait(false); } catch (OperationCanceledException) { return; }
                }
            }
        }

        private async Task RefreshAsync(CancellationToken token)
        {
            await _RefreshGate.WaitAsync(token).ConfigureAwait(false);
            try
            {
                string baseUrl;
                long generation;
                lock (_Lock)
                {
                    if (!_Settings.Enabled) return;
                    baseUrl = _Settings.BaseUrl;
                    generation = _Generation;
                    _AppliedBaseUrl = baseUrl;
                }

                DateTime attemptUtc = DateTime.UtcNow;
                try
                {
                    WeathertopRateCardList rates;
                    using (WeathertopClient client = new WeathertopClient(baseUrl, _Settings.RequestTimeoutSeconds, _Handler))
                        rates = await client.GetRatesAsync(token).ConfigureAwait(false);
                    PricingCatalog catalog = PricingCatalog.FromRates(rates, DateTime.UtcNow);
                    lock (_Lock)
                    {
                        if (generation != _Generation || !_Settings.Enabled) return;
                        _Catalog = catalog;
                        _LastAttemptUtc = attemptUtc;
                        _LastError = null;
                        _NextRefreshUtc = attemptUtc.AddMinutes(_Settings.RefreshIntervalMinutes);
                    }

                    _Logging.Debug(_Header + "rate cards refreshed from " + baseUrl + ": " + catalog.ModelCount + " models, " + catalog.Providers.Count + " providers");
                }
                catch (WeathertopRequestException ex)
                {
                    lock (_Lock)
                    {
                        if (generation != _Generation || !_Settings.Enabled) return;
                        _LastAttemptUtc = attemptUtc;
                        _LastError = ex.Message;
                        TimeSpan retry = TimeSpan.FromMinutes(Math.Min(_Settings.RefreshIntervalMinutes, _FailureRetry.TotalMinutes));
                        _NextRefreshUtc = attemptUtc.Add(retry);
                    }

                    _Logging.Warn(_Header + "rate card refresh failed; keeping the last good rates: " + ex.Message);
                }
            }
            finally
            {
                _RefreshGate.Release();
            }
        }

        private async Task FetchHistoryAsync(WeathertopClient client, SemaphoreSlim parallel, string key, PricingModelEntry entry, long generation, CancellationToken token)
        {
            try
            {
                await parallel.WaitAsync(token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            try
            {
                WeathertopModelHistory history = await client.GetHistoryAsync(entry.Provider, entry.Model, token).ConfigureAwait(false);
                List<PricingRateVersion> versions = history.Versions.Where(v => v != null).Select(PricingRateVersion.FromWeathertop).ToList();
                lock (_Lock)
                {
                    if (generation != _Generation || !_Settings.Enabled) return;
                    _History[key] = versions;
                    _HistoryFailures.TryRemove(key, out DateTime _);
                }
            }
            catch (WeathertopRequestException ex)
            {
                _HistoryFailures[key] = DateTime.UtcNow;
                _Logging.Debug(_Header + "rate history unavailable for " + key + ": " + ex.Message);
            }
            catch (OperationCanceledException)
            {
                _HistoryFailures[key] = DateTime.UtcNow;
            }
            finally
            {
                parallel.Release();
            }
        }

        private PricingRateVersion? SelectVersion(PricingModelEntry entry, DateTime createdUtc)
        {
            if (entry.Current.Covers(createdUtc)) return entry.Current;
            if (!_History.TryGetValue(HistoryKey(entry), out List<PricingRateVersion>? versions)) return null;
            for (int i = versions.Count - 1; i >= 0; i--)
                if (versions[i].Covers(createdUtc)) return versions[i];
            return null;
        }

        private static string HistoryKey(PricingModelEntry entry)
        {
            return entry.Provider + "/" + entry.Model;
        }

        private string StateLocked()
        {
            if (!_Settings.Enabled) return "Disabled";
            if (_Catalog == null) return _LastError == null ? "Pending" : "Error";
            return _LastError == null ? "Ready" : "Stale";
        }

        private void ClearLocked()
        {
            _Generation++;
            _Catalog = null;
            _LastError = null;
            _LastAttemptUtc = null;
            _History.Clear();
            _HistoryFailures.Clear();
        }

        private void WakeLoop()
        {
            try
            {
                if (_Wake.CurrentCount == 0) _Wake.Release();
            }
            catch (SemaphoreFullException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
        }

        #endregion
    }
}
