namespace Armada.Onboarding.Admiral
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Every call the onboarding service makes to one Admiral. A <c>userToken</c> argument is the signed-in person's
    /// Admiral session token; where it is optional, null calls as the onboarding sysadmin. Failures throw
    /// <see cref="AdmiralGatewayException"/>.
    /// </summary>
    public interface IAdmiralGateway
    {
        /// <summary>
        /// Admiral id (adm_ prefix).
        /// </summary>
        string AdmiralId { get; }

        /// <summary>
        /// URL people use to reach this Admiral.
        /// </summary>
        string DisplayUrl { get; }

        /// <summary>
        /// Active tenants in which a user with the email exists (POST /api/v1/tenants/lookup).
        /// </summary>
        /// <param name="email">Email.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Tenants.</returns>
        Task<List<TenantChoice>> LookupTenantsAsync(string email, CancellationToken token = default);

        /// <summary>
        /// Sign in (POST /api/v1/authenticate). Null when the Admiral refuses the credentials (or the tenant is not active).
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="email">Email.</param>
        /// <param name="password">Password.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Session token, or null.</returns>
        Task<AdmiralSignIn?> AuthenticateAsync(string tenantId, string email, string password, CancellationToken token = default);

        /// <summary>
        /// Check a password whatever the tenant state (POST /api/v1/users/verify-password, sysadmin, 2.0.0).
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="email">Email.</param>
        /// <param name="password">Password.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Result.</returns>
        Task<VerifyPasswordResult> VerifyPasswordAsync(string tenantId, string email, string password, CancellationToken token = default);

        /// <summary>
        /// Who a session token belongs to (GET /api/v1/whoami).
        /// </summary>
        /// <param name="userToken">Admiral session token.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Identity.</returns>
        Task<AdmiralIdentity> WhoAmIAsync(string userToken, CancellationToken token = default);

        /// <summary>
        /// Create a tenant with its owner (POST /api/v1/tenants with Owner and Idempotency-Key, sysadmin, 2.0.0).
        /// </summary>
        /// <param name="request">Request.</param>
        /// <param name="idempotencyKey">Idempotency key.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Created tenant.</returns>
        Task<AdmiralTenantCreateResult> CreateTenantAsync(AdmiralTenantCreateRequest request, string idempotencyKey, CancellationToken token = default);

        /// <summary>
        /// Read a tenant with its state (GET /api/v1/tenants/{id}, sysadmin). Null when not found.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Tenant or null.</returns>
        Task<AdmiralTenant?> GetTenantAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// Set a tenant's state (PUT /api/v1/tenants/{id}/state, sysadmin, 2.0.0).
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="request">State.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Tenant.</returns>
        Task<AdmiralTenant> SetTenantStateAsync(string tenantId, AdmiralTenantStateRequest request, CancellationToken token = default);

        /// <summary>
        /// Replace a tenant's entitlements (PUT /api/v1/tenants/{id}/entitlements, sysadmin, 2.0.0).
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="entitlements">Entitlements.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Stored entitlements.</returns>
        Task<TenantEntitlements> SetEntitlementsAsync(string tenantId, TenantEntitlements entitlements, CancellationToken token = default);

        /// <summary>
        /// Tenant usage summary for the last 30 days (GET /api/v1/tenants/{id}/usage, 2.0.0).
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="userToken">Tenant admin's token, or null for the sysadmin.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Usage.</returns>
        Task<TenantUsage> GetUsageAsync(string tenantId, string? userToken, CancellationToken token = default);

        /// <summary>
        /// Purge a tenant (DELETE /api/v1/tenants/{id}?purge=true, sysadmin, 2.0.0).
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Receipt.</returns>
        Task<TenantPurgeReceipt> PurgeTenantAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// Users visible to the token (GET /api/v1/users): a tenant admin sees the tenant's users.
        /// </summary>
        /// <param name="userToken">Admiral session token.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Users.</returns>
        Task<List<AdmiralUser>> ListUsersAsync(string userToken, CancellationToken token = default);

        /// <summary>
        /// Read a user (GET /api/v1/users/{id}). Null when not found.
        /// </summary>
        /// <param name="userId">User id.</param>
        /// <param name="userToken">Admiral session token, or null for the sysadmin.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>User or null.</returns>
        Task<AdmiralUser?> GetUserAsync(string userId, string? userToken, CancellationToken token = default);

        /// <summary>
        /// Replace a user's fields (PUT /api/v1/users/{id}). With the service credential, a Password sets a new password. The
        /// service credential makes the change for a person too, because the person's session in the portal is not elevated:
        /// the session must be good, and belong to the user or to an administrator of the user's tenant.
        /// </summary>
        /// <param name="userId">User id.</param>
        /// <param name="update">Full user body.</param>
        /// <param name="userToken">Admiral session token, or null for the sysadmin.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>User.</returns>
        Task<AdmiralUser> UpdateUserAsync(string userId, AdmiralUserUpdate update, string? userToken, CancellationToken token = default);

        /// <summary>
        /// Create a user (POST /api/v1/users, sysadmin).
        /// </summary>
        /// <param name="create">User body with TenantId and Password.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>User.</returns>
        Task<AdmiralUser> CreateUserAsync(AdmiralUserUpdate create, CancellationToken token = default);

        /// <summary>
        /// Notices of administrators' accounts changed from outside their tenant whose emails were not sent yet
        /// (GET /api/v1/account-notices?unsent=true, 2.0.0).
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Up to 100 notices.</returns>
        Task<List<AccountNotice>> ListUnsentAccountNoticesAsync(CancellationToken token = default);

        /// <summary>
        /// Record that the emails of a notice were sent (POST /api/v1/account-notices/{id}/sent, 2.0.0).
        /// </summary>
        /// <param name="noticeId">Notice id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task MarkAccountNoticeSentAsync(string noticeId, CancellationToken token = default);

        /// <summary>
        /// Change the caller's own password (PUT /api/v1/account/password).
        /// </summary>
        /// <param name="userToken">Admiral session token.</param>
        /// <param name="currentPassword">Current password.</param>
        /// <param name="newPassword">New password.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task ChangePasswordAsync(string userToken, string currentPassword, string newPassword, CancellationToken token = default);

        /// <summary>
        /// The executives the person can talk to (POST /api/v1/executives/enumerate): the built-in one and how many others.
        /// </summary>
        /// <param name="userToken">Admiral session token.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The executives.</returns>
        Task<PortalExecutives> GetExecutivesAsync(string userToken, CancellationToken token = default);

        /// <summary>
        /// Credentials visible to the token (GET /api/v1/credentials), tokens redacted.
        /// </summary>
        /// <param name="userToken">Admiral session token.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Credentials.</returns>
        Task<List<AdmiralCredential>> ListCredentialsAsync(string userToken, CancellationToken token = default);

        /// <summary>
        /// Create a credential for the user of an Admiral session (POST /api/v1/credentials, made with the provisioning
        /// credential); the response carries the bearer token once.
        /// </summary>
        /// <param name="userToken">Admiral session token.</param>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="userId">User id.</param>
        /// <param name="name">Name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Credential with its token.</returns>
        Task<AdmiralCredential> CreateCredentialAsync(string userToken, string tenantId, string userId, string name, CancellationToken token = default);

        /// <summary>
        /// Delete a credential (DELETE /api/v1/credentials/{id}).
        /// </summary>
        /// <param name="userToken">Admiral session token.</param>
        /// <param name="credentialId">Credential id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task DeleteCredentialAsync(string userToken, string credentialId, CancellationToken token = default);

        /// <summary>
        /// Start a tenant export (POST /api/v1/tenants/{id}/exports, 2.0.0).
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="userToken">Tenant admin's token, or null for the sysadmin.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Export.</returns>
        Task<TenantExport> StartExportAsync(string tenantId, string? userToken, CancellationToken token = default);

        /// <summary>
        /// List tenant exports (GET /api/v1/tenants/{id}/exports, 2.0.0).
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="userToken">Tenant admin's token, or null for the sysadmin.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Exports.</returns>
        Task<List<TenantExport>> ListExportsAsync(string tenantId, string? userToken, CancellationToken token = default);

        /// <summary>
        /// Open a completed export's zip (GET /api/v1/tenants/{id}/exports/{exportId}/download, 2.0.0).
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="exportId">Export id.</param>
        /// <param name="userToken">Tenant admin's token, or null for the sysadmin.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Download; dispose it.</returns>
        Task<AdmiralDownload> DownloadExportAsync(string tenantId, string exportId, string? userToken, CancellationToken token = default);

        /// <summary>
        /// Admiral version (GET /api/v1/status/health). Null when unreachable.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Version or null.</returns>
        Task<string?> GetVersionAsync(CancellationToken token = default);

        /// <summary>
        /// Ids of the caller's most recent failed missions (GET /api/v1/missions?status=Failed).
        /// </summary>
        /// <param name="userToken">Admiral session token.</param>
        /// <param name="count">How many.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Mission ids.</returns>
        Task<List<string>> ListRecentFailedMissionIdsAsync(string userToken, int count, CancellationToken token = default);
    }
}
