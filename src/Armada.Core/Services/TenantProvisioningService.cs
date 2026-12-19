namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// The hosted-platform side of tenant management (2.0.0): creating a tenant with a real owner, changing its
    /// lifecycle state, reporting its usage, and checking a password whatever the tenant's state. Armada.Onboarding
    /// calls these through the REST API with a sysadmin credential.
    /// </summary>
    public class TenantProvisioningService
    {
        #region Public-Members

        /// <summary>
        /// Event type recorded when a tenant's state changes.
        /// </summary>
        public const string StateChangedEventType = "tenant.state_changed";

        /// <summary>
        /// Default usage range when none is given.
        /// </summary>
        public static readonly TimeSpan DefaultUsageRange = TimeSpan.FromDays(30);

        #endregion

        /// <summary>
        /// Live Harbor links, closed for a tenant that leaves Active (2.0.0). Null when this Admiral has no Harbor
        /// link endpoint.
        /// </summary>
        public HarborConnectionManager? HarborLinks { get; set; } = null;

        /// <summary>
        /// Seeds the built-in organization of a new tenant, or null to leave that to the next start.
        /// </summary>
        public EmployeeSeedService? EmployeeSeeds { get; set; } = null;

        #region Private-Members

        private readonly string _Header = "[TenantProvisioningService] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Server settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public TenantProvisioningService(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Create a tenant, its owner (a tenant admin) and optionally the owner's first credential, as one unit: when a
        /// later step fails, what was created is removed and the error is rethrown.
        /// </summary>
        /// <param name="tenant">Tenant to create (name required).</param>
        /// <param name="owner">Owner to create.</param>
        /// <param name="createCredential">Whether to create the owner's first credential.</param>
        /// <param name="credentialName">Name of that credential; defaults to "Credential for &lt;email&gt;".</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tenant with OwnerUserId, OwnerEmail and Credential set.</returns>
        /// <exception cref="ArgumentNullException">The tenant or owner is missing.</exception>
        /// <exception cref="ArgumentException">The owner's email or password is missing or not acceptable.</exception>
        /// <exception cref="DuplicateEntityException">The owner's email is already used (across tenants when UniqueEmailAcrossTenants is on).</exception>
        public async Task<TenantCreateResult> CreateWithOwnerAsync(TenantMetadata tenant, TenantOwnerRequest owner, bool createCredential, string? credentialName, CancellationToken token = default)
        {
            if (tenant == null) throw new ArgumentNullException(nameof(tenant));
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            string email = (owner.Email ?? "").Trim().ToLowerInvariant();
            if (!LooksLikeEmail(email)) throw new ArgumentException("Owner.Email is not a valid email address.", "Owner.Email");
            string password = owner.Password ?? "";
            if (password.Length < PasswordChangeRequest.MinimumLength || String.Equals(password, Constants.DefaultUserPassword, StringComparison.Ordinal))
                throw new ArgumentException("Owner.Password must be at least " + PasswordChangeRequest.MinimumLength + " characters and must not be the default password.", "Owner.Password");
            if (credentialName != null && credentialName.Length > 256) throw new ArgumentException("CredentialName is at most 256 characters.", nameof(credentialName));

            tenant.IsProtected = false;
            tenant.Active = true;
            tenant.State = TenantStateEnum.Active;
            tenant.StateReason = null;
            tenant.DeletionScheduledUtc = null;

            UserMaster user = new UserMaster(tenant.Id, email, password)
            {
                FirstName = owner.FirstName,
                LastName = owner.LastName,
                IsAdmin = false,
                IsTenantAdmin = true,
                IsProtected = false,
                Active = true
            };
            await DuplicateEntityGuard.EnsureUserEmailAvailableAsync(_Database, user, _Settings.UniqueEmailAcrossTenants, token).ConfigureAwait(false);

            bool tenantCreated = false;
            bool userCreated = false;
            Credential? credential = null;
            try
            {
                tenant = await _Database.Tenants.CreateAsync(tenant, token).ConfigureAwait(false);
                tenantCreated = true;
                user = await _Database.Users.CreateAsync(user, token).ConfigureAwait(false);
                userCreated = true;
                if (createCredential)
                {
                    CredentialService credentials = new CredentialService(_Database, _Database.Secrets ?? throw new InvalidOperationException("The database driver has no secret protector."));
                    credential = await credentials.CreateAsync(tenant.Id, user.Id, CredentialKindEnum.Personal, String.IsNullOrWhiteSpace(credentialName) ? "Credential for " + email : credentialName, null, null, token).ConfigureAwait(false);
                }
            }
            catch (Exception)
            {
                await RollBackAsync(tenant.Id, userCreated ? user.Id : null, credential?.Id, tenantCreated).ConfigureAwait(false);
                throw;
            }

            _Logging.Info(_Header + "created tenant " + tenant.Id + " with owner " + user.Id);
            await SeedEmployeesAsync(tenant.Id, token).ConfigureAwait(false);
            TenantCreateResult result = TenantCreateResult.From(tenant);
            result.OwnerUserId = user.Id;
            result.OwnerEmail = user.Email;
            if (credential != null) result.Credential = new TenantCreateCredential { Id = credential.Id, Name = credential.Name, BearerToken = credential.BearerToken! };
            return result;
        }

        /// <summary>
        /// Give a new tenant its built-in organization. The tenant stands whatever happens here: a failure is logged, and
        /// the next start of the Admiral adds what is missing.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task SeedEmployeesAsync(string tenantId, CancellationToken token = default)
        {
            if (EmployeeSeeds == null) return;
            try
            {
                await EmployeeSeeds.SeedTenantAsync(tenantId, token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "the built-in employees of tenant " + tenantId + " could not all be created; the next start adds them: " + ex.Message);
            }
        }

        /// <summary>
        /// Change a tenant's lifecycle state and record a tenant.state_changed event.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="request">New state, reason and deletion date.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated tenant, or null when it does not exist.</returns>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        /// <exception cref="ArgumentException">PendingDeletion without a future DeletionScheduledUtc, or a reason over 1024 characters.</exception>
        /// <exception cref="UnauthorizedAccessException">A protected tenant cannot leave Active.</exception>
        public async Task<TenantMetadata?> SetStateAsync(string tenantId, TenantStateRequest request, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (request.Reason != null && request.Reason.Length > TenantMetadata.MaxStateReasonLength)
                throw new ArgumentException("Reason is at most " + TenantMetadata.MaxStateReasonLength + " characters.", nameof(request.Reason));
            if (request.State == TenantStateEnum.PendingDeletion && (!request.DeletionScheduledUtc.HasValue || request.DeletionScheduledUtc.Value.ToUniversalTime() <= DateTime.UtcNow))
                throw new ArgumentException("DeletionScheduledUtc must be a future time for PendingDeletion.", nameof(request.DeletionScheduledUtc));

            TenantMetadata? tenant = await _Database.Tenants.ReadAsync(tenantId, token).ConfigureAwait(false);
            if (tenant == null) return null;
            if (tenant.IsProtected && request.State != TenantStateEnum.Active)
                throw new UnauthorizedAccessException("A protected tenant cannot be suspended or deleted.");

            TenantStateEnum previous = tenant.State;
            tenant.State = request.State;
            tenant.StateReason = String.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
            tenant.StateChangedUtc = DateTime.UtcNow;
            tenant.DeletionScheduledUtc = request.State == TenantStateEnum.PendingDeletion ? request.DeletionScheduledUtc!.Value.ToUniversalTime() : null;
            tenant = await _Database.Tenants.UpdateAsync(tenant, token).ConfigureAwait(false);

            if (!tenant.AllowsAccess && HarborLinks != null)
            {
                try { await HarborLinks.CloseTenantLinksAsync(tenant.Id, token).ConfigureAwait(false); }
                catch (Exception ex) when (!(ex is OperationCanceledException)) { _Logging.Warn(_Header + "closing Harbor links of tenant " + tenant.Id + " failed: " + ex.Message); }
            }

            ArmadaEvent evt = new ArmadaEvent(StateChangedEventType, "Tenant " + tenant.Id + " changed from " + previous + " to " + tenant.State
                + (tenant.StateReason != null ? ": " + tenant.StateReason : ""));
            evt.TenantId = tenant.Id;
            try
            {
                await _Database.Events.CreateAsync(evt, token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "recording the state change of tenant " + tenant.Id + " failed: " + ex.Message);
            }
            _Logging.Info(_Header + "tenant " + tenant.Id + " is now " + tenant.State);
            return tenant;
        }

        /// <summary>
        /// Report what a tenant has now and used in a range.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="fromUtc">Range start; defaults to 30 days before <paramref name="toUtc"/>.</param>
        /// <param name="toUtc">Range end (exclusive); defaults to now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The summary.</returns>
        /// <exception cref="ArgumentNullException">The tenant id is missing.</exception>
        /// <exception cref="ArgumentException">The range is empty or reversed.</exception>
        public async Task<TenantUsageSummary> GetUsageAsync(string tenantId, DateTime? fromUtc, DateTime? toUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            DateTime to = (toUtc ?? DateTime.UtcNow).ToUniversalTime();
            DateTime from = (fromUtc ?? to - DefaultUsageRange).ToUniversalTime();
            if (from >= to) throw new ArgumentException("fromUtc must be before toUtc.", nameof(fromUtc));

            TenantUsageSummary summary = new TenantUsageSummary { TenantId = tenantId, FromUtc = from, ToUtc = to };
            summary.Users = await TenantEntitlementGuard.CountAsync(_Database, tenantId, TenantLimitKindEnum.Users, token).ConfigureAwait(false);
            summary.Captains = await _Database.Tenants.CountRowsAsync(tenantId, "captains", null, null, token).ConfigureAwait(false);
            List<Harbor> harbors = await _Database.Harbors.EnumerateAsync(tenantId, token).ConfigureAwait(false);
            summary.Harbors = harbors.Count;
            summary.HarborsConnected = harbors.Count(h => h.ConnectionStatus == HarborConnectionStatusEnum.Connected);
            summary.Vessels = await _Database.Tenants.CountRowsAsync(tenantId, "vessels", null, null, token).ConfigureAwait(false);
            summary.Fleets = await _Database.Tenants.CountRowsAsync(tenantId, "fleets", null, null, token).ConfigureAwait(false);
            summary.Employees = await TenantEntitlementGuard.CountAsync(_Database, tenantId, TenantLimitKindEnum.Employees, token).ConfigureAwait(false);
            summary.Executives = await TenantEntitlementGuard.CountAsync(_Database, tenantId, TenantLimitKindEnum.Executives, token).ConfigureAwait(false);
            summary.MissionsTotal = await _Database.Tenants.CountRowsAsync(tenantId, "missions", null, null, token).ConfigureAwait(false);
            summary.MissionsInRange = await _Database.Tenants.CountRowsAsync(tenantId, "missions", from, to, token).ConfigureAwait(false);
            summary.VoyagesTotal = await _Database.Tenants.CountRowsAsync(tenantId, "voyages", null, null, token).ConfigureAwait(false);
            summary.VoyagesInRange = await _Database.Tenants.CountRowsAsync(tenantId, "voyages", from, to, token).ConfigureAwait(false);
            summary.InputTokensInRange = await _Database.Tenants.SumTokenUsageAsync(tenantId, "input_tokens", from, to, token).ConfigureAwait(false);
            summary.OutputTokensInRange = await _Database.Tenants.SumTokenUsageAsync(tenantId, "output_tokens", from, to, token).ConfigureAwait(false);
            summary.ArtifactStorageBytes = await _Database.Artifacts.SumBytesByTenantAsync(tenantId, token).ConfigureAwait(false);
            summary.ScratchStorageBytes = await _Database.ScratchWorkspaces.SumBytesAsync(tenantId, token).ConfigureAwait(false);
            summary.WakesInRange = await _Database.Tenants.CountRowsAsync(tenantId, "wakes", from, to, token).ConfigureAwait(false);
            summary.A2ATasksInRange = await _Database.Insights.CountRemoteTasksAsync(tenantId, from, to, token).ConfigureAwait(false);
            summary.ToolServers = await TenantEntitlementGuard.CountAsync(_Database, tenantId, TenantLimitKindEnum.ToolServers, token).ConfigureAwait(false);
            summary.Secrets = await TenantEntitlementGuard.CountAsync(_Database, tenantId, TenantLimitKindEnum.Secrets, token).ConfigureAwait(false);
            summary.Registries = await TenantEntitlementGuard.CountAsync(_Database, tenantId, TenantLimitKindEnum.Registries, token).ConfigureAwait(false);
            summary.ReleasesInRange = await _Database.Tenants.CountRowsAsync(tenantId, "releases", from, to, token).ConfigureAwait(false);
            return summary;
        }

        /// <summary>
        /// Check a user's password whatever the tenant's state. Returns Valid false for an unknown or inactive user or a
        /// wrong password; never says which.
        /// </summary>
        /// <param name="request">Tenant, email and password.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArgumentNullException">The request is missing.</exception>
        public async Task<PasswordVerifyResult> VerifyPasswordAsync(PasswordVerifyRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            PasswordVerifyResult invalid = new PasswordVerifyResult { Valid = false };
            if (String.IsNullOrEmpty(request.TenantId) || String.IsNullOrEmpty(request.Email) || String.IsNullOrEmpty(request.Password)) return invalid;
            if (String.Equals(request.TenantId, Constants.SystemTenantId, StringComparison.Ordinal)) return invalid;
            UserMaster? user = await _Database.Users.ReadByEmailAsync(request.TenantId, request.Email.Trim().ToLowerInvariant(), token).ConfigureAwait(false);
            if (user == null || !user.Active || String.Equals(user.Id, Constants.SystemUserId, StringComparison.Ordinal)) return invalid;
            if (!user.VerifyPassword(request.Password)) return invalid;
            TenantMetadata? tenant = await _Database.Tenants.ReadAsync(request.TenantId, token).ConfigureAwait(false);
            if (tenant == null) return invalid;
            return new PasswordVerifyResult
            {
                Valid = true,
                UserId = user.Id,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                IsTenantAdmin = user.IsAdmin || user.IsTenantAdmin,
                TenantState = tenant.State,
                TenantActive = tenant.Active
            };
        }

        #endregion

        #region Private-Methods

        private async Task RollBackAsync(string tenantId, string? userId, string? credentialId, bool tenantCreated)
        {
            try
            {
                if (credentialId != null) await _Database.Credentials.DeleteAsync(tenantId, credentialId).ConfigureAwait(false);
                if (userId != null) await _Database.Users.DeleteAsync(tenantId, userId).ConfigureAwait(false);
                if (tenantCreated) await _Database.Tenants.DeleteAsync(tenantId).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "rolling back the creation of tenant " + tenantId + " failed: " + ex.Message);
            }
        }

        private static bool LooksLikeEmail(string email)
        {
            if (String.IsNullOrEmpty(email) || email.Length > 320) return false;
            int at = email.IndexOf('@');
            if (at <= 0 || at != email.LastIndexOf('@') || at == email.Length - 1) return false;
            string domain = email.Substring(at + 1);
            return domain.Contains('.') && !domain.StartsWith(".", StringComparison.Ordinal) && !domain.EndsWith(".", StringComparison.Ordinal) && !email.Any(Char.IsWhiteSpace);
        }

        #endregion
    }
}
