namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Creates, edits, verifies and deletes runtime logins, and binds captains to them. Every mutation is audited as a
    /// <c>login.changed</c> event in the event log (<see cref="RuntimeLoginChange"/> payload, never a credential) and
    /// raised through <see cref="OnLoginChanged"/> for live delivery. Where a method takes a nullable tenant id, null is
    /// an administrator's view of every tenant; otherwise logins and captains of other tenants are invisible (not found).
    /// Thread safe when the database driver is.
    /// </summary>
    public class RuntimeLoginService
    {
        #region Public-Members

        /// <summary>
        /// Called after every login mutation with the change, for example to broadcast <c>login.changed</c> over the
        /// WebSocket. Null (the default) delivers nothing live; the event log entry is written either way. Exceptions it
        /// throws are logged and swallowed.
        /// </summary>
        public Func<RuntimeLoginChange, Task>? OnLoginChanged { get; set; } = null;

        /// <summary>
        /// Writes a newly supplied API key on the login's host (ML-0.14), given the login and the key. Null (the default)
        /// means no host can take a key yet, and a create or update that carries a key is refused. The Admiral never
        /// stores the key; only <see cref="RuntimeLogin.HasApiKey"/> and the preview are kept.
        /// </summary>
        public Func<RuntimeLogin, string, CancellationToken, Task>? ApiKeyWriter { get; set; } = null;

        /// <summary>
        /// Removes what a deleted login left on its host (the scoped macOS Keychain item of a Claude Code login, and the key
        /// file of an API-key login), given the login as it was. Runs after a delete, and after an update that leaves
        /// API-key mode or moves the key's directory or host; failures are logged and never undo the change. Null (the
        /// default) removes nothing.
        /// </summary>
        public Func<RuntimeLogin, CancellationToken, Task>? HostCredentialRemover { get; set; } = null;

        /// <summary>
        /// Asks the login's host which directory the login uses, without creating anything, given the login: its
        /// <see cref="RuntimeLogin.ConfigDirectory"/> resolved on the host, or, when it has none, the managed directory the
        /// host assigns (<c>&lt;ManagedRoot&gt;/&lt;login id&gt;</c>). The host applies the ML-13.7 directory rules and
        /// throws <see cref="ArgumentException"/> for a directory it refuses (relative, through a link, or missing outside
        /// the home directory and the managed root). It runs on create and update for a directory on the Admiral host
        /// (UT-08), and before an API key is written for a login with no directory, which then keeps the assigned one
        /// (UT-02). Null (the default) checks nothing, and a key for a login with no directory has nowhere to go.
        /// </summary>
        public Func<RuntimeLogin, CancellationToken, Task<string?>>? DirectoryResolver { get; set; } = null;

        /// <summary>
        /// Called with the recorded <c>login.renewal_failed</c> event when a login's idle renewal fails
        /// <see cref="RuntimeLoginRenewalApplier.NotifyAfterFailures"/> times in a row, for live delivery. Null delivers
        /// nothing live; the event log entry is written either way. Exceptions it throws are logged and swallowed.
        /// </summary>
        public Action<ArmadaEvent>? OnRenewalFailing { get; set; } = null;

        /// <summary>
        /// Event type recorded when a login's renewal fails repeatedly.
        /// </summary>
        public const string RenewalFailingEventType = "login.renewal_failed";

        /// <summary>
        /// Source of the launch settings whose <see cref="RuntimeLoginLaunchSettings.ApiKeyVariables"/> map decides which
        /// harnesses accept API-key logins, read on every create and update so a settings change applies at once. When set,
        /// creating an API-key login (or switching one to API-key mode or another runtime, or sending a key) for a harness
        /// that has no variable in the map is refused with <see cref="ArgumentException"/> (400), instead of failing later
        /// at launch. OpenCode, Pi and Mux pick the key variable by provider, so they have no default entry. Null (the
        /// default) skips the check.
        /// </summary>
        public Func<RuntimeLoginLaunchSettings?>? LaunchSettings { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly string _Header = "[RuntimeLoginService] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public RuntimeLoginService(DatabaseDriver database, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a runtime is a harness that signs in with its own vendor login. <see cref="AgentRuntimeEnum.ApiEndpoint"/>
        /// (its accounts are model endpoints) and <see cref="AgentRuntimeEnum.Custom"/> are not.
        /// </summary>
        /// <param name="runtime">Runtime.</param>
        /// <returns>True for a harness runtime.</returns>
        public static bool IsHarnessRuntime(AgentRuntimeEnum runtime)
        {
            return runtime != AgentRuntimeEnum.ApiEndpoint && runtime != AgentRuntimeEnum.Custom;
        }

        /// <summary>
        /// Create a login. The observed fields (status, account, verification and renewal times) start empty and the
        /// status starts <see cref="RuntimeLoginStatusEnum.Unverified"/>; probes fill them through
        /// <see cref="RecordObservationAsync"/>. A supplied API key is handed to <see cref="ApiKeyWriter"/> and only its
        /// preview is stored.
        /// </summary>
        /// <param name="login">Login to create; its TenantId and UserId are the caller's.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The created login.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="login"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the runtime is not a harness, the Harbor is not in the login's tenant, the mode and config directory disagree, or an API-key login's runtime has no key variable in <see cref="LaunchSettings"/>.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when the tenant already has a login with that name for the same host and runtime.</exception>
        /// <exception cref="InvalidOperationException">Thrown when an API key is supplied and no host can store it.</exception>
        public async Task<RuntimeLogin> CreateAsync(RuntimeLogin login, CancellationToken token = default)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            string? apiKey = login.TakeApiKeyInput();

            await ValidateConfigurationAsync(login, token).ConfigureAwait(false);
            EnsureApiKeyVariable(login);
            await EnsureNameAvailableAsync(login, token).ConfigureAwait(false);
            await CheckHostDirectoryAsync(login, token).ConfigureAwait(false);

            DateTime now = DateTime.UtcNow;
            login.Status = RuntimeLoginStatusEnum.Unverified;
            login.StatusDetail = null;
            login.AccountEmail = null;
            login.AccountOrganization = null;
            login.AccountPlan = null;
            login.LoginExpiresUtc = null;
            login.LastVerifiedUtc = null;
            login.LastRenewedUtc = null;
            login.HasApiKey = false;
            login.ApiKeyPreview = null;
            login.ApiKeyUpdatedUtc = null;
            login.CreatedUtc = now;
            login.LastUpdateUtc = now;

            if (apiKey != null) await WriteApiKeyAsync(login, apiKey, now, token).ConfigureAwait(false);

            RuntimeLogin created = await _Database.RuntimeLogins.CreateAsync(login, token).ConfigureAwait(false);
            _Logging.Info(_Header + "created runtime login " + created.Id + " (" + created.Runtime + " on " + HostLabel(created.HarborId) + ")");
            await RaiseAsync(new RuntimeLoginChange(created, RuntimeLoginChangeKindEnum.Created), token).ConfigureAwait(false);
            return created;
        }

        /// <summary>
        /// Read a login.
        /// </summary>
        /// <param name="tenantId">Caller's tenant, or null for every tenant.</param>
        /// <param name="id">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The login, or null when it does not exist or is in another tenant.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null or empty.</exception>
        public async Task<RuntimeLogin?> ReadAsync(string? tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));
            return tenantId == null
                ? await _Database.RuntimeLogins.ReadAsync(id, token).ConfigureAwait(false)
                : await _Database.RuntimeLogins.ReadAsync(tenantId, id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// One page of logins.
        /// </summary>
        /// <param name="tenantId">Caller's tenant, or null for every tenant.</param>
        /// <param name="query">Paging (MaxResults 1 to 1000, default 10), order direction and created-time window.</param>
        /// <param name="filter">Filters and sort field, or null for all logins by creation time.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="query"/> is null.</exception>
        public async Task<EnumerationResult<RuntimeLogin>> EnumerateAsync(string? tenantId, EnumerationQuery query, RuntimeLoginFilter? filter = null, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            ScopedEnumerationFilter scope = tenantId == null ? new ScopedEnumerationFilter() : ScopedEnumerationFilter.ForTenant(tenantId);
            return await _Database.RuntimeLogins.EnumeratePageAsync(query, filter ?? new RuntimeLoginFilter(), scope, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Edit a login's configuration: name, runtime, host, mode, config directory, concurrency cap, notes and active
        /// flag. Observed fields are kept. Changing the mode or config directory resets the status to
        /// <see cref="RuntimeLoginStatusEnum.Unverified"/>. Changing the runtime or host is refused while captains are bound.
        /// </summary>
        /// <param name="tenantId">Caller's tenant, or null for every tenant.</param>
        /// <param name="login">Login with its new values; <see cref="RuntimeLogin.Id"/> names the stored login.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored login after the edit.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="login"/> is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the login does not exist in the caller's tenant.</exception>
        /// <exception cref="ArgumentException">Thrown when the new configuration is invalid.</exception>
        /// <exception cref="RuntimeLoginMismatchException">Thrown when the runtime or host changes while captains are bound.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when the new name is taken for the host and runtime.</exception>
        /// <exception cref="InvalidOperationException">Thrown when an API key is supplied and no host can store it.</exception>
        public async Task<RuntimeLogin> UpdateAsync(string? tenantId, RuntimeLogin login, CancellationToken token = default)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            string? apiKey = login.TakeApiKeyInput();
            RuntimeLogin existing = await RequireAsync(tenantId, login.Id, token).ConfigureAwait(false);

            bool hostOrRuntimeChanged = existing.Runtime != login.Runtime || !String.Equals(existing.HarborId, login.HarborId, StringComparison.Ordinal);
            bool sourceChanged = existing.Mode != login.Mode || !String.Equals(existing.ConfigDirectory, login.ConfigDirectory, StringComparison.Ordinal);
            bool directoryChanged = !String.Equals(existing.ConfigDirectory, login.ConfigDirectory, StringComparison.Ordinal);
            RuntimeLogin? staleKey = existing.Mode == RuntimeLoginModeEnum.ApiKey && (sourceChanged || hostOrRuntimeChanged)
                ? new RuntimeLogin { Id = existing.Id, TenantId = existing.TenantId, UserId = existing.UserId, Name = existing.Name, Runtime = existing.Runtime, HarborId = existing.HarborId, Mode = existing.Mode, ConfigDirectory = existing.ConfigDirectory }
                : null;

            existing.Name = login.Name;
            existing.Runtime = login.Runtime;
            existing.HarborId = login.HarborId;
            existing.Mode = login.Mode;
            existing.ConfigDirectory = login.ConfigDirectory;
            existing.MaxConcurrentMissions = login.MaxConcurrentMissions;
            existing.Notes = login.Notes;
            existing.Active = login.Active;

            await ValidateConfigurationAsync(existing, token).ConfigureAwait(false);
            if (sourceChanged || hostOrRuntimeChanged || apiKey != null) EnsureApiKeyVariable(existing);
            await EnsureNameAvailableAsync(existing, token).ConfigureAwait(false);
            if (directoryChanged || hostOrRuntimeChanged) await CheckHostDirectoryAsync(existing, token).ConfigureAwait(false);

            if (hostOrRuntimeChanged)
            {
                List<Captain> bound = await _Database.Captains.EnumerateByLoginAsync(existing.TenantId, existing.Id, token).ConfigureAwait(false);
                foreach (Captain captain in bound) RuntimeLoginBindingValidator.Check(existing, captain);
                existing.HostPlatform = HostPlatformEnum.Unknown;
            }

            DateTime now = DateTime.UtcNow;
            if (sourceChanged || hostOrRuntimeChanged)
            {
                existing.Status = RuntimeLoginStatusEnum.Unverified;
                existing.StatusDetail = null;
            }

            if (apiKey != null)
            {
                await WriteApiKeyAsync(existing, apiKey, now, token).ConfigureAwait(false);
            }
            else if (staleKey != null)
            {
                existing.HasApiKey = false;
                existing.ApiKeyPreview = null;
                existing.ApiKeyUpdatedUtc = null;
            }

            existing.LastUpdateUtc = now;
            RuntimeLogin updated = await _Database.RuntimeLogins.UpdateAsync(existing, token).ConfigureAwait(false);
            _Logging.Info(_Header + "updated runtime login " + updated.Id);
            if (staleKey != null && !SameKeyLocation(staleKey, updated)) await RemoveStaleKeyAsync(staleKey, token).ConfigureAwait(false);
            await RaiseAsync(new RuntimeLoginChange(updated, RuntimeLoginChangeKindEnum.Updated), token).ConfigureAwait(false);
            return updated;
        }

        /// <summary>
        /// Record what a probe on the login's host observed: status, detail, account email, organization, plan, expiry
        /// and host platform. Null account fields keep the stored values. A completed check
        /// (<see cref="RuntimeLoginStatusEnum.SignedIn"/>, <see cref="RuntimeLoginStatusEnum.SignedOut"/> or
        /// <see cref="RuntimeLoginStatusEnum.Expired"/>) sets <see cref="RuntimeLogin.LastVerifiedUtc"/> to the
        /// observation time; Unreachable and Error leave it. SignedOut also clears the stale sign-in expiry.
        /// </summary>
        /// <param name="tenantId">Caller's tenant, or null for every tenant.</param>
        /// <param name="id">Login id.</param>
        /// <param name="observation">What was observed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored login after the observation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the login does not exist in the caller's tenant.</exception>
        public async Task<RuntimeLogin> RecordObservationAsync(string? tenantId, string id, RuntimeLoginObservation observation, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));
            if (observation == null) throw new ArgumentNullException(nameof(observation));
            RuntimeLogin existing = await RequireAsync(tenantId, id, token).ConfigureAwait(false);

            existing.Status = observation.Status;
            existing.StatusDetail = observation.StatusDetail;
            if (observation.AccountEmail != null) existing.AccountEmail = observation.AccountEmail;
            if (observation.AccountOrganization != null) existing.AccountOrganization = observation.AccountOrganization;
            if (observation.AccountPlan != null) existing.AccountPlan = observation.AccountPlan;
            // A signed-in answer states the expiry outright, so take it even when it is null: an older Armada stored the
            // access token's expiry (hours away) here, and only a fresh check can clear it. Other answers keep what was known.
            if (observation.Status == RuntimeLoginStatusEnum.SignedIn) existing.LoginExpiresUtc = observation.LoginExpiresUtc;
            else if (observation.LoginExpiresUtc.HasValue) existing.LoginExpiresUtc = observation.LoginExpiresUtc;
            if (observation.HostPlatform != HostPlatformEnum.Unknown) existing.HostPlatform = observation.HostPlatform;
            if (IsCompletedCheck(observation.Status)) existing.LastVerifiedUtc = observation.ObservedUtc;
            if (observation.Status == RuntimeLoginStatusEnum.SignedOut) existing.LoginExpiresUtc = null;
            existing.LastUpdateUtc = DateTime.UtcNow;

            RuntimeLogin updated = await _Database.RuntimeLogins.UpdateAsync(existing, token).ConfigureAwait(false);
            await RaiseAsync(new RuntimeLoginChange(updated, RuntimeLoginChangeKindEnum.StatusChanged), token).ConfigureAwait(false);
            return updated;
        }

        /// <summary>
        /// Record the outcome of an idle sign-in renewal reported by a usage check on the login's host
        /// (<see cref="RuntimeLoginRenewalApplier.Apply"/>): last attempt, outcome, failure streak, expiry, and SignedOut on a
        /// rejected refresh. Saves the login, raises <c>login.changed</c>, and when the failure streak reaches
        /// <see cref="RuntimeLoginRenewalApplier.NotifyAfterFailures"/> records a <c>login.renewal_failed</c> event and
        /// calls <see cref="OnRenewalFailing"/>. A report that attempted nothing and carries no expiry changes nothing.
        /// </summary>
        /// <param name="tenantId">Tenant of the login; null or empty for an untenanted deployment.</param>
        /// <param name="id">Login id.</param>
        /// <param name="report">The host's renewal report.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The saved login, or null when it no longer exists.</returns>
        /// <exception cref="ArgumentNullException">id or report is null.</exception>
        public async Task<RuntimeLogin?> RecordRenewalAsync(string? tenantId, string id, RuntimeLoginRenewalReport report, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));
            if (report == null) throw new ArgumentNullException(nameof(report));
            RuntimeLogin? existing = await ReadAsync(String.IsNullOrWhiteSpace(tenantId) ? null : tenantId, id, token).ConfigureAwait(false);
            if (existing == null) return null;
            if (!report.Attempted && !report.LoginExpiresUtc.HasValue) return existing;

            RuntimeLoginStatusEnum before = existing.Status;
            bool notify = RuntimeLoginRenewalApplier.Apply(existing, report);
            RuntimeLogin updated = await _Database.RuntimeLogins.UpdateAsync(existing, token).ConfigureAwait(false);
            RuntimeLoginChangeKindEnum kind = updated.Status != before ? RuntimeLoginChangeKindEnum.StatusChanged : RuntimeLoginChangeKindEnum.Updated;
            await RaiseAsync(new RuntimeLoginChange(updated, kind), token).ConfigureAwait(false);
            if (notify) await RaiseRenewalFailingAsync(updated, token).ConfigureAwait(false);
            return updated;
        }

        /// <summary>
        /// Set every login hosted on a Harbor to <see cref="RuntimeLoginStatusEnum.Unreachable"/>, as when the Harbor is
        /// deleted. The logins are kept so their captains can be moved or the Harbor registered again.
        /// </summary>
        /// <param name="harborId">Harbor id.</param>
        /// <param name="statusDetail">Status detail to record, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of logins changed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="harborId"/> is null or empty.</exception>
        public async Task<int> MarkHarborLoginsUnreachableAsync(string harborId, string? statusDetail, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            int changed = await _Database.RuntimeLogins.MarkHarborUnreachableAsync(harborId, statusDetail, token).ConfigureAwait(false);
            if (changed == 0) return 0;

            ScopedEnumerationFilter everyTenant = new ScopedEnumerationFilter();
            RuntimeLoginFilter onHarbor = new RuntimeLoginFilter { HarborId = harborId };
            EnumerationQuery page = new EnumerationQuery { MaxResults = 1000 };
            EnumerationResult<RuntimeLogin> logins = await _Database.RuntimeLogins.EnumeratePageAsync(page, onHarbor, everyTenant, token).ConfigureAwait(false);
            foreach (RuntimeLogin login in logins.Objects)
                await RaiseAsync(new RuntimeLoginChange(login, RuntimeLoginChangeKindEnum.StatusChanged), token).ConfigureAwait(false);
            return changed;
        }

        /// <summary>
        /// Delete a login. With bound captains, <paramref name="options"/> must name a replacement login (same tenant,
        /// runtime and host) or ask to unbind them; otherwise the delete is refused.
        /// </summary>
        /// <param name="tenantId">Caller's tenant, or null for every tenant.</param>
        /// <param name="id">Login id.</param>
        /// <param name="options">Replacement login or unbind, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What happened to the bound captains.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null or empty.</exception>
        /// <exception cref="ArgumentException">Thrown when both a replacement and unbind are given, or the replacement is the login itself.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the login does not exist in the caller's tenant.</exception>
        /// <exception cref="RuntimeLoginInUseException">Thrown when captains are bound and neither option is given.</exception>
        /// <exception cref="RuntimeLoginMismatchException">Thrown when the replacement is missing, or its runtime or host differs.</exception>
        public async Task<RuntimeLoginDeleteResult> DeleteAsync(string? tenantId, string id, RuntimeLoginDeleteOptions? options = null, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));
            options ??= new RuntimeLoginDeleteOptions();
            if (options.Unbind && options.ReplacementLoginId != null)
                throw new ArgumentException("Give a replacement login or unbind=true, not both.", nameof(options));

            RuntimeLogin existing = await RequireAsync(tenantId, id, token).ConfigureAwait(false);
            if (options.ReplacementLoginId != null && String.Equals(options.ReplacementLoginId, existing.Id, StringComparison.Ordinal))
                throw new ArgumentException("The replacement login must be a different login.", nameof(options));

            List<Captain> bound = await _Database.Captains.EnumerateByLoginAsync(existing.TenantId, existing.Id, token).ConfigureAwait(false);
            RuntimeLoginDeleteResult result = new RuntimeLoginDeleteResult { LoginId = existing.Id };
            result.CaptainIds = bound.Select(c => c.Id).ToList();

            RuntimeLogin? replacement = null;
            if (bound.Count > 0)
            {
                if (options.ReplacementLoginId != null)
                {
                    replacement = String.IsNullOrEmpty(existing.TenantId)
                        ? await _Database.RuntimeLogins.ReadAsync(options.ReplacementLoginId, token).ConfigureAwait(false)
                        : await _Database.RuntimeLogins.ReadAsync(existing.TenantId!, options.ReplacementLoginId, token).ConfigureAwait(false);
                    if (replacement == null)
                        throw new RuntimeLoginMismatchException(RuntimeLoginMismatchReasonEnum.LoginNotFound, options.ReplacementLoginId, null,
                            "Replacement runtime login " + options.ReplacementLoginId + " was not found in the login's tenant.");
                    foreach (Captain captain in bound) RuntimeLoginBindingValidator.Check(replacement, captain);
                    await _Database.RuntimeLogins.ReassignCaptainsAsync(existing.TenantId, existing.Id, replacement.Id, token).ConfigureAwait(false);
                    result.ReplacementLoginId = replacement.Id;
                }
                else if (options.Unbind)
                {
                    await _Database.RuntimeLogins.ReassignCaptainsAsync(existing.TenantId, existing.Id, null, token).ConfigureAwait(false);
                }
                else
                {
                    throw new RuntimeLoginInUseException(existing.Id, result.CaptainIds);
                }
            }

            if (String.IsNullOrEmpty(existing.TenantId)) await _Database.RuntimeLogins.DeleteAsync(existing.Id, token).ConfigureAwait(false);
            else await _Database.RuntimeLogins.DeleteAsync(existing.TenantId!, existing.Id, token).ConfigureAwait(false);
            _Logging.Info(_Header + "deleted runtime login " + existing.Id + (bound.Count > 0 ? " (" + bound.Count + " captain(s) " + (replacement != null ? "moved to " + replacement.Id : "unbound") + ")" : ""));

            foreach (Captain captain in bound)
            {
                if (replacement != null) await RaiseAsync(new RuntimeLoginChange(replacement, RuntimeLoginChangeKindEnum.CaptainBound, captain.Id), token).ConfigureAwait(false);
                await RaiseAsync(new RuntimeLoginChange(existing, RuntimeLoginChangeKindEnum.CaptainUnbound, captain.Id), token).ConfigureAwait(false);
            }

            await RaiseAsync(new RuntimeLoginChange(existing, RuntimeLoginChangeKindEnum.Deleted), token).ConfigureAwait(false);

            Func<RuntimeLogin, CancellationToken, Task>? remover = HostCredentialRemover;
            if (remover != null)
            {
                try { await remover(existing, token).ConfigureAwait(false); }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "deleted runtime login " + existing.Id + " but could not remove its host credential item on " + HostLabel(existing.HarborId) + ": " + ex.Message);
                }
            }

            return result;
        }

        /// <summary>
        /// Bind a captain to a login after checking the tenant, runtime and host rules.
        /// </summary>
        /// <param name="tenantId">Caller's tenant, or null for every tenant.</param>
        /// <param name="captainId">Captain id.</param>
        /// <param name="loginId">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The captain after binding.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null or empty.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the captain does not exist in the caller's tenant.</exception>
        /// <exception cref="RuntimeLoginMismatchException">Thrown when the login does not match the captain.</exception>
        public async Task<Captain> BindCaptainAsync(string? tenantId, string captainId, string loginId, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(captainId)) throw new ArgumentNullException(nameof(captainId));
            if (String.IsNullOrWhiteSpace(loginId)) throw new ArgumentNullException(nameof(loginId));
            Captain captain = await RequireCaptainAsync(tenantId, captainId, token).ConfigureAwait(false);
            string? previous = captain.LoginId;
            captain.LoginId = loginId;
            string? pinnedHarbor = captain.UsageCaptureHarborId;
            RuntimeLogin login = (await RuntimeLoginBindingValidator.ValidateAsync(_Database, captain, token, true).ConfigureAwait(false))!;

            if (!String.Equals(pinnedHarbor, captain.UsageCaptureHarborId, StringComparison.Ordinal))
            {
                // The captain was not pinned and its new login lives on a Harbor: it now launches there (saved with the login).
                captain.LastUpdateUtc = DateTime.UtcNow;
                await _Database.Captains.UpdateAsync(captain, token).ConfigureAwait(false);
            }
            else
            {
                await _Database.Captains.UpdateLoginAsync(captain.TenantId, captain.Id, login.Id, token).ConfigureAwait(false);
            }
            if (previous != null && !String.Equals(previous, login.Id, StringComparison.Ordinal))
            {
                RuntimeLogin? old = await ReadAsync(captain.TenantId, previous, token).ConfigureAwait(false);
                if (old != null) await RaiseAsync(new RuntimeLoginChange(old, RuntimeLoginChangeKindEnum.CaptainUnbound, captain.Id), token).ConfigureAwait(false);
            }

            await RaiseAsync(new RuntimeLoginChange(login, RuntimeLoginChangeKindEnum.CaptainBound, captain.Id), token).ConfigureAwait(false);
            return captain;
        }

        /// <summary>
        /// Unbind a captain from its login, returning it to the host default login. Does nothing when it has none.
        /// </summary>
        /// <param name="tenantId">Caller's tenant, or null for every tenant.</param>
        /// <param name="captainId">Captain id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The captain after unbinding.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="captainId"/> is null or empty.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the captain does not exist in the caller's tenant.</exception>
        public async Task<Captain> UnbindCaptainAsync(string? tenantId, string captainId, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(captainId)) throw new ArgumentNullException(nameof(captainId));
            Captain captain = await RequireCaptainAsync(tenantId, captainId, token).ConfigureAwait(false);
            string? previous = captain.LoginId;
            if (previous == null) return captain;

            await _Database.Captains.UpdateLoginAsync(captain.TenantId, captain.Id, null, token).ConfigureAwait(false);
            captain.LoginId = null;
            RuntimeLogin? old = await ReadAsync(captain.TenantId, previous, token).ConfigureAwait(false);
            if (old != null) await RaiseAsync(new RuntimeLoginChange(old, RuntimeLoginChangeKindEnum.CaptainUnbound, captain.Id), token).ConfigureAwait(false);
            return captain;
        }

        /// <summary>
        /// Captains bound to a login, ordered by name.
        /// </summary>
        /// <param name="tenantId">Caller's tenant, or null for every tenant.</param>
        /// <param name="loginId">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Bound captains.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loginId"/> is null or empty.</exception>
        public async Task<List<Captain>> EnumerateCaptainsAsync(string? tenantId, string loginId, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(loginId)) throw new ArgumentNullException(nameof(loginId));
            return await _Database.Captains.EnumerateByLoginAsync(tenantId, loginId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Refuse a captain whose login does not match it (see <see cref="RuntimeLoginBindingValidator"/>). Call on every
        /// captain create and update; a captain without a login always passes.
        /// </summary>
        /// <param name="captain">Captain about to be stored.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The resolved login, or null when the captain has none.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="captain"/> is null.</exception>
        /// <exception cref="RuntimeLoginMismatchException">Thrown when the login is missing from the captain's tenant, or its runtime or host differs.</exception>
        public async Task<RuntimeLogin?> ValidateCaptainLoginAsync(Captain captain, CancellationToken token = default)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            return await RuntimeLoginBindingValidator.ValidateAsync(_Database, captain, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private async Task<RuntimeLogin> RequireAsync(string? tenantId, string id, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));
            RuntimeLogin? login = await ReadAsync(tenantId, id, token).ConfigureAwait(false);
            if (login == null) throw new KeyNotFoundException("Runtime login not found: " + id);
            return login;
        }

        private async Task<Captain> RequireCaptainAsync(string? tenantId, string captainId, CancellationToken token)
        {
            Captain? captain = tenantId == null
                ? await _Database.Captains.ReadAsync(captainId, token).ConfigureAwait(false)
                : await _Database.Captains.ReadAsync(tenantId, captainId, token).ConfigureAwait(false);
            if (captain == null) throw new KeyNotFoundException("Captain not found: " + captainId);
            return captain;
        }

        private async Task ValidateConfigurationAsync(RuntimeLogin login, CancellationToken token)
        {
            if (!IsHarnessRuntime(login.Runtime))
                throw new ArgumentException("Runtime " + login.Runtime + " does not sign in with a vendor login; use a model endpoint instead.", nameof(login));
            if (login.Mode == RuntimeLoginModeEnum.HostDefault && login.ConfigDirectory != null)
                throw new ArgumentException("A HostDefault login uses the harness's default location and takes no config directory.", nameof(login));

            if (login.HarborId != null)
            {
                Harbor? harbor = await _Database.Harbors.ReadAsync(login.HarborId, token).ConfigureAwait(false);
                if (harbor == null || !String.Equals(harbor.TenantId, login.TenantId, StringComparison.Ordinal))
                    throw new ArgumentException("Harbor " + login.HarborId + " was not found in the login's tenant.", nameof(login));
            }
            else if (!String.IsNullOrWhiteSpace(login.ConfigDirectory))
            {
                await EnsureDirectoryNotOtherTenantsAsync(login, token).ConfigureAwait(false);
            }
        }

        private async Task CheckHostDirectoryAsync(RuntimeLogin login, CancellationToken token)
        {
            // UT-08: a directory on the Admiral host that can never work (relative, or missing outside the home directory
            // and the managed root) is refused here instead of at sign-in. A Harbor may be offline at create time, so its
            // logins' directories are checked on the Harbor when they are used.
            Func<RuntimeLogin, CancellationToken, Task<string?>>? resolver = DirectoryResolver;
            if (resolver == null || login.HarborId != null || login.Mode == RuntimeLoginModeEnum.HostDefault) return;
            if (String.IsNullOrWhiteSpace(login.ConfigDirectory)) return;
            await resolver(login, token).ConfigureAwait(false);
        }

        private async Task AssignKeyDirectoryAsync(RuntimeLogin login, CancellationToken token)
        {
            // UT-02: an API-key login created without a directory gets the managed directory its host assigns, so the key
            // has a place on that host. The key itself still goes only to the host.
            if (login.Mode != RuntimeLoginModeEnum.ApiKey || !String.IsNullOrWhiteSpace(login.ConfigDirectory)) return;
            Func<RuntimeLogin, CancellationToken, Task<string?>>? resolver = DirectoryResolver;
            if (resolver == null) return;
            string? assigned = await resolver(login, token).ConfigureAwait(false);
            if (String.IsNullOrWhiteSpace(assigned)) return;
            login.ConfigDirectory = assigned;
            if (login.HarborId == null) await EnsureDirectoryNotOtherTenantsAsync(login, token).ConfigureAwait(false);
            _Logging.Info(_Header + "assigned the managed directory of runtime login " + login.Id + " on " + HostLabel(login.HarborId));
        }

        private static bool IsCompletedCheck(RuntimeLoginStatusEnum status)
        {
            return status == RuntimeLoginStatusEnum.SignedIn
                || status == RuntimeLoginStatusEnum.SignedOut
                || status == RuntimeLoginStatusEnum.Expired;
        }

        private static bool SameKeyLocation(RuntimeLogin before, RuntimeLogin after)
        {
            return after.Mode == RuntimeLoginModeEnum.ApiKey
                && after.HasApiKey
                && after.Runtime == before.Runtime
                && String.Equals(after.HarborId, before.HarborId, StringComparison.Ordinal)
                && String.Equals(after.ConfigDirectory, before.ConfigDirectory, StringComparison.Ordinal);
        }

        private async Task RemoveStaleKeyAsync(RuntimeLogin before, CancellationToken token)
        {
            // ML-13.7: a key the login no longer uses is removed from its host, so it cannot outlive the operator's intent
            // (Codex would otherwise keep running on the key in auth.json). A host that cannot be reached is logged.
            Func<RuntimeLogin, CancellationToken, Task>? remover = HostCredentialRemover;
            if (remover == null) return;
            try { await remover(before, token).ConfigureAwait(false); }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "runtime login " + before.Id + " no longer uses its API key but it could not be removed on " + HostLabel(before.HarborId) + ": " + ex.Message);
            }
        }

        private async Task EnsureDirectoryNotOtherTenantsAsync(RuntimeLogin login, CancellationToken token)
        {
            // ML-13.7: tenants share the Admiral host, so a login's directory there must not be, contain or sit inside
            // another tenant's login directory; otherwise one tenant could bind and verify another tenant's subscription.
            // A Harbor belongs to one tenant, so only Admiral-host logins need this check.
            string mine = NormalizeDirectory(login.ConfigDirectory!);
            List<RuntimeLogin> all = await _Database.RuntimeLogins.EnumerateAsync(null, token).ConfigureAwait(false);
            foreach (RuntimeLogin other in all)
            {
                if (other.HarborId != null || String.IsNullOrWhiteSpace(other.ConfigDirectory)) continue;
                if (String.Equals(other.Id, login.Id, StringComparison.Ordinal)) continue;
                if (String.Equals(other.TenantId, login.TenantId, StringComparison.Ordinal)) continue;
                string theirs = NormalizeDirectory(other.ConfigDirectory!);
                if (DirectoriesOverlap(mine, theirs))
                    throw new ArgumentException("The config directory '" + login.ConfigDirectory + "' is used by a login of another tenant on the Admiral host. Choose a different directory.", nameof(login));
            }
        }

        private static string NormalizeDirectory(string directory)
        {
            string normalized = directory.Trim().Replace('\\', '/');
            while (normalized.Length > 1 && normalized.EndsWith("/", StringComparison.Ordinal)) normalized = normalized.Substring(0, normalized.Length - 1);
            return normalized;
        }

        private static bool DirectoriesOverlap(string first, string second)
        {
            if (String.Equals(first, second, StringComparison.OrdinalIgnoreCase)) return true;
            return first.StartsWith(second.TrimEnd('/') + "/", StringComparison.OrdinalIgnoreCase)
                || second.StartsWith(first.TrimEnd('/') + "/", StringComparison.OrdinalIgnoreCase);
        }

        private void EnsureApiKeyVariable(RuntimeLogin login)
        {
            if (login.Mode != RuntimeLoginModeEnum.ApiKey) return;
            Func<RuntimeLoginLaunchSettings?>? source = LaunchSettings;
            RuntimeLoginLaunchSettings? launch = source?.Invoke();
            if (launch == null) return;
            if (launch.ApiKeyVariables.TryGetValue(login.Runtime, out string? variable) && !String.IsNullOrWhiteSpace(variable)) return;
            throw new ArgumentException(
                login.Runtime + " has no API key environment variable configured, so it cannot use an API-key login. "
                + (RuntimeLoginLaunchSettings.ChoosesKeyByProvider(login.Runtime) ? login.Runtime + " reads a different variable for each model provider. " : "")
                + "Add an entry for " + login.Runtime + " to RuntimeLogins.Launch.ApiKeyVariables (for example the provider's key variable such as ANTHROPIC_API_KEY or OPENAI_API_KEY) on the Admiral and on the login's host, or use a ConfigDirectory login.",
                nameof(login));
        }

        private async Task EnsureNameAvailableAsync(RuntimeLogin login, CancellationToken token)
        {
            RuntimeLogin? other = await _Database.RuntimeLogins.ReadByNameAsync(login.TenantId, login.HarborId, login.Runtime, login.Name, token).ConfigureAwait(false);
            if (other != null && !String.Equals(other.Id, login.Id, StringComparison.Ordinal))
                throw new DuplicateEntityException("RuntimeLogin", "Name", login.Name,
                    "A " + login.Runtime + " login named '" + login.Name + "' already exists on " + HostLabel(login.HarborId) + ".");
        }

        private async Task WriteApiKeyAsync(RuntimeLogin login, string apiKey, DateTime now, CancellationToken token)
        {
            if (ApiKeyWriter == null)
                throw new InvalidOperationException("No host can store an API key for runtime login '" + login.Name + "' yet. Create the login without a key and set it once its host is connected.");
            await AssignKeyDirectoryAsync(login, token).ConfigureAwait(false);
            await ApiKeyWriter(login, apiKey, token).ConfigureAwait(false);
            login.HasApiKey = true;
            login.ApiKeyPreview = apiKey;
            login.ApiKeyUpdatedUtc = now;
        }

        private async Task RaiseAsync(RuntimeLoginChange change, CancellationToken token)
        {
            try
            {
                ArmadaEvent evt = new ArmadaEvent(RuntimeLoginChange.EventType, "Runtime login '" + change.Name + "' " + Describe(change));
                evt.TenantId = change.TenantId;
                evt.UserId = change.UserId;
                evt.EntityType = "runtime_login";
                evt.EntityId = change.LoginId;
                evt.CaptainId = change.CaptainId;
                evt.Payload = JsonSerializer.Serialize(change);
                await _Database.Events.CreateAsync(evt, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not record login.changed for " + change.LoginId + ": " + ex.Message);
            }

            Func<RuntimeLoginChange, Task>? handler = OnLoginChanged;
            if (handler == null) return;
            try
            {
                await handler(change).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "login.changed handler failed for " + change.LoginId + ": " + ex.Message);
            }
        }

        private async Task RaiseRenewalFailingAsync(RuntimeLogin login, CancellationToken token)
        {
            ArmadaEvent evt = new ArmadaEvent(RenewalFailingEventType, "Runtime login '" + login.Name + "' could not renew its sign-in " + login.RenewalFailureStreak
                + " times in a row (" + (login.LastRenewalOutcome?.ToString() ?? "unknown") + "). Usage for this login may go stale; verify it or sign in again.");
            evt.TenantId = login.TenantId;
            evt.UserId = login.UserId;
            evt.EntityType = "runtime_login";
            evt.EntityId = login.Id;
            evt.Payload = JsonSerializer.Serialize(new RuntimeLoginChange(login, RuntimeLoginChangeKindEnum.StatusChanged));
            try
            {
                await _Database.Events.CreateAsync(evt, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not record " + RenewalFailingEventType + " for " + login.Id + ": " + ex.Message);
            }

            _Logging.Warn(_Header + evt.Message);
            Action<ArmadaEvent>? handler = OnRenewalFailing;
            if (handler == null) return;
            try { handler(evt); }
            catch (Exception ex) { _Logging.Warn(_Header + RenewalFailingEventType + " handler failed for " + login.Id + ": " + ex.Message); }
        }

        private static string Describe(RuntimeLoginChange change)
        {
            switch (change.Kind)
            {
                case RuntimeLoginChangeKindEnum.Created: return "created";
                case RuntimeLoginChangeKindEnum.Updated: return "updated";
                case RuntimeLoginChangeKindEnum.StatusChanged: return "is now " + change.Status;
                case RuntimeLoginChangeKindEnum.CaptainBound: return "bound to captain " + change.CaptainId;
                case RuntimeLoginChangeKindEnum.CaptainUnbound: return "unbound from captain " + change.CaptainId;
                case RuntimeLoginChangeKindEnum.Deleted: return "deleted";
                default: return "changed";
            }
        }

        private static string HostLabel(string? harborId)
        {
            return harborId == null ? "the Admiral host" : "Harbor " + harborId;
        }

        #endregion
    }
}
