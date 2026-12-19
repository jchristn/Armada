namespace Armada.Onboarding.Admiral
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Settings;
    using CoreModels = Armada.Core.Models;

    /// <summary>
    /// <see cref="IAdmiralGateway"/> over HTTP through <c>Armada.Client</c>. The two reads the client does not have
    /// (a single tenant and a single user) are called with <see cref="HttpClient"/> directly.
    /// Thread-safe: every call builds its own request and shares one connection pool.
    /// </summary>
    public class AdmiralGateway : IAdmiralGateway, IDisposable
    {
        #region Public-Members

        /// <inheritdoc />
        public string AdmiralId
        {
            get { return _Entry.Id; }
        }

        /// <inheritdoc />
        public string DisplayUrl
        {
            get { return _Entry.DisplayUrl; }
        }

        #endregion

        #region Private-Members

        private const string _UserAgent = "Armada-Onboarding";
        private readonly AdmiralEntry _Entry;
        private readonly HttpMessageHandler _Handler;
        private readonly HttpClient _Http;
        private bool _Disposed = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="entry">Admiral settings (base URL and sysadmin token).</param>
        /// <param name="handler">HTTP handler to share, or null for a new pooled handler.</param>
        /// <exception cref="ArgumentNullException">The entry is null.</exception>
        public AdmiralGateway(AdmiralEntry entry, HttpMessageHandler? handler = null)
        {
            _Entry = entry ?? throw new ArgumentNullException(nameof(entry));
            _Handler = handler ?? new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) };
            _Http = new HttpClient(_Handler, false);
            _Http.Timeout = TimeSpan.FromSeconds(100);
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<List<TenantChoice>> LookupTenantsAsync(string email, CancellationToken token = default)
        {
            using (ArmadaClient client = CreateClient(null, false))
            {
                CoreModels.TenantLookupResult? result = await CallAsync(() => client.Auth.LookupTenantsAsync(email, new CoreModels.PagedQuery { MaxResults = 100 }, token)).ConfigureAwait(false);
                if (result == null) return new List<TenantChoice>();
                return result.Tenants.Select(t => new TenantChoice { Id = t.Id, Name = t.Name }).ToList();
            }
        }

        /// <inheritdoc />
        public async Task<AdmiralSignIn?> AuthenticateAsync(string tenantId, string email, string password, CancellationToken token = default)
        {
            using (ArmadaClient client = CreateClient(null, false))
            {
                try
                {
                    CoreModels.AuthenticateResult? result = await client.Auth.AuthenticateAsync(new CoreModels.AuthenticateRequest { TenantId = tenantId, Email = email, Password = password }, token).ConfigureAwait(false);
                    if (result == null || !result.Success || String.IsNullOrEmpty(result.Token)) return null;
                    return new AdmiralSignIn { Token = result.Token, ExpiresUtc = result.ExpiresUtc };
                }
                catch (ArmadaApiException e) when (e.StatusCode == 403)
                {
                    // Right password, but the tenant is suspended or pending deletion: 403 with the state and no token.
                    CoreModels.AuthenticateResult? blocked = ReadBody<CoreModels.AuthenticateResult>(e.ResponseBody);
                    if (blocked == null || blocked.AccountState == null) return null;
                    return new AdmiralSignIn { TenantBlocked = true, AccountState = MapState(blocked.AccountState.Value), StateReason = blocked.StateReason };
                }
                catch (ArmadaApiException e) when (e.StatusCode == 401)
                {
                    return null;
                }
                catch (ArmadaApiException e)
                {
                    throw Translate(e);
                }
            }
        }

        /// <inheritdoc />
        public async Task<VerifyPasswordResult> VerifyPasswordAsync(string tenantId, string email, string password, CancellationToken token = default)
        {
            using (ArmadaClient client = CreateClient(null, true))
            {
                CoreModels.PasswordVerifyRequest request = new CoreModels.PasswordVerifyRequest { TenantId = tenantId, Email = email, Password = password };
                CoreModels.PasswordVerifyResult? result = await CallAsync(() => client.Tenants.VerifyPasswordAsync(request, token)).ConfigureAwait(false);
                if (result == null) return new VerifyPasswordResult { Valid = false };
                return new VerifyPasswordResult
                {
                    Valid = result.Valid,
                    UserId = result.UserId,
                    Email = result.Email,
                    FirstName = result.FirstName,
                    LastName = result.LastName,
                    IsTenantAdmin = result.IsTenantAdmin,
                    TenantState = result.TenantState.HasValue ? MapState(result.TenantState.Value) : null,
                    TenantActive = result.TenantActive ?? false
                };
            }
        }

        /// <inheritdoc />
        public async Task<AdmiralIdentity> WhoAmIAsync(string userToken, CancellationToken token = default)
        {
            using (ArmadaClient client = CreateClient(userToken, false))
            {
                CoreModels.WhoAmIResult? result = await CallAsync(() => client.Auth.WhoamiAsync(token)).ConfigureAwait(false);
                if (result == null || result.User == null || result.Tenant == null) throw new AdmiralGatewayException(502, "The Admiral returned no identity.");
                return new AdmiralIdentity
                {
                    UserId = result.User.Id,
                    TenantId = result.Tenant.Id,
                    TenantName = result.Tenant.Name,
                    Email = result.User.Email,
                    FirstName = result.User.FirstName,
                    LastName = result.User.LastName,
                    IsTenantAdmin = result.User.IsTenantAdmin || result.User.IsAdmin,
                    IsAdmin = result.User.IsAdmin
                };
            }
        }

        /// <inheritdoc />
        public async Task<AdmiralTenantCreateResult> CreateTenantAsync(AdmiralTenantCreateRequest request, string idempotencyKey, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            using (ArmadaClient client = CreateClient(null, true))
            {
                TenantCreateRequest body = new TenantCreateRequest
                {
                    Name = request.Name,
                    CreateCredential = request.CreateCredential,
                    CredentialName = request.CredentialName,
                    Owner = request.Owner == null ? null : new CoreModels.TenantOwnerRequest
                    {
                        Email = request.Owner.Email,
                        FirstName = request.Owner.FirstName,
                        LastName = request.Owner.LastName,
                        Password = request.Owner.Password
                    }
                };
                CoreModels.TenantCreateResult? created = await CallAsync(() => client.Tenants.CreateAsync(body, idempotencyKey, token)).ConfigureAwait(false);
                if (created == null) throw new AdmiralGatewayException(502, "The Admiral returned no tenant.");
                AdmiralTenantCreateResult result = new AdmiralTenantCreateResult { OwnerUserId = created.OwnerUserId, OwnerEmail = created.OwnerEmail };
                CopyTenant(created, result);
                return result;
            }
        }

        /// <inheritdoc />
        public async Task<AdmiralTenant?> GetTenantAsync(string tenantId, CancellationToken token = default)
        {
            // Armada.Client has no single-tenant read; GET /api/v1/tenants/{id} is called directly.
            try
            {
                return await SendAsync<AdmiralTenant>(HttpMethod.Get, "/api/v1/tenants/" + Uri.EscapeDataString(tenantId), null, null, null, token).ConfigureAwait(false);
            }
            catch (AdmiralGatewayException e) when (e.StatusCode == 404)
            {
                return null;
            }
        }

        /// <inheritdoc />
        public async Task<AdmiralTenant> SetTenantStateAsync(string tenantId, AdmiralTenantStateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            using (ArmadaClient client = CreateClient(null, true))
            {
                CoreModels.TenantStateRequest body = new CoreModels.TenantStateRequest
                {
                    State = Enum.Parse<TenantStateEnum>(request.State.ToString()),
                    Reason = request.Reason,
                    DeletionScheduledUtc = request.DeletionScheduledUtc
                };
                CoreModels.TenantMetadata? tenant = await CallAsync(() => client.Tenants.SetStateAsync(tenantId, body, token)).ConfigureAwait(false);
                if (tenant == null) throw new AdmiralGatewayException(502, "The Admiral returned no tenant.");
                AdmiralTenant result = new AdmiralTenant();
                CopyTenant(tenant, result);
                return result;
            }
        }

        /// <inheritdoc />
        public async Task<TenantEntitlements> SetEntitlementsAsync(string tenantId, TenantEntitlements entitlements, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(entitlements);
            using (ArmadaClient client = CreateClient(null, true))
            {
                CoreModels.TenantEntitlements body = new CoreModels.TenantEntitlements
                {
                    PlanName = entitlements.PlanName,
                    MaxUsers = entitlements.MaxUsers,
                    MaxCaptains = entitlements.MaxCaptains,
                    MaxHarbors = entitlements.MaxHarbors,
                    MaxVessels = entitlements.MaxVessels,
                    MaxEmployees = entitlements.MaxEmployees,
                    MaxExecutives = entitlements.MaxExecutives,
                    MaxShadowReplaysPerDay = entitlements.MaxShadowReplaysPerDay,
                    MaxPeers = entitlements.MaxPeers,
                    MaxPeerTasksPerHour = entitlements.MaxPeerTasksPerHour,
                    MaxConcurrentMissions = entitlements.MaxConcurrentMissions,
                    RetentionDays = entitlements.RetentionDays,
                    MaxArtifactStorageBytes = entitlements.MaxArtifactStorageBytes,
                    MaxScratchStorageBytes = entitlements.MaxScratchStorageBytes,
                    MaxToolServers = entitlements.MaxToolServers,
                    FindingRetentionDays = entitlements.FindingRetentionDays,
                    MessageRetentionDays = entitlements.MessageRetentionDays,
                    MaxSecrets = entitlements.MaxSecrets,
                    MaxRegistries = entitlements.MaxRegistries,
                    MaxStandingOrders = entitlements.MaxStandingOrders,
                    MaxWakesPerDay = entitlements.MaxWakesPerDay,
                    MaxTriggers = entitlements.MaxTriggers
                };
                CoreModels.TenantEntitlements? saved = await CallAsync(() => client.Tenants.SetEntitlementsAsync(tenantId, body, token)).ConfigureAwait(false);
                if (saved == null) throw new AdmiralGatewayException(502, "The Admiral returned no entitlements.");
                return new TenantEntitlements
                {
                    TenantId = tenantId,
                    PlanName = saved.PlanName,
                    MaxUsers = saved.MaxUsers,
                    MaxCaptains = saved.MaxCaptains,
                    MaxHarbors = saved.MaxHarbors,
                    MaxVessels = saved.MaxVessels,
                    MaxEmployees = saved.MaxEmployees,
                    MaxExecutives = saved.MaxExecutives,
                    MaxShadowReplaysPerDay = saved.MaxShadowReplaysPerDay,
                    MaxPeers = saved.MaxPeers,
                    MaxPeerTasksPerHour = saved.MaxPeerTasksPerHour,
                    MaxConcurrentMissions = saved.MaxConcurrentMissions,
                    RetentionDays = saved.RetentionDays,
                    MaxArtifactStorageBytes = saved.MaxArtifactStorageBytes,
                    MaxScratchStorageBytes = saved.MaxScratchStorageBytes,
                    MaxToolServers = saved.MaxToolServers,
                    FindingRetentionDays = saved.FindingRetentionDays,
                    MessageRetentionDays = saved.MessageRetentionDays,
                    MaxSecrets = saved.MaxSecrets,
                    MaxRegistries = saved.MaxRegistries,
                    MaxStandingOrders = saved.MaxStandingOrders,
                    MaxWakesPerDay = saved.MaxWakesPerDay,
                    MaxTriggers = saved.MaxTriggers,
                    LastUpdateUtc = saved.LastUpdateUtc
                };
            }
        }

        /// <inheritdoc />
        public async Task<TenantUsage> GetUsageAsync(string tenantId, string? userToken, CancellationToken token = default)
        {
            using (ArmadaClient client = CreateClient(userToken, true))
            {
                CoreModels.TenantUsageSummary? usage = await CallAsync(() => client.Tenants.GetUsageAsync(tenantId, null, null, token)).ConfigureAwait(false);
                if (usage == null) throw new AdmiralGatewayException(502, "The Admiral returned no usage.");
                return new TenantUsage
                {
                    TenantId = usage.TenantId,
                    FromUtc = usage.FromUtc,
                    ToUtc = usage.ToUtc,
                    Users = usage.Users,
                    Captains = usage.Captains,
                    Harbors = usage.Harbors,
                    HarborsConnected = usage.HarborsConnected,
                    Vessels = usage.Vessels,
                    Employees = usage.Employees,
                    Executives = usage.Executives,
                    Fleets = usage.Fleets,
                    MissionsTotal = usage.MissionsTotal,
                    MissionsInRange = usage.MissionsInRange,
                    VoyagesTotal = usage.VoyagesTotal,
                    VoyagesInRange = usage.VoyagesInRange,
                    InputTokensInRange = usage.InputTokensInRange,
                    OutputTokensInRange = usage.OutputTokensInRange,
                    ArtifactStorageBytes = usage.ArtifactStorageBytes,
                    ScratchStorageBytes = usage.ScratchStorageBytes,
                    ToolServers = usage.ToolServers,
                    Secrets = usage.Secrets,
                    Registries = usage.Registries,
                    ReleasesInRange = usage.ReleasesInRange,
                    WakesInRange = usage.WakesInRange,
                    A2ATasksInRange = usage.A2ATasksInRange
                };
            }
        }

        /// <inheritdoc />
        public async Task<TenantPurgeReceipt> PurgeTenantAsync(string tenantId, CancellationToken token = default)
        {
            using (ArmadaClient client = CreateClient(null, true))
            {
                CoreModels.TenantPurgeReceipt? receipt = await CallAsync(() => client.Tenants.PurgeAsync(tenantId, token)).ConfigureAwait(false);
                if (receipt == null) throw new AdmiralGatewayException(502, "The Admiral returned no purge receipt.");
                return new TenantPurgeReceipt
                {
                    TenantId = receipt.TenantId,
                    PurgedUtc = receipt.PurgedUtc,
                    FilesDeleted = receipt.FilesDeleted,
                    Tables = receipt.Tables.Select(t => new TenantPurgeTable { Table = t.Table, Rows = t.Rows }).ToList()
                };
            }
        }

        /// <inheritdoc />
        public async Task<List<AdmiralUser>> ListUsersAsync(string userToken, CancellationToken token = default)
        {
            using (ArmadaClient client = CreateClient(userToken, false))
            {
                CoreModels.EnumerationResult<CoreModels.UserMaster>? page = await CallAsync(() => client.Users.EnumerateAsync(new CoreModels.EnumerationQuery { MaxResults = 1000 }, token)).ConfigureAwait(false);
                if (page == null) return new List<AdmiralUser>();
                return page.Objects.Select(ToUser).ToList();
            }
        }

        /// <inheritdoc />
        public async Task<AdmiralUser?> GetUserAsync(string userId, string? userToken, CancellationToken token = default)
        {
            // Armada.Client has no single-user read yet; GET /api/v1/users/{id} is called directly.
            try
            {
                return await SendAsync<AdmiralUser>(HttpMethod.Get, "/api/v1/users/" + Uri.EscapeDataString(userId), null, userToken, null, token).ConfigureAwait(false);
            }
            catch (AdmiralGatewayException e) when (e.StatusCode == 404)
            {
                return null;
            }
        }

        /// <inheritdoc />
        public async Task<AdmiralUser> UpdateUserAsync(string userId, AdmiralUserUpdate update, string? userToken, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(update);
            if (userToken != null)
            {
                AdmiralIdentity person = await WhoAmIAsync(userToken, token).ConfigureAwait(false);
                AdmiralUser? target = await GetUserAsync(userId, userToken, token).ConfigureAwait(false);
                if (target == null || !String.Equals(target.TenantId, person.TenantId, StringComparison.Ordinal)) throw new AdmiralGatewayException(404, "No such user.");
                if (!person.IsTenantAdmin && (!String.Equals(target.Id, person.UserId, StringComparison.Ordinal) || update.IsTenantAdmin != target.IsTenantAdmin || update.Active != target.Active))
                    throw new AdmiralGatewayException(403, "Only an administrator of the tenant may change this.");
            }

            using (ArmadaClient client = CreateClient(null, true))
            {
                CoreModels.UserMaster? user = await CallAsync(() => client.Users.UpdateAsync(userId, ToUpsert(update), token)).ConfigureAwait(false);
                if (user == null) throw new AdmiralGatewayException(502, "The Admiral returned no user.");
                return ToUser(user);
            }
        }

        /// <inheritdoc />
        public async Task<AdmiralUser> CreateUserAsync(AdmiralUserUpdate create, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(create);
            using (ArmadaClient client = CreateClient(null, true))
            {
                CoreModels.UserMaster? user = await CallAsync(() => client.Users.CreateAsync(ToUpsert(create), token)).ConfigureAwait(false);
                if (user == null) throw new AdmiralGatewayException(502, "The Admiral returned no user.");
                return ToUser(user);
            }
        }

        /// <inheritdoc />
        public async Task<List<AccountNotice>> ListUnsentAccountNoticesAsync(CancellationToken token = default)
        {
            using (ArmadaClient client = CreateClient(null, true))
            {
                CoreModels.EnumerationResult<CoreModels.AccountNotice>? page = await CallAsync(() => client.Users.ListAccountNoticesAsync(true, new CoreModels.PagedQuery { MaxResults = 100 }, token)).ConfigureAwait(false);
                if (page == null) return new List<AccountNotice>();
                return page.Objects.Select(n => new AccountNotice
                {
                    Id = n.Id,
                    TenantId = n.TenantId,
                    Email = n.Email,
                    Change = n.Change,
                    BySignUpService = n.BySignUpService,
                    Recipients = n.Recipients,
                    HeldUntilUtc = n.HeldUntilUtc,
                    CreatedUtc = n.CreatedUtc
                }).ToList();
            }
        }

        /// <inheritdoc />
        public async Task MarkAccountNoticeSentAsync(string noticeId, CancellationToken token = default)
        {
            using (ArmadaClient client = CreateClient(null, true))
            {
                await CallAsync(() => client.Users.MarkAccountNoticeSentAsync(noticeId, token)).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task ChangePasswordAsync(string userToken, string currentPassword, string newPassword, CancellationToken token = default)
        {
            using (ArmadaClient client = CreateClient(userToken, false))
            {
                await CallAsync(() => client.Auth.ChangePasswordAsync(new CoreModels.PasswordChangeRequest { CurrentPassword = currentPassword, NewPassword = newPassword }, token)).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<PortalExecutives> GetExecutivesAsync(string userToken, CancellationToken token = default)
        {
            using (ArmadaClient client = CreateClient(userToken, false))
            {
                CoreModels.EnumerationResult<CoreModels.Employee>? builtIn = await CallAsync(() => client.Executives.EnumerateAsync(new CoreModels.EmployeeEnumerateRequest { IsBuiltIn = true, ExcludeRetired = true, MaxResults = 1 }, token)).ConfigureAwait(false);
                CoreModels.EnumerationResult<CoreModels.Employee>? others = await CallAsync(() => client.Executives.EnumerateAsync(new CoreModels.EmployeeEnumerateRequest { IsBuiltIn = false, ExcludeRetired = true, MaxResults = 1 }, token)).ConfigureAwait(false);
                return new PortalExecutives { BuiltInName = builtIn?.Objects.FirstOrDefault()?.Name, Others = others?.TotalRecords ?? 0 };
            }
        }

        /// <inheritdoc />
        public async Task<List<AdmiralCredential>> ListCredentialsAsync(string userToken, CancellationToken token = default)
        {
            using (ArmadaClient client = CreateClient(userToken, false))
            {
                CoreModels.EnumerationResult<CoreModels.Credential>? page = await CallAsync(() => client.Credentials.EnumerateAsync(new CoreModels.EnumerationQuery { MaxResults = 1000 }, token)).ConfigureAwait(false);
                if (page == null) return new List<AdmiralCredential>();
                return page.Objects.Where(c => c.Kind != Armada.Core.Enums.CredentialKindEnum.Session).Select(c => ToCredential(c, false)).ToList();
            }
        }

        /// <inheritdoc />
        public async Task<AdmiralCredential> CreateCredentialAsync(string userToken, string tenantId, string userId, string name, CancellationToken token = default)
        {
            // The portal holds no elevation of the person's session, so its provisioning credential makes the token, for the
            // person whose session is still good and for nobody else.
            using (ArmadaClient person = CreateClient(userToken, false))
            {
                CoreModels.WhoAmIResult? identity = await CallAsync(() => person.Auth.WhoamiAsync(token)).ConfigureAwait(false);
                if (identity?.User == null || !String.Equals(identity.User.Id, userId, StringComparison.Ordinal) || !String.Equals(identity.User.TenantId, tenantId, StringComparison.Ordinal))
                    throw new AdmiralGatewayException(401, "The Admiral session belongs to another user.");
            }

            using (ArmadaClient client = CreateClient(null, true))
            {
                CoreModels.Credential request = new CoreModels.Credential(tenantId, userId) { Name = name, Active = true };
                CoreModels.Credential? created = await CallAsync(() => client.Credentials.CreateAsync(request, token)).ConfigureAwait(false);
                if (created == null) throw new AdmiralGatewayException(502, "The Admiral returned no credential.");
                return ToCredential(created, true);
            }
        }

        /// <inheritdoc />
        public async Task DeleteCredentialAsync(string userToken, string credentialId, CancellationToken token = default)
        {
            using (ArmadaClient client = CreateClient(userToken, false))
            {
                await CallAsync(async () => { await client.Credentials.DeleteAsync(credentialId, token).ConfigureAwait(false); return true; }).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<TenantExport> StartExportAsync(string tenantId, string? userToken, CancellationToken token = default)
        {
            using (ArmadaClient client = CreateClient(userToken, true))
            {
                CoreModels.TenantExport? export = await CallAsync(() => client.Tenants.StartExportAsync(tenantId, token)).ConfigureAwait(false);
                if (export == null) throw new AdmiralGatewayException(502, "The Admiral returned no export.");
                return ToExport(export);
            }
        }

        /// <inheritdoc />
        public async Task<List<TenantExport>> ListExportsAsync(string tenantId, string? userToken, CancellationToken token = default)
        {
            using (ArmadaClient client = CreateClient(userToken, true))
            {
                CoreModels.EnumerationResult<CoreModels.TenantExport>? page = await CallAsync(() => client.Tenants.ListExportsAsync(tenantId, token)).ConfigureAwait(false);
                if (page == null) return new List<TenantExport>();
                return page.Objects.Select(ToExport).ToList();
            }
        }

        /// <inheritdoc />
        public async Task<AdmiralDownload> DownloadExportAsync(string tenantId, string exportId, string? userToken, CancellationToken token = default)
        {
            ArmadaClient client = CreateClient(userToken, true);
            HttpResponseMessage response;
            try
            {
                response = await client.Tenants.DownloadExportAsync(tenantId, exportId, token).ConfigureAwait(false);
            }
            catch (ArmadaApiException e)
            {
                client.Dispose();
                throw Translate(e);
            }
            catch (HttpRequestException e)
            {
                client.Dispose();
                throw new AdmiralGatewayException(0, "The Admiral could not be reached: " + e.Message, e);
            }

            System.IO.Stream stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            string contentType = response.Content.Headers.ContentType?.ToString() ?? "application/zip";
            return new AdmiralDownload(stream, contentType, response.Content.Headers.ContentLength, exportId + ".zip", response, client);
        }

        /// <inheritdoc />
        public async Task<string?> GetVersionAsync(CancellationToken token = default)
        {
            using (ArmadaClient client = CreateClient(null, false))
            {
                try
                {
                    HealthResult? health = await client.Status.GetHealthAsync(token).ConfigureAwait(false);
                    return health?.Version;
                }
                catch (ArmadaApiException)
                {
                    return null;
                }
            }
        }

        /// <inheritdoc />
        public async Task<List<string>> ListRecentFailedMissionIdsAsync(string userToken, int count, CancellationToken token = default)
        {
            using (ArmadaClient client = CreateClient(userToken, false))
            {
                ArmadaPageQuery query = new ArmadaPageQuery(Math.Clamp(count, 1, 100)).With("status", "Failed");
                CoreModels.EnumerationResult<CoreModels.Mission>? page = await CallAsync(() => client.Missions.ListAsync(query, token)).ConfigureAwait(false);
                if (page == null) return new List<string>();
                return page.Objects.Select(m => m.Id).ToList();
            }
        }

        /// <summary>
        /// Dispose the HTTP client.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        #endregion

        #region Private-Methods

        /// <summary>
        /// Dispose pattern.
        /// </summary>
        /// <param name="disposing">Whether called from Dispose.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (_Disposed) return;
            if (disposing) _Http.Dispose();
            _Disposed = true;
        }

        private ArmadaClient CreateClient(string? userToken, bool sysadmin)
        {
            ArmadaClientOptions options = new ArmadaClientOptions(_Entry.BaseUrl);
            options.UserAgent = _UserAgent;
            if (!String.IsNullOrEmpty(userToken)) options.Token = userToken;
            else if (sysadmin) options.BearerToken = RequireSysadminToken();
            return new ArmadaClient(options, _Handler);
        }

        private string RequireSysadminToken()
        {
            if (String.IsNullOrWhiteSpace(_Entry.SysadminToken)) throw new AdmiralGatewayException(0, "No sysadmin token is configured for Admiral " + _Entry.Id + ".");
            return _Entry.SysadminToken!;
        }

        private static async Task<T?> CallAsync<T>(Func<Task<T?>> call)
        {
            try
            {
                return await call().ConfigureAwait(false);
            }
            catch (ArmadaApiException e)
            {
                throw Translate(e);
            }
        }

        private static AdmiralGatewayException Translate(ArmadaApiException e)
        {
            string message = e.Message;
            if (!String.IsNullOrEmpty(e.ResponseBody)) message = ErrorMessage(e.ResponseBody, e.StatusCode);
            return new AdmiralGatewayException(e.StatusCode, message, e);
        }

        private HttpRequestMessage BuildRequest(HttpMethod method, string path, object? body, string? userToken, Dictionary<string, string>? headers)
        {
            HttpRequestMessage request = new HttpRequestMessage(method, _Entry.BaseUrl + path);
            request.Headers.TryAddWithoutValidation("User-Agent", _UserAgent);
            if (!String.IsNullOrEmpty(userToken)) request.Headers.TryAddWithoutValidation("X-Token", userToken);
            else request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", RequireSysadminToken());
            if (headers != null)
            {
                foreach (KeyValuePair<string, string> header in headers) request.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            if (body != null) request.Content = new StringContent(OnboardingJson.Serialize(body), Encoding.UTF8, "application/json");
            return request;
        }

        private async Task<string> SendTextAsync(HttpMethod method, string path, object? body, string? userToken, Dictionary<string, string>? headers, CancellationToken token)
        {
            using (HttpRequestMessage request = BuildRequest(method, path, body, userToken, headers))
            {
                HttpResponseMessage response;
                try
                {
                    response = await _Http.SendAsync(request, token).ConfigureAwait(false);
                }
                catch (HttpRequestException e)
                {
                    throw new AdmiralGatewayException(0, "The Admiral could not be reached: " + e.Message, e);
                }
                catch (TaskCanceledException e) when (!token.IsCancellationRequested)
                {
                    throw new AdmiralGatewayException(0, "The Admiral did not answer in time.", e);
                }

                using (response)
                {
                    string text = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
                    if (!response.IsSuccessStatusCode) throw new AdmiralGatewayException((int)response.StatusCode, ErrorMessage(text, (int)response.StatusCode));
                    return text;
                }
            }
        }

        private async Task<T> SendAsync<T>(HttpMethod method, string path, object? body, string? userToken, Dictionary<string, string>? headers, CancellationToken token)
        {
            string text = await SendTextAsync(method, path, body, userToken, headers, token).ConfigureAwait(false);
            T? result;
            try
            {
                result = OnboardingJson.Deserialize<T>(text);
            }
            catch (System.Text.Json.JsonException e)
            {
                throw new AdmiralGatewayException(502, "The Admiral returned an unexpected body for " + path + ".", e);
            }

            if (result == null) throw new AdmiralGatewayException(502, "The Admiral returned an empty body for " + path + ".");
            return result;
        }

        private static string ErrorMessage(string body, int status)
        {
            try
            {
                Models.ApiErrorBody? error = OnboardingJson.Deserialize<Models.ApiErrorBody>(body);
                if (error != null && !String.IsNullOrWhiteSpace(error.Message)) return error.Message!;
            }
            catch (System.Text.Json.JsonException)
            {
            }

            return "The Admiral returned " + status + ".";
        }

        private static T? ReadBody<T>(string? body) where T : class
        {
            if (String.IsNullOrWhiteSpace(body)) return null;
            try
            {
                return OnboardingJson.Deserialize<T>(body);
            }
            catch (System.Text.Json.JsonException)
            {
                return null;
            }
        }

        private static AdmiralTenantStateEnum MapState(TenantStateEnum state)
        {
            return Enum.Parse<AdmiralTenantStateEnum>(state.ToString());
        }

        private static void CopyTenant(CoreModels.TenantMetadata source, AdmiralTenant target)
        {
            target.Id = source.Id;
            target.Name = source.Name;
            target.Active = source.Active;
            target.IsProtected = source.IsProtected;
            target.State = MapState(source.State);
            target.StateReason = source.StateReason;
            target.StateChangedUtc = source.StateChangedUtc;
            target.DeletionScheduledUtc = source.DeletionScheduledUtc;
        }

        private static TenantExport ToExport(CoreModels.TenantExport export)
        {
            return new TenantExport
            {
                Id = export.Id,
                TenantId = export.TenantId,
                Status = Enum.Parse<Armada.Onboarding.Enums.TenantExportStatusEnum>(export.Status.ToString()),
                CreatedUtc = export.CreatedUtc,
                CompletedUtc = export.CompletedUtc,
                ExpiresUtc = export.ExpiresUtc,
                SizeBytes = export.SizeBytes,
                Error = export.Error
            };
        }

        private static UserUpsertRequest ToUpsert(AdmiralUserUpdate update)
        {
            return new UserUpsertRequest
            {
                TenantId = update.TenantId,
                Email = update.Email,
                Password = update.Password,
                CurrentPassword = update.CurrentPassword,
                FirstName = update.FirstName,
                LastName = update.LastName,
                IsAdmin = update.IsAdmin,
                IsTenantAdmin = update.IsTenantAdmin,
                Active = update.Active
            };
        }

        private static AdmiralUser ToUser(CoreModels.UserMaster user)
        {
            return new AdmiralUser
            {
                Id = user.Id,
                TenantId = user.TenantId,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                IsAdmin = user.IsAdmin,
                IsTenantAdmin = user.IsTenantAdmin,
                IsProtected = user.IsProtected,
                Active = user.Active,
                CreatedUtc = user.CreatedUtc
            };
        }

        private static AdmiralCredential ToCredential(CoreModels.Credential credential, bool includeToken)
        {
            return new AdmiralCredential
            {
                Id = credential.Id,
                TenantId = credential.TenantId,
                UserId = credential.UserId,
                Name = credential.Name,
                BearerToken = includeToken ? credential.BearerToken : null,
                Active = credential.Active,
                CreatedUtc = credential.CreatedUtc
            };
        }

        #endregion
    }
}
