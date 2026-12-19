namespace Test.Shared.Suites.Onboarding
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;

    /// <summary>
    /// An in-memory Admiral for the onboarding suites: tenants, users, session tokens, idempotent tenant creation,
    /// state, entitlements, exports and purge, with failure injection. Mirrors the 2.0.0 rule that sign-in to a tenant
    /// that is not active answers 403 with the state.
    /// </summary>
    public sealed class FakeAdmiralGateway : IAdmiralGateway
    {
        #region Public-Members

        /// <inheritdoc />
        public string AdmiralId { get; } = "adm_default";

        /// <inheritdoc />
        public string DisplayUrl { get; } = "https://admiral.example.test";

        /// <summary>
        /// Tenants by id.
        /// </summary>
        public Dictionary<string, FakeAdmiralTenant> Tenants { get; } = new Dictionary<string, FakeAdmiralTenant>(StringComparer.Ordinal);

        /// <summary>
        /// Users by id.
        /// </summary>
        public Dictionary<string, FakeAdmiralUser> Users { get; } = new Dictionary<string, FakeAdmiralUser>(StringComparer.Ordinal);

        /// <summary>
        /// Calls made, as "Method arg".
        /// </summary>
        public List<string> Calls { get; } = new List<string>();

        /// <summary>
        /// How many of the next tenant creations fail with 503.
        /// </summary>
        public int FailCreateTenant { get; set; } = 0;

        /// <summary>
        /// How many of the next state changes are applied and then answered by a timeout.
        /// </summary>
        public int LoseStateAnswers { get; set; } = 0;

        /// <summary>
        /// Runs when a tenant is read, with its id, or null.
        /// </summary>
        public Func<string, Task>? ReadingTenant { get; set; } = null;

        /// <summary>
        /// Status of the next purge call (0 for success).
        /// </summary>
        public int PurgeStatus { get; set; } = 0;

        /// <summary>
        /// How many tenants were actually created (not idempotent repeats).
        /// </summary>
        public int TenantsCreated { get; private set; } = 0;

        #endregion

        #region Private-Members

        private readonly object _Lock = new object();
        private readonly Dictionary<string, string> _Tokens = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, AdmiralTenantCreateResult> _Idempotent = new Dictionary<string, AdmiralTenantCreateResult>(StringComparer.Ordinal);
        private readonly Dictionary<string, AdmiralCredential> _Credentials = new Dictionary<string, AdmiralCredential>(StringComparer.Ordinal);
        private readonly List<TenantExport> _Exports = new List<TenantExport>();
        private int _Sequence = 0;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Set a tenant's state directly (as an Admiral operator would).
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="state">State.</param>
        /// <param name="reason">Reason.</param>
        public void ForceState(string tenantId, AdmiralTenantStateEnum state, string? reason)
        {
            lock (_Lock)
            {
                Tenants[tenantId].Tenant.State = state;
                Tenants[tenantId].Tenant.StateReason = reason;
            }
        }

        /// <summary>
        /// The user with an email in a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="email">Email.</param>
        /// <returns>User or null.</returns>
        public FakeAdmiralUser? FindUser(string tenantId, string email)
        {
            lock (_Lock)
            {
                return Users.Values.FirstOrDefault(u => u.User.TenantId == tenantId && String.Equals(u.User.Email, email, StringComparison.OrdinalIgnoreCase));
            }
        }

        /// <summary>
        /// Add a user directly.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="email">Email.</param>
        /// <param name="password">Password.</param>
        /// <param name="tenantAdmin">Tenant admin.</param>
        /// <returns>The user.</returns>
        public AdmiralUser AddUser(string tenantId, string email, string password, bool tenantAdmin)
        {
            lock (_Lock)
            {
                AdmiralUser user = new AdmiralUser { Id = "usr_" + Next(), TenantId = tenantId, Email = email, IsTenantAdmin = tenantAdmin, Active = true };
                Users[user.Id] = new FakeAdmiralUser { User = user, Password = password };
                return user;
            }
        }

        /// <summary>
        /// Add a tenant directly.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <returns>The tenant.</returns>
        public AdmiralTenant AddTenant(string name)
        {
            lock (_Lock)
            {
                AdmiralTenant tenant = new AdmiralTenant { Id = "ten_" + Next(), Name = name };
                Tenants[tenant.Id] = new FakeAdmiralTenant { Tenant = tenant };
                return tenant;
            }
        }

        /// <inheritdoc />
        public Task<List<TenantChoice>> LookupTenantsAsync(string email, CancellationToken token = default)
        {
            lock (_Lock)
            {
                Calls.Add("Lookup " + email);
                List<TenantChoice> found = Users.Values
                    .Where(u => String.Equals(u.User.Email, email, StringComparison.OrdinalIgnoreCase) && Tenants.ContainsKey(u.User.TenantId))
                    .Select(u => new TenantChoice { Id = u.User.TenantId, Name = Tenants[u.User.TenantId].Tenant.Name })
                    .ToList();
                return Task.FromResult(found);
            }
        }

        /// <inheritdoc />
        public Task<AdmiralSignIn?> AuthenticateAsync(string tenantId, string email, string password, CancellationToken token = default)
        {
            lock (_Lock)
            {
                Calls.Add("Authenticate " + tenantId);
                FakeAdmiralUser? user = FindUser(tenantId, email);
                if (user == null || !user.User.Active || user.Password != password) return Task.FromResult<AdmiralSignIn?>(null);
                AdmiralTenant tenant = Tenants[tenantId].Tenant;
                if (tenant.State != AdmiralTenantStateEnum.Active)
                {
                    return Task.FromResult<AdmiralSignIn?>(new AdmiralSignIn { TenantBlocked = true, AccountState = tenant.State, StateReason = tenant.StateReason });
                }

                string issued = "tok_" + Next();
                _Tokens[issued] = user.User.Id;
                return Task.FromResult<AdmiralSignIn?>(new AdmiralSignIn { Token = issued });
            }
        }

        /// <inheritdoc />
        public Task<VerifyPasswordResult> VerifyPasswordAsync(string tenantId, string email, string password, CancellationToken token = default)
        {
            lock (_Lock)
            {
                Calls.Add("VerifyPassword " + tenantId);
                FakeAdmiralUser? user = FindUser(tenantId, email);
                if (user == null || !user.User.Active || user.Password != password) return Task.FromResult(new VerifyPasswordResult { Valid = false });
                AdmiralTenant tenant = Tenants[tenantId].Tenant;
                return Task.FromResult(new VerifyPasswordResult
                {
                    Valid = true,
                    UserId = user.User.Id,
                    Email = user.User.Email,
                    FirstName = user.User.FirstName,
                    LastName = user.User.LastName,
                    IsTenantAdmin = user.User.IsTenantAdmin,
                    TenantState = tenant.State,
                    TenantActive = tenant.Active
                });
            }
        }

        /// <inheritdoc />
        public Task<AdmiralIdentity> WhoAmIAsync(string userToken, CancellationToken token = default)
        {
            lock (_Lock)
            {
                AdmiralUser user = UserFor(userToken);
                return Task.FromResult(new AdmiralIdentity
                {
                    UserId = user.Id,
                    TenantId = user.TenantId,
                    TenantName = Tenants[user.TenantId].Tenant.Name,
                    Email = user.Email,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    IsTenantAdmin = user.IsTenantAdmin
                });
            }
        }

        /// <inheritdoc />
        public Task<AdmiralTenantCreateResult> CreateTenantAsync(AdmiralTenantCreateRequest request, string idempotencyKey, CancellationToken token = default)
        {
            lock (_Lock)
            {
                Calls.Add("CreateTenant " + idempotencyKey);
                if (FailCreateTenant > 0)
                {
                    FailCreateTenant--;
                    throw new AdmiralGatewayException(503, "The Admiral is restarting.");
                }

                if (_Idempotent.TryGetValue(idempotencyKey, out AdmiralTenantCreateResult? earlier)) return Task.FromResult(earlier);
                AdmiralTenant tenant = AddTenant(request.Name);
                AdmiralUser owner = AddUser(tenant.Id, request.Owner!.Email!, request.Owner.Password!, true);
                owner.FirstName = request.Owner.FirstName;
                owner.LastName = request.Owner.LastName;
                AdmiralTenantCreateResult result = new AdmiralTenantCreateResult { Id = tenant.Id, Name = tenant.Name, OwnerUserId = owner.Id, OwnerEmail = owner.Email };
                _Idempotent[idempotencyKey] = result;
                TenantsCreated++;
                return Task.FromResult(result);
            }
        }

        /// <inheritdoc />
        public async Task<AdmiralTenant?> GetTenantAsync(string tenantId, CancellationToken token = default)
        {
            if (ReadingTenant != null) await ReadingTenant(tenantId).ConfigureAwait(false);
            lock (_Lock)
            {
                return Tenants.TryGetValue(tenantId, out FakeAdmiralTenant? found) ? found.Tenant : null;
            }
        }

        /// <inheritdoc />
        public Task<AdmiralTenant> SetTenantStateAsync(string tenantId, AdmiralTenantStateRequest request, CancellationToken token = default)
        {
            lock (_Lock)
            {
                Calls.Add("SetState " + tenantId + " " + request.State);
                if (!Tenants.TryGetValue(tenantId, out FakeAdmiralTenant? found)) throw new AdmiralGatewayException(404, "No such tenant.");
                found.Tenant.State = request.State;
                found.Tenant.StateReason = request.Reason;
                found.Tenant.DeletionScheduledUtc = request.DeletionScheduledUtc;
                if (LoseStateAnswers > 0)
                {
                    LoseStateAnswers--;
                    throw new AdmiralGatewayException(0, "The request timed out.");
                }

                return Task.FromResult(found.Tenant);
            }
        }

        /// <inheritdoc />
        public Task<TenantEntitlements> SetEntitlementsAsync(string tenantId, TenantEntitlements entitlements, CancellationToken token = default)
        {
            lock (_Lock)
            {
                Calls.Add("SetEntitlements " + tenantId + " " + entitlements.PlanName);
                if (!Tenants.TryGetValue(tenantId, out FakeAdmiralTenant? found)) throw new AdmiralGatewayException(404, "No such tenant.");
                found.Entitlements = entitlements;
                return Task.FromResult(entitlements);
            }
        }

        /// <inheritdoc />
        public Task<TenantUsage> GetUsageAsync(string tenantId, string? userToken, CancellationToken token = default)
        {
            lock (_Lock)
            {
                return Task.FromResult(new TenantUsage { TenantId = tenantId, Users = Users.Values.Count(u => u.User.TenantId == tenantId) });
            }
        }

        /// <inheritdoc />
        public Task<TenantPurgeReceipt> PurgeTenantAsync(string tenantId, CancellationToken token = default)
        {
            lock (_Lock)
            {
                Calls.Add("Purge " + tenantId);
                if (PurgeStatus != 0) throw new AdmiralGatewayException(PurgeStatus, "Purge failed with " + PurgeStatus + ".");
                if (!Tenants.Remove(tenantId)) throw new AdmiralGatewayException(404, "No such tenant.");
                foreach (string userId in Users.Values.Where(u => u.User.TenantId == tenantId).Select(u => u.User.Id).ToList()) Users.Remove(userId);
                return Task.FromResult(new TenantPurgeReceipt { TenantId = tenantId, PurgedUtc = DateTime.UtcNow });
            }
        }

        /// <inheritdoc />
        public Task<List<AdmiralUser>> ListUsersAsync(string userToken, CancellationToken token = default)
        {
            lock (_Lock)
            {
                AdmiralUser me = UserFor(userToken);
                return Task.FromResult(Users.Values.Where(u => u.User.TenantId == me.TenantId).Select(u => u.User).ToList());
            }
        }

        /// <inheritdoc />
        public Task<AdmiralUser?> GetUserAsync(string userId, string? userToken, CancellationToken token = default)
        {
            lock (_Lock)
            {
                return Task.FromResult(Users.TryGetValue(userId, out FakeAdmiralUser? found) ? found.User : null);
            }
        }

        /// <inheritdoc />
        public Task<AdmiralUser> UpdateUserAsync(string userId, AdmiralUserUpdate update, string? userToken, CancellationToken token = default)
        {
            lock (_Lock)
            {
                Calls.Add("UpdateUser " + userId + (userToken == null ? " sysadmin" : ""));
                FakeAdmiralUser found = Users[userId];
                found.User.Email = update.Email;
                found.User.FirstName = update.FirstName;
                found.User.LastName = update.LastName;
                found.User.IsTenantAdmin = update.IsTenantAdmin;
                found.User.Active = update.Active;
                if (update.Password != null) found.Password = update.Password;
                return Task.FromResult(found.User);
            }
        }

        /// <inheritdoc />
        public Task<AdmiralUser> CreateUserAsync(AdmiralUserUpdate create, CancellationToken token = default)
        {
            lock (_Lock)
            {
                Calls.Add("CreateUser " + create.Email);
                AdmiralUser user = AddUser(create.TenantId!, create.Email, create.Password!, create.IsTenantAdmin);
                user.FirstName = create.FirstName;
                user.LastName = create.LastName;
                return Task.FromResult(user);
            }
        }

        /// <summary>
        /// Account notices whose emails were not sent yet.
        /// </summary>
        public List<AccountNotice> UnsentNotices { get; } = new List<AccountNotice>();

        /// <inheritdoc />
        public Task<List<AccountNotice>> ListUnsentAccountNoticesAsync(CancellationToken token = default)
        {
            lock (_Lock)
            {
                return Task.FromResult(new List<AccountNotice>(UnsentNotices));
            }
        }

        /// <inheritdoc />
        public Task MarkAccountNoticeSentAsync(string noticeId, CancellationToken token = default)
        {
            lock (_Lock)
            {
                UnsentNotices.RemoveAll(n => n.Id == noticeId);
                return Task.CompletedTask;
            }
        }

        /// <inheritdoc />
        public Task ChangePasswordAsync(string userToken, string currentPassword, string newPassword, CancellationToken token = default)
        {
            lock (_Lock)
            {
                AdmiralUser user = UserFor(userToken);
                if (Users[user.Id].Password != currentPassword) throw new AdmiralGatewayException(403, "The current password is incorrect.");
                Users[user.Id].Password = newPassword;
                return Task.CompletedTask;
            }
        }

        /// <inheritdoc />
        public Task<PortalExecutives> GetExecutivesAsync(string userToken, CancellationToken token = default)
        {
            lock (_Lock)
            {
                UserFor(userToken);
                return Task.FromResult(new PortalExecutives { BuiltInName = "Armada", Others = 0 });
            }
        }

        /// <inheritdoc />
        public Task<List<AdmiralCredential>> ListCredentialsAsync(string userToken, CancellationToken token = default)
        {
            lock (_Lock)
            {
                AdmiralUser me = UserFor(userToken);
                return Task.FromResult(_Credentials.Values.Where(c => c.TenantId == me.TenantId).Select(c => new AdmiralCredential { Id = c.Id, TenantId = c.TenantId, UserId = c.UserId, Name = c.Name, Active = c.Active }).ToList());
            }
        }

        /// <inheritdoc />
        public Task<AdmiralCredential> CreateCredentialAsync(string userToken, string tenantId, string userId, string name, CancellationToken token = default)
        {
            lock (_Lock)
            {
                UserFor(userToken);
                AdmiralCredential credential = new AdmiralCredential { Id = "crd_" + Next(), TenantId = tenantId, UserId = userId, Name = name, BearerToken = "bearer_" + Next() };
                _Credentials[credential.Id] = credential;
                return Task.FromResult(credential);
            }
        }

        /// <inheritdoc />
        public Task DeleteCredentialAsync(string userToken, string credentialId, CancellationToken token = default)
        {
            lock (_Lock)
            {
                UserFor(userToken);
                if (!_Credentials.Remove(credentialId)) throw new AdmiralGatewayException(404, "No such credential.");
                return Task.CompletedTask;
            }
        }

        /// <inheritdoc />
        public Task<TenantExport> StartExportAsync(string tenantId, string? userToken, CancellationToken token = default)
        {
            lock (_Lock)
            {
                Calls.Add("StartExport " + tenantId + (userToken == null ? " sysadmin" : ""));
                TenantExport export = new TenantExport { Id = "exp_" + Next(), TenantId = tenantId, Status = TenantExportStatusEnum.Completed, SizeBytes = 5 };
                _Exports.Add(export);
                return Task.FromResult(export);
            }
        }

        /// <inheritdoc />
        public Task<List<TenantExport>> ListExportsAsync(string tenantId, string? userToken, CancellationToken token = default)
        {
            lock (_Lock)
            {
                return Task.FromResult(_Exports.Where(e => e.TenantId == tenantId).ToList());
            }
        }

        /// <inheritdoc />
        public Task<AdmiralDownload> DownloadExportAsync(string tenantId, string exportId, string? userToken, CancellationToken token = default)
        {
            lock (_Lock)
            {
                if (!_Exports.Any(e => e.Id == exportId && e.TenantId == tenantId)) throw new AdmiralGatewayException(404, "No such export.");
                byte[] data = Encoding.UTF8.GetBytes("PK-fake-zip-" + exportId);
                return Task.FromResult(new AdmiralDownload(new MemoryStream(data), "application/zip", data.Length, exportId + ".zip"));
            }
        }

        /// <inheritdoc />
        public Task<string?> GetVersionAsync(CancellationToken token = default)
        {
            return Task.FromResult<string?>("2.0.0");
        }

        /// <inheritdoc />
        public Task<List<string>> ListRecentFailedMissionIdsAsync(string userToken, int count, CancellationToken token = default)
        {
            return Task.FromResult(new List<string> { "msn_failed1" });
        }

        #endregion

        #region Private-Methods

        private AdmiralUser UserFor(string userToken)
        {
            if (!_Tokens.TryGetValue(userToken ?? "", out string? userId) || !Users.ContainsKey(userId)) throw new AdmiralGatewayException(401, "Not signed in.");
            AdmiralUser user = Users[userId].User;
            if (Tenants[user.TenantId].Tenant.State != AdmiralTenantStateEnum.Active) throw new AdmiralGatewayException(403, "The tenant is not active.");
            return user;
        }

        private string Next()
        {
            _Sequence++;
            return _Sequence.ToString("D6");
        }

        #endregion
    }
}
