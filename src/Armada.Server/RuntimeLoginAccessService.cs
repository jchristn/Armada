namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;

    /// <summary>
    /// Caller-scoped runtime login access shared by REST, MCP and WebSocket (ML-6.1 to ML-6.4). A global administrator
    /// sees every tenant; everyone else sees only their own tenant's logins, and a login of another tenant is not found.
    /// Account emails are rendered per <c>RuntimeLogins.IdentityDisplay</c>, and no response carries an API key. Host-side
    /// operations (verify, sign-in, discover, adopt, import) run through <see cref="Operations"/>; when none is registered
    /// they throw <see cref="RuntimeLoginOperationsUnavailableException"/>. Thread safe when the services are.
    /// </summary>
    public class RuntimeLoginAccessService
    {
        #region Public-Members

        /// <summary>
        /// Host-side login operations, or null when this Admiral has none (verify, sign-in, discover, adopt and import
        /// then answer 503 or Unavailable).
        /// </summary>
        public IRuntimeLoginOperations? Operations { get; set; } = null;

        /// <summary>
        /// Login service used for configuration and binding.
        /// </summary>
        public RuntimeLoginService Logins => _Logins;

        /// <summary>
        /// Most logins a <see cref="RuntimeLoginSortEnum.Usage"/> sort reads and ranks in one request (it orders every
        /// login that matches the filters before paging). Default 10,000, minimum 1, maximum 100,000. A larger match is
        /// a 400 asking for narrower filters.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside 1 to 100,000.</exception>
        public int UsageSortLimit
        {
            get => _UsageSortLimit;
            set
            {
                if (value < 1 || value > 100000) throw new ArgumentOutOfRangeException(nameof(UsageSortLimit), "UsageSortLimit must be 1 to 100000.");
                _UsageSortLimit = value;
            }
        }

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly RuntimeLoginService _Logins;
        private readonly ArmadaSettings _Settings;
        private readonly UsageAccessService? _Usage;
        private const int _UsageBatch = 100;
        private const int _UsageMaxPages = 50;
        private const int _UsageSortReadPage = 1000;
        private int _UsageSortLimit = 10000;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logins">Runtime login service.</param>
        /// <param name="settings">Server settings (identity display, expiry warning window).</param>
        /// <param name="operations">Host-side operations, or null.</param>
        /// <param name="usage">Caller-scoped usage access for the usage read model, or null (usage then reads empty).</param>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
        public RuntimeLoginAccessService(DatabaseDriver database, RuntimeLoginService logins, ArmadaSettings settings, IRuntimeLoginOperations? operations = null, UsageAccessService? usage = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logins = logins ?? throw new ArgumentNullException(nameof(logins));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Operations = operations;
            _Usage = usage;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The tenant scope for a caller: null for a global administrator (every tenant), otherwise the caller's tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <returns>The tenant id, or null for every tenant.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="caller"/> is null.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is not authenticated or has no tenant.</exception>
        public static string? ScopeOf(AuthContext caller)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (!caller.IsAuthenticated) throw new UnauthorizedAccessException("Authentication required.");
            if (caller.IsAdmin) return null;
            if (String.IsNullOrEmpty(caller.TenantId)) throw new UnauthorizedAccessException("A tenant is required.");
            return caller.TenantId;
        }

        /// <summary>
        /// One page of the caller's logins.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">Paging and filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page; account emails per the identity display setting.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a filter is invalid.</exception>
        public async Task<EnumerationResult<RuntimeLogin>> EnumerateAsync(AuthContext caller, RuntimeLoginEnumerateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            string? tenant = ScopeOf(caller);
            if (request.PageNumber < 1 || request.PageSize < 1 || request.PageSize > 1000) throw new ArgumentException("pageNumber must be positive and pageSize must be 1..1000.");
            RuntimeLoginFilter filter = request.ToFilter();
            System.Diagnostics.Stopwatch timer = System.Diagnostics.Stopwatch.StartNew();
            EnumerationResult<RuntimeLogin> page = filter.SortBy == RuntimeLoginSortEnum.Usage
                ? await EnumerateByUsageAsync(caller, tenant, request, filter, token).ConfigureAwait(false)
                : await _Logins.EnumerateAsync(tenant, request, filter, token).ConfigureAwait(false);
            Dictionary<string, string> hosts = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (RuntimeLogin login in page.Objects) await RenderAsync(login, hosts, token).ConfigureAwait(false);
            if (request.IncludeUsage && filter.SortBy != RuntimeLoginSortEnum.Usage) await AttachUsageAsync(caller, page.Objects, token).ConfigureAwait(false);
            if (!request.IncludeUsage) foreach (RuntimeLogin login in page.Objects) login.Usage = null;
            page.TotalMs = Math.Round(timer.Elapsed.TotalMilliseconds, 2);
            return page;
        }

        /// <summary>
        /// The summary of every login in the caller's scope that matches the filters (UX2-21): counts by status, harness
        /// and host, the logins that need attention (most urgent first, at most <see cref="RuntimeLoginOverview.MaxAttention"/>
        /// named), and the active login closest to its weekly and to its five-hour limit. Paging and sort fields of the
        /// request are ignored. Reads at most <see cref="UsageSortLimit"/> logins.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">Filters (runtime, harborId, admiralHostOnly, status, name, accountEmail, active), or null for every login.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The summary; account emails per the identity display setting.</returns>
        /// <exception cref="ArgumentException">Thrown when a filter is invalid or more than <see cref="UsageSortLimit"/> logins match.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is not authenticated or has no tenant.</exception>
        public async Task<RuntimeLoginOverview> SummaryAsync(AuthContext caller, RuntimeLoginEnumerateRequest? request, CancellationToken token = default)
        {
            string? tenant = ScopeOf(caller);
            request ??= new RuntimeLoginEnumerateRequest();
            RuntimeLoginFilter filter = request.ToFilter();
            System.Diagnostics.Stopwatch timer = System.Diagnostics.Stopwatch.StartNew();
            List<RuntimeLogin> all = await ReadAllAsync(tenant, request, filter, "The runtime login summary", token).ConfigureAwait(false);
            await AttachUsageAsync(caller, all, token).ConfigureAwait(false);
            Dictionary<string, string> hosts = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string harborId in all.Where(l => !String.IsNullOrEmpty(l.HarborId)).Select(l => l.HarborId!).Distinct(StringComparer.Ordinal))
                hosts[harborId] = await HostNameAsync(harborId, token).ConfigureAwait(false);
            RuntimeLoginOverviewBuilder builder = new RuntimeLoginOverviewBuilder
            {
                IdentityDisplay = _Settings.RuntimeLogins.IdentityDisplay,
                ExpiryWarningDays = _Settings.RuntimeLogins.ExpiryWarningDays
            };
            RuntimeLoginOverview overview = builder.Build(all, hosts, DateTime.UtcNow);
            overview.TotalMs = Math.Round(timer.Elapsed.TotalMilliseconds, 2);
            return overview;
        }

        /// <summary>
        /// Read one login.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The login.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the login does not exist in the caller's scope.</exception>
        public async Task<RuntimeLogin> ReadAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            return await RenderAsync(await RequireAsync(caller, id, token).ConfigureAwait(false), null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Create a login in the caller's tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">Login configuration.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The created login.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the configuration is invalid.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when the name is taken for the host and runtime.</exception>
        /// <exception cref="RuntimeLoginOperationsUnavailableException">Thrown when an API key is sent and no host can store it.</exception>
        public async Task<RuntimeLogin> CreateAsync(AuthContext caller, RuntimeLoginRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            ScopeOf(caller);
            if (request.ApiKey != null && _Logins.ApiKeyWriter == null) throw new RuntimeLoginOperationsUnavailableException("API key write");
            RuntimeLogin login = request.ToLogin(caller.TenantId, caller.UserId);
            RequireHarborWhenHosted(login.HarborId);
            await EnsureHarborVisibleAsync(caller, login.HarborId, token).ConfigureAwait(false);
            RuntimeLogin created = await _Logins.CreateAsync(login, token).ConfigureAwait(false);
            await PublishTelemetryAsync(token).ConfigureAwait(false);
            return await RenderAsync(created, null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Update a login. Null request fields keep the stored values.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Login id.</param>
        /// <param name="request">Changes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated login.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the login does not exist in the caller's scope.</exception>
        /// <exception cref="ArgumentException">Thrown when the configuration is invalid.</exception>
        /// <exception cref="RuntimeLoginMismatchException">Thrown when the runtime or host changes while captains are bound.</exception>
        /// <exception cref="RuntimeLoginBusyException">Thrown when a change needs the login idle and missions are running.</exception>
        /// <exception cref="RuntimeLoginOperationsUnavailableException">Thrown when an API key is sent and no host can store it.</exception>
        public async Task<RuntimeLogin> UpdateAsync(AuthContext caller, string id, RuntimeLoginRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.ApiKey != null && _Logins.ApiKeyWriter == null) throw new RuntimeLoginOperationsUnavailableException("API key write");
            RuntimeLogin existing = await RequireAsync(caller, id, token).ConfigureAwait(false);
            request.ApplyTo(existing);
            RequireHarborWhenHosted(existing.HarborId);
            await EnsureHarborVisibleAsync(caller, existing.HarborId, token).ConfigureAwait(false);
            RuntimeLogin updated = await _Logins.UpdateAsync(ScopeOf(caller), existing, token).ConfigureAwait(false);
            await PublishTelemetryAsync(token).ConfigureAwait(false);
            return await RenderAsync(updated, null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Replace a login's API key. The key goes to the login's host; only the preview comes back.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Login id.</param>
        /// <param name="apiKey">The new key.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Whether a key is stored and its preview.</returns>
        /// <exception cref="ArgumentException">Thrown when the key is empty or the login is not an API key login.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the login does not exist in the caller's scope.</exception>
        /// <exception cref="RuntimeLoginBusyException">Thrown when missions are running on the login.</exception>
        /// <exception cref="RuntimeLoginOperationsUnavailableException">Thrown when no host can store the key.</exception>
        public async Task<RuntimeLoginApiKeyResult> SetApiKeyAsync(AuthContext caller, string id, string? apiKey, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(apiKey)) throw new ArgumentException("apiKey is required.", nameof(apiKey));
            if (_Logins.ApiKeyWriter == null) throw new RuntimeLoginOperationsUnavailableException("API key write");
            RuntimeLogin existing = await RequireAsync(caller, id, token).ConfigureAwait(false);
            RequireHarborWhenHosted(existing.HarborId);
            if (existing.Mode != RuntimeLoginModeEnum.ApiKey)
                throw new ArgumentException("Runtime login " + existing.Id + " uses mode " + existing.Mode + "; set Mode to ApiKey before storing a key.", nameof(apiKey));
            existing.ApiKeyInput = apiKey;
            RuntimeLogin updated = await _Logins.UpdateAsync(ScopeOf(caller), existing, token).ConfigureAwait(false);
            return new RuntimeLoginApiKeyResult { LoginId = updated.Id, HasApiKey = updated.HasApiKey, ApiKeyPreview = updated.ApiKeyPreview, ApiKeyUpdatedUtc = updated.ApiKeyUpdatedUtc };
        }

        /// <summary>
        /// Delete a login, moving its captains to a replacement or unbinding them.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Login id.</param>
        /// <param name="options">Replacement or unbind, or null for neither.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The delete outcome.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the login does not exist in the caller's scope.</exception>
        /// <exception cref="ArgumentException">Thrown when the options are invalid.</exception>
        /// <exception cref="RuntimeLoginInUseException">Thrown when captains are bound and neither option is given.</exception>
        /// <exception cref="RuntimeLoginMismatchException">Thrown when the replacement does not fit the captains.</exception>
        public async Task<RuntimeLoginDeleteResult> DeleteAsync(AuthContext caller, string id, RuntimeLoginDeleteOptions? options, CancellationToken token = default)
        {
            RuntimeLogin existing = await RequireAsync(caller, id, token).ConfigureAwait(false);
            RuntimeLoginDeleteResult result = await _Logins.DeleteAsync(ScopeOf(caller), existing.Id, options, token).ConfigureAwait(false);
            await PublishTelemetryAsync(token).ConfigureAwait(false);
            return result;
        }

        /// <summary>
        /// Drain a login: stop new admissions on it (it becomes inactive, so admission holds new missions on it with
        /// <c>LoginInactive</c>) and report the missions still running. Idempotent: an inactive login is only reported.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The drain state.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the login does not exist in the caller's scope.</exception>
        public async Task<RuntimeLoginDrainResult> DrainAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            RuntimeLogin existing = await RequireAsync(caller, id, token).ConfigureAwait(false);
            bool changed = false;
            if (existing.Active)
            {
                existing.Active = false;
                existing = await _Logins.UpdateAsync(ScopeOf(caller), existing, token).ConfigureAwait(false);
                await PublishTelemetryAsync(token).ConfigureAwait(false);
                changed = true;
            }
            List<Captain> bound = await _Logins.EnumerateCaptainsAsync(existing.TenantId, existing.Id, token).ConfigureAwait(false);
            List<string> running = bound.SelectMany(c => c.ActiveMissionIds ?? new List<string>()).Distinct(StringComparer.Ordinal).ToList();
            return new RuntimeLoginDrainResult
            {
                LoginId = existing.Id,
                Active = existing.Active,
                Changed = changed,
                RunningMissionIds = running.Take(CollectionLimits.MaxLinkedIds).ToList(),
                RunningMissionCount = running.Count,
                Idle = running.Count == 0,
                CheckedUtc = DateTime.UtcNow
            };
        }

        /// <summary>
        /// One page of the captains bound to a login, ordered by name.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Login id.</param>
        /// <param name="pageNumber">One-based page.</param>
        /// <param name="pageSize">Page size, 1 to 1000.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page; each captain carries its login summary.</returns>
        /// <exception cref="ArgumentException">Thrown when paging is out of range.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the login does not exist in the caller's scope.</exception>
        public async Task<EnumerationResult<Captain>> CaptainsAsync(AuthContext caller, string id, int pageNumber = 1, int pageSize = 25, CancellationToken token = default)
        {
            if (pageNumber < 1 || pageSize < 1 || pageSize > 1000) throw new ArgumentException("pageNumber must be positive and pageSize must be 1..1000.");
            RuntimeLogin login = await RequireAsync(caller, id, token).ConfigureAwait(false);
            List<Captain> bound = await _Logins.EnumerateCaptainsAsync(login.TenantId, login.Id, token).ConfigureAwait(false);
            if (!caller.IsAdmin && !caller.IsTenantAdmin) bound = bound.Where(c => String.Equals(c.UserId, caller.UserId, StringComparison.Ordinal)).ToList();
            List<Captain> objects = bound.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList();
            RuntimeLoginSummary summary = RuntimeLoginSummary.From(login, _Settings.RuntimeLogins.IdentityDisplay, await HostNameAsync(login.HarborId, token).ConfigureAwait(false));
            foreach (Captain captain in objects) captain.Login = summary;
            return EnumerationResult<Captain>.Create(new EnumerationQuery { PageNumber = pageNumber, PageSize = pageSize }, objects, bound.Count);
        }

        /// <summary>
        /// Usage read model for a login: the latest snapshot of each account observed under this login. A snapshot is
        /// attributed to the login it was captured under, so usage a captain reported while bound to another login never
        /// appears here, and a login nothing was captured under yet has no snapshots (Unknown usage).
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The usage view, empty when nothing was captured under the login.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the login does not exist in the caller's scope.</exception>
        public async Task<RuntimeLoginUsage> UsageAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            RuntimeLogin login = await RequireAsync(caller, id, token).ConfigureAwait(false);
            List<Captain> bound = await _Logins.EnumerateCaptainsAsync(login.TenantId, login.Id, token).ConfigureAwait(false);
            if (!caller.IsAdmin && !caller.IsTenantAdmin) bound = bound.Where(c => String.Equals(c.UserId, caller.UserId, StringComparison.Ordinal)).ToList();
            RuntimeLoginUsage usage = new RuntimeLoginUsage { LoginId = login.Id };
            usage.CaptainIds = bound.Select(c => c.Id).Take(RuntimeLoginUsage.MaxCaptains).ToList();
            if (_Usage == null || String.IsNullOrEmpty(login.TenantId)) return usage;
            UsageQuery query = new UsageQuery { TenantId = login.TenantId, PageNumber = 1, PageSize = 100, SortBy = "updated", SortDirection = "descending" };
            HashSet<string> loginIds = new HashSet<string>(StringComparer.Ordinal) { login.Id };
            EnumerationResult<UsageSnapshotView> latest = await _Usage.LatestAsync(caller, query, loginIds).ConfigureAwait(false);
            usage.Snapshots = latest.Objects.Take(RuntimeLoginUsage.MaxCaptains).ToList();
            return usage;
        }

        /// <summary>
        /// Attach the compact usage summary to each login: one latest-usage read per tenant on the page, matched to each
        /// login by the login its snapshots were captured under, never through the captains bound to it now (a captain's
        /// earlier snapshots belong to the login it was bound to then). A login with no captured usage gets an Unknown
        /// summary.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="logins">Logins to annotate (already scoped to the caller).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task AttachUsageAsync(AuthContext caller, List<RuntimeLogin> logins, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(logins);
            RuntimeLoginUsageSummaryBuilder builder = new RuntimeLoginUsageSummaryBuilder { ComfortableHeadroomPercent = _Settings.EffectiveUsageSelection.ComfortableHeadroomPercent };
            Dictionary<string, List<UsageSnapshotView>> snapshotsByLogin = new Dictionary<string, List<UsageSnapshotView>>(StringComparer.Ordinal);
            if (_Usage != null)
            {
                foreach (IGrouping<string, RuntimeLogin> tenant in logins.Where(l => !String.IsNullOrEmpty(l.TenantId)).GroupBy(l => l.TenantId!, StringComparer.Ordinal))
                {
                    HashSet<string> loginIds = new HashSet<string>(tenant.Select(l => l.Id), StringComparer.Ordinal);
                    // The usage read returns at most 100 rows per page.
                    Dictionary<string, UsageSnapshotView> found = new Dictionary<string, UsageSnapshotView>(StringComparer.Ordinal);
                    for (int pageNumber = 1; pageNumber <= _UsageMaxPages; pageNumber++)
                    {
                        token.ThrowIfCancellationRequested();
                        UsageQuery query = new UsageQuery { TenantId = tenant.Key, PageNumber = pageNumber, PageSize = _UsageBatch, SortBy = "updated", SortDirection = "descending" };
                        EnumerationResult<UsageSnapshotView> latest = await _Usage.LatestAsync(caller, query, loginIds).ConfigureAwait(false);
                        foreach (UsageSnapshotView view in latest.Objects) found[view.AccountId ?? view.Id ?? Guid.NewGuid().ToString("N")] = view;
                        if (pageNumber >= latest.TotalPages) break;
                    }

                    foreach (UsageSnapshotView view in found.Values)
                    {
                        if (view.LoginId == null) continue;
                        if (!snapshotsByLogin.TryGetValue(view.LoginId, out List<UsageSnapshotView>? attributed))
                        {
                            attributed = new List<UsageSnapshotView>();
                            snapshotsByLogin[view.LoginId] = attributed;
                        }
                        attributed.Add(view);
                    }
                }
            }

            foreach (RuntimeLogin login in logins)
            {
                List<UsageSnapshotView> mine = snapshotsByLogin.TryGetValue(login.Id, out List<UsageSnapshotView>? attributed) ? attributed : new List<UsageSnapshotView>();
                login.Usage = builder.Build(mine);
            }
        }

        /// <summary>
        /// Probe a login on its host now.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The login with its observed status.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the login does not exist in the caller's scope.</exception>
        /// <exception cref="RuntimeLoginOperationsUnavailableException">Thrown when no host-side operations are registered.</exception>
        public async Task<RuntimeLogin> VerifyAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            RuntimeLogin login = await RequireAsync(caller, id, token).ConfigureAwait(false);
            RequireHarborWhenHosted(login.HarborId);
            IRuntimeLoginOperations operations = Operations ?? throw new RuntimeLoginOperationsUnavailableException("verify");
            RuntimeLogin verified;
            try
            {
                verified = await operations.VerifyAsync(ScopeOf(caller), login.Id, token).ConfigureAwait(false);
            }
            catch (Exception) when (!token.IsCancellationRequested)
            {
                RuntimeLoginTelemetry.Verification(login.Runtime, "Error");
                throw;
            }
            RuntimeLoginTelemetry.Verification(verified.Runtime, verified.Status.ToString());
            await PublishTelemetryAsync(token).ConfigureAwait(false);
            return await RenderAsync(verified, null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Sign-in guidance for a login on its host.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The commands per shell and notes.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the login does not exist in the caller's scope.</exception>
        /// <exception cref="RuntimeLoginOperationsUnavailableException">Thrown when no host-side operations are registered.</exception>
        public async Task<RuntimeLoginSignIn> GetSignInAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            RuntimeLogin login = await RequireAsync(caller, id, token).ConfigureAwait(false);
            RequireHarborWhenHosted(login.HarborId);
            IRuntimeLoginOperations operations = Operations ?? throw new RuntimeLoginOperationsUnavailableException("sign-in");
            return await operations.GetSignInAsync(ScopeOf(caller), login.Id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Open a terminal on the login's host desktop that runs its sign-in command.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Whether a terminal opened, and the command to run by hand when it did not.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the login does not exist in the caller's scope.</exception>
        /// <exception cref="RuntimeLoginOperationsUnavailableException">Thrown when no host-side operations are registered.</exception>
        /// <exception cref="NotSupportedException">Thrown when the login's host cannot open a sign-in terminal.</exception>
        /// <exception cref="ArgumentException">Thrown when the login uses an API key and needs no sign-in.</exception>
        public async Task<RuntimeLoginTerminalResult> OpenTerminalAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            RuntimeLogin login = await RequireAsync(caller, id, token).ConfigureAwait(false);
            RequireHarborWhenHosted(login.HarborId);
            IRuntimeLoginOperations operations = Operations ?? throw new RuntimeLoginOperationsUnavailableException("open a sign-in terminal");
            return await operations.OpenTerminalAsync(ScopeOf(caller), login.Id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Find login locations on a host that Armada does not track yet.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="harborId">Harbor to inspect, or null for the Admiral host.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The candidates.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the Harbor is not in the caller's scope.</exception>
        /// <exception cref="RuntimeLoginOperationsUnavailableException">Thrown when no host-side operations are registered.</exception>
        public async Task<RuntimeLoginDiscoveryResult> DiscoverAsync(AuthContext caller, string? harborId, CancellationToken token = default)
        {
            string? tenant = ScopeOf(caller);
            string? harbor = String.IsNullOrWhiteSpace(harborId) ? null : harborId.Trim();
            RequireHarborWhenHosted(harbor);
            await EnsureHarborVisibleAsync(caller, harbor, token).ConfigureAwait(false);
            IRuntimeLoginOperations operations = Operations ?? throw new RuntimeLoginOperationsUnavailableException("discover");
            List<RuntimeLoginCandidate> candidates = await operations.DiscoverAsync(tenant, harbor, token).ConfigureAwait(false) ?? new List<RuntimeLoginCandidate>();
            foreach (RuntimeLoginCandidate candidate in candidates)
                candidate.AccountEmail = RuntimeLoginIdentityMask.Display(candidate.AccountEmail, _Settings.RuntimeLogins.IdentityDisplay);
            return new RuntimeLoginDiscoveryResult { HarborId = harbor, Candidates = candidates.Take(CollectionLimits.MaxConfigItems).ToList() };
        }

        /// <summary>
        /// Track a discovered login and verify it.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">Adoption request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The new login.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the request is invalid.</exception>
        /// <exception cref="RuntimeLoginOperationsUnavailableException">Thrown when no host-side operations are registered.</exception>
        public async Task<RuntimeLogin> AdoptAsync(AuthContext caller, RuntimeLoginAdoptRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            ScopeOf(caller);
            if (String.IsNullOrWhiteSpace(request.Name)) throw new ArgumentException("Name is required.", nameof(request));
            RequireHarborWhenHosted(String.IsNullOrWhiteSpace(request.HarborId) ? null : request.HarborId);
            await EnsureHarborVisibleAsync(caller, request.HarborId, token).ConfigureAwait(false);
            IRuntimeLoginOperations operations = Operations ?? throw new RuntimeLoginOperationsUnavailableException("adopt");
            // Adopted logins belong to the caller's own tenant, also for a global administrator.
            RuntimeLogin adopted = await operations.AdoptAsync(caller.TenantId, request, token).ConfigureAwait(false);
            await PublishTelemetryAsync(token).ConfigureAwait(false);
            return await RenderAsync(adopted, null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Copy the current login or a credential file into a login's directory on its host, then verify.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Login id.</param>
        /// <param name="request">Import request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The login with its observed status.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the request is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the login does not exist in the caller's scope.</exception>
        /// <exception cref="RuntimeLoginBusyException">Thrown when missions are running on the login.</exception>
        /// <exception cref="RuntimeLoginOperationsUnavailableException">Thrown when no host-side operations are registered.</exception>
        public async Task<RuntimeLogin> ImportAsync(AuthContext caller, string id, RuntimeLoginImportRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            RuntimeLogin login = await RequireAsync(caller, id, token).ConfigureAwait(false);
            RequireHarborWhenHosted(login.HarborId);
            IRuntimeLoginOperations operations = Operations ?? throw new RuntimeLoginOperationsUnavailableException("import");
            RuntimeLogin imported = await operations.ImportAsync(ScopeOf(caller), login.Id, request, token).ConfigureAwait(false);
            await PublishTelemetryAsync(token).ConfigureAwait(false);
            return await RenderAsync(imported, null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Fill <see cref="Captain.Login"/> on captains that are bound to a login visible in the captain's tenant.
        /// </summary>
        /// <param name="captains">Captains to expand.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        public async Task ApplySummariesAsync(IEnumerable<Captain>? captains, CancellationToken token = default)
        {
            if (captains == null) return;
            Dictionary<string, RuntimeLoginSummary?> cache = new Dictionary<string, RuntimeLoginSummary?>(StringComparer.Ordinal);
            foreach (Captain captain in captains)
            {
                if (captain == null || String.IsNullOrEmpty(captain.LoginId)) continue;
                if (!cache.TryGetValue(captain.LoginId, out RuntimeLoginSummary? summary))
                {
                    RuntimeLogin? login = await _Database.RuntimeLogins.ReadAsync(captain.LoginId, token).ConfigureAwait(false);
                    summary = login == null || !String.Equals(login.TenantId, captain.TenantId, StringComparison.Ordinal)
                        ? null
                        : RuntimeLoginSummary.From(login, _Settings.RuntimeLogins.IdentityDisplay, await HostNameAsync(login.HarborId, token).ConfigureAwait(false));
                    cache[captain.LoginId] = summary;
                }
                captain.Login = summary;
            }
        }

        /// <summary>
        /// Login health across every tenant, counts only (ML-6.7).
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The health section.</returns>
        public async Task<RuntimeLoginHealth> HealthAsync(CancellationToken token = default)
        {
            List<RuntimeLogin> all = await _Database.RuntimeLogins.EnumerateAsync(null, token).ConfigureAwait(false);
            RuntimeLoginTelemetry.Publish(all);
            return BuildHealth(all, _Settings.RuntimeLogins.ExpiryWarningDays, DateTime.UtcNow);
        }

        /// <summary>
        /// Build the health section from a login population.
        /// </summary>
        /// <param name="logins">Logins.</param>
        /// <param name="expiryWarningDays">Days before expiry that count as expiring.</param>
        /// <param name="nowUtc">Current time.</param>
        /// <returns>The health section.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="logins"/> is null.</exception>
        public static RuntimeLoginHealth BuildHealth(IEnumerable<RuntimeLogin> logins, int expiryWarningDays, DateTime nowUtc)
        {
            ArgumentNullException.ThrowIfNull(logins);
            List<RuntimeLogin> active = logins.Where(l => l != null && l.Active).ToList();
            RuntimeLoginHealth health = new RuntimeLoginHealth { Total = active.Count };
            health.SignedOut = active.Count(l => l.Status == RuntimeLoginStatusEnum.SignedOut);
            health.Expired = active.Count(l => l.Status == RuntimeLoginStatusEnum.Expired);
            health.Unreachable = active.Count(l => l.Status == RuntimeLoginStatusEnum.Unreachable);
            health.Expiring = active.Count(l => l.Status == RuntimeLoginStatusEnum.SignedIn && l.LoginExpiresUtc.HasValue
                && l.LoginExpiresUtc.Value <= nowUtc.AddDays(Math.Max(0, expiryWarningDays)));
            List<string> parts = new List<string>();
            if (health.SignedOut > 0) parts.Add(health.SignedOut + " signed out");
            if (health.Expired > 0) parts.Add(health.Expired + " expired");
            if (health.Expiring > 0) parts.Add(health.Expiring + " expiring within " + expiryWarningDays + " day(s)");
            if (health.Unreachable > 0) parts.Add(health.Unreachable + " unreachable");
            if (parts.Count > 0)
            {
                health.Status = "Warning";
                health.Message = "Runtime logins need attention: " + String.Join(", ", parts) + ". Captains on other logins keep running.";
            }
            return health;
        }

        /// <summary>
        /// Publish the login population to the <c>armada_runtime_logins</c> gauge.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        public async Task PublishTelemetryAsync(CancellationToken token = default)
        {
            try
            {
                List<RuntimeLogin> all = await _Database.RuntimeLogins.EnumerateAsync(null, token).ConfigureAwait(false);
                RuntimeLoginTelemetry.Publish(all);
            }
            catch (Exception) when (!token.IsCancellationRequested)
            {
                // Telemetry is best effort and never fails a login operation.
            }
        }

        #endregion

        #region Private-Methods

        // A hosted Admiral (1.8.0) keeps no runtime logins on its own host: every login names the Harbor it belongs to.
        private void RequireHarborWhenHosted(string? harborId)
        {
            if (!String.IsNullOrWhiteSpace(harborId)) return;
            new HostedModePolicy(_Settings).EnsureAdmiralHostAllowed("A runtime login on the Admiral's host", "Choose the Harbor the login belongs to (HarborId).");
        }

        private async Task<RuntimeLogin> RequireAsync(AuthContext caller, string id, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentException("A runtime login id is required.", nameof(id));
            RuntimeLogin? login = await _Logins.ReadAsync(ScopeOf(caller), id.Trim(), token).ConfigureAwait(false);
            return login ?? throw new KeyNotFoundException("Runtime login " + id + " was not found.");
        }

        private async Task<RuntimeLogin> RenderAsync(RuntimeLogin login, Dictionary<string, string>? hosts, CancellationToken token)
        {
            RuntimeLoginIdentityMask.Apply(login, _Settings.RuntimeLogins.IdentityDisplay);
            string key = login.HarborId ?? String.Empty;
            if (hosts == null || !hosts.TryGetValue(key, out string? name))
            {
                name = await HostNameAsync(login.HarborId, token).ConfigureAwait(false);
                if (hosts != null) hosts[key] = name;
            }
            login.HostName = name;
            return login;
        }

        private async Task<EnumerationResult<RuntimeLogin>> EnumerateByUsageAsync(AuthContext caller, string? tenant, RuntimeLoginEnumerateRequest request, RuntimeLoginFilter filter, CancellationToken token)
        {
            // Usage is not a column: read every matching login in a stable order (name, then id), attach usage, rank, page.
            List<RuntimeLogin> all = await ReadAllAsync(tenant, request, filter, "sortBy Usage", token).ConfigureAwait(false);
            await AttachUsageAsync(caller, all, token).ConfigureAwait(false);
            List<RuntimeLogin> ordered = RuntimeLoginUsageOrder.Sort(all, request.Order != EnumerationOrderEnum.CreatedAscending);
            List<RuntimeLogin> objects = ordered.Skip(request.Offset).Take(request.PageSize).ToList();
            return EnumerationResult<RuntimeLogin>.Create(request, objects, ordered.Count);
        }

        private async Task<List<RuntimeLogin>> ReadAllAsync(string? tenant, RuntimeLoginEnumerateRequest request, RuntimeLoginFilter filter, string operation, CancellationToken token)
        {
            RuntimeLoginFilter readFilter = new RuntimeLoginFilter
            {
                Runtime = filter.Runtime, HarborId = filter.HarborId, AdmiralHostOnly = filter.AdmiralHostOnly, Status = filter.Status,
                Name = filter.Name, AccountEmail = filter.AccountEmail, Active = filter.Active, SortBy = RuntimeLoginSortEnum.Name
            };
            List<RuntimeLogin> all = new List<RuntimeLogin>();
            for (int pageNumber = 1; ; pageNumber++)
            {
                token.ThrowIfCancellationRequested();
                EnumerationQuery read = new EnumerationQuery
                {
                    PageNumber = pageNumber, PageSize = _UsageSortReadPage, Order = EnumerationOrderEnum.CreatedAscending,
                    CreatedAfter = request.CreatedAfter, CreatedBefore = request.CreatedBefore,
                    UpdatedAfter = request.UpdatedAfter, UpdatedBefore = request.UpdatedBefore, Status = request.Status
                };
                EnumerationResult<RuntimeLogin> chunk = await _Logins.EnumerateAsync(tenant, read, readFilter, token).ConfigureAwait(false);
                if (chunk.TotalRecords > _UsageSortLimit)
                    throw new ArgumentException(operation + " reads at most " + _UsageSortLimit + " logins and " + chunk.TotalRecords + " match; narrow the filters (runtime, harborId, status, name, active).");
                all.AddRange(chunk.Objects);
                if (chunk.Objects.Count < _UsageSortReadPage || pageNumber >= chunk.TotalPages) break;
            }
            return all;
        }

        internal async Task EnsureHarborVisibleAsync(AuthContext caller, string? harborId, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(harborId)) return;
            Harbor? harbor = await _Database.Harbors.ReadAsync(harborId, token).ConfigureAwait(false);
            if (harbor == null || (!caller.IsAdmin && !String.Equals(harbor.TenantId, caller.TenantId, StringComparison.Ordinal)))
                throw new KeyNotFoundException("Harbor " + harborId + " was not found.");
        }

        private async Task<string> HostNameAsync(string? harborId, CancellationToken token)
        {
            if (String.IsNullOrEmpty(harborId)) return "Admiral";
            Harbor? harbor = await _Database.Harbors.ReadAsync(harborId, token).ConfigureAwait(false);
            return harbor?.Name ?? harborId;
        }

        #endregion
    }
}
