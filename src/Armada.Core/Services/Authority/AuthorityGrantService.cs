namespace Armada.Core.Services.Authority
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Localization;
    using Armada.Core.Services.Publishing;

    /// <summary>
    /// Lists, grants, revokes and previews the authority of employees. Whether the caller may reach it at all is decided by
    /// the surface it came in on, through <see cref="AuthorityService"/>. Thread safe.
    /// </summary>
    public sealed class AuthorityGrantService
    {
        #region Public-Members

        /// <summary>
        /// Longest reason, in characters.
        /// </summary>
        public const int MaxReasonLength = 1024;

        /// <summary>
        /// Event written when a person grants an authority.
        /// </summary>
        public const string GrantedEvent = "authority.granted";

        /// <summary>
        /// Event written when an authority is revoked.
        /// </summary>
        public const string RevokedEvent = "authority.revoked";

        /// <summary>
        /// Says what the containment level in use protects beside each preview, or null to leave it out.
        /// </summary>
        public Containment.ContainmentService? Containment { get; set; } = null;

        // The authority service the grants check against, for the services that build on it (hiring).
        internal AuthorityService Authority => _Authority;

        #endregion

        #region Private-Members

        private static readonly string[] _NotCovered =
        {
            ServerMessages.AuthorityNotOwnTools, ServerMessages.AuthorityNotDispatchedWork, ServerMessages.AuthorityNotBypass, ServerMessages.AuthorityNotPersonOnly
        };

        // What a captain can do with the credentials of its host, such as a push, without asking Armada.
        private static readonly AuthorityKindEnum[] _OnHost = { AuthorityKindEnum.Land, AuthorityKindEnum.OpenPullRequest, AuthorityKindEnum.Publish, AuthorityKindEnum.PostOutward };

        private readonly DatabaseDriver _Database;
        private readonly AuthorityService _Authority;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="authority">Authority service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public AuthorityGrantService(DatabaseDriver database, AuthorityService authority)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Authority = authority ?? throw new ArgumentNullException(nameof(authority));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// One page of the items of an employee, revoked and expired ones included, each with its state now.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="query">Paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page, or null when the caller sees no such employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<EnumerationResult<AuthorityItem>?> EnumerateAsync(AuthContext caller, string employeeId, EnumerationQuery query, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (query == null) throw new ArgumentNullException(nameof(query));
            Employee? employee = await FindAsync(caller, employeeId, token).ConfigureAwait(false);
            if (employee == null) return null;
            EnumerationResult<AuthorityItem> page = await _Database.AuthorityItems.EnumerateAsync(employee.TenantId!, employee.Id, query, token).ConfigureAwait(false);
            await _Authority.ResolveAsync(page.Objects, DateTime.UtcNow, token).ConfigureAwait(false);
            await AddUseAsync(employee, page.Objects, token).ConfigureAwait(false);
            return page;
        }

        /// <summary>
        /// Grant an authority to an employee. The caller must be a person who could do the act.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="request">What to grant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The item, or why it was refused.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<AuthorityResult<AuthorityItem>> GrantAsync(AuthContext caller, string employeeId, AuthorityGrantRequest request, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (request == null) throw new ArgumentNullException(nameof(request));
            CollectionBounds.Validate(request);
            AuthorityResult<AuthorityItem> built = await CheckGrantAsync(caller, employeeId, request, token).ConfigureAwait(false);
            if (built.Value == null) return built;
            AuthorityItem item = built.Value;
            await _Database.AuthorityItems.CreateAsync(item, token).ConfigureAwait(false);
            Employee employee = (await _Database.Employees.ReadAsync(item.TenantId!, item.EmployeeId, token).ConfigureAwait(false))!;
            await RecordGrantAsync(caller, employee, item, token).ConfigureAwait(false);
            return AuthorityResult<AuthorityItem>.Success(item);
        }

        /// <summary>
        /// Build the item a grant would store, or say why the person may not grant it. Stores nothing.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee identifier.</param>
        /// <param name="request">What to grant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The item, or why not.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<AuthorityResult<AuthorityItem>> CheckGrantAsync(AuthContext caller, string employeeId, AuthorityGrantRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            Employee? employee = await FindAsync(caller, employeeId, token).ConfigureAwait(false);
            if (employee == null) return NotFound(employeeId);
            if (!CallerKinds.IsPerson(caller)) return Refuse(EmployeeWriteStatusEnum.Forbidden, "Only a signed-in person may grant an authority.");
            if (!CanEdit(caller, employee)) return Refuse(EmployeeWriteStatusEnum.Forbidden, "You may only change the authority of your own employees; a tenant-wide employee requires a tenant admin.");
            if (employee.Status == EmployeeStatusEnum.Retired) return Refuse(EmployeeWriteStatusEnum.Invalid, employee.Name + " is retired.");

            return await BuildForAsync(caller, employee, request, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Revoke an item. The items that were passed down from it stop with it.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="itemId">Item id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The item, or why it was refused.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        public async Task<AuthorityResult<AuthorityItem>> RevokeAsync(AuthContext caller, string employeeId, string itemId, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            Employee? employee = await FindAsync(caller, employeeId, token).ConfigureAwait(false);
            if (employee == null) return NotFound(employeeId);
            AuthorityItem? item = String.IsNullOrEmpty(itemId) ? null : await _Database.AuthorityItems.ReadAsync(employee.TenantId!, itemId, token).ConfigureAwait(false);
            if (item == null || !String.Equals(item.EmployeeId, employee.Id, StringComparison.Ordinal)) return Refuse(EmployeeWriteStatusEnum.NotFound, "Authority item not found: " + itemId + ".");
            if (!CanEdit(caller, employee)) return Refuse(EmployeeWriteStatusEnum.Forbidden, "You may only change the authority of your own employees; a tenant-wide employee requires a tenant admin.");

            DateTime now = DateTime.UtcNow;
            bool revoked = await _Database.AuthorityItems.RevokeAsync(employee.TenantId!, item.Id, caller.UserId, now, token).ConfigureAwait(false);
            if (revoked)
                await RecordAsync(caller, employee, item, RevokedEvent, employee.Name + " may no longer " + AuthorityKindCatalog.For(item.Kind).Text + " under " + item.Id + ".", token).ConfigureAwait(false);
            AuthorityItem stored = (await _Database.AuthorityItems.ReadAsync(employee.TenantId!, item.Id, token).ConfigureAwait(false)) ?? item;
            stored.State = AuthorityItemStateEnum.Revoked;
            return AuthorityResult<AuthorityItem>.Success(stored);
        }

        /// <summary>
        /// Say what an employee could do without asking, with the items it holds and the drafts of the request.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="request">Drafts, and a tool to judge, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preview, or why it was refused.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        public async Task<AuthorityResult<AuthorityPreview>> PreviewAsync(AuthContext caller, string employeeId, AuthorityPreviewRequest? request, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            request ??= new AuthorityPreviewRequest();
            CollectionBounds.Validate(request);
            Employee? employee = await FindAsync(caller, employeeId, token).ConfigureAwait(false);
            if (employee == null) return AuthorityResult<AuthorityPreview>.Fail(EmployeeWriteStatusEnum.NotFound, "Employee not found: " + employeeId + ". List the employees to see their names and ids.");

            List<AuthorityItem> drafts = new List<AuthorityItem>();
            foreach (AuthorityGrantRequest draft in request.Drafts)
            {
                AuthorityResult<AuthorityItem> built = await BuildAsync(employee, draft ?? new AuthorityGrantRequest(), token).ConfigureAwait(false);
                if (built.Value == null) return AuthorityResult<AuthorityPreview>.Fail(built.Status, built.Message);
                built.Value.Id = "";
                drafts.Add(built.Value);
            }

            List<AuthorityItem> items = await _Database.AuthorityItems.EnumerateHeldAsync(employee.TenantId!, employee.Id, token).ConfigureAwait(false);
            await _Authority.ResolveAsync(items, DateTime.UtcNow, token).ConfigureAwait(false);
            items.AddRange(drafts);
            AuthorityPreview preview = new AuthorityPreview();
            await DescribeAsync(preview, caller, employee, items, token).ConfigureAwait(false);
            if (!String.IsNullOrWhiteSpace(request.Tool))
            {
                AuthContext run = AuthContext.Authenticated(employee.TenantId!, employee.OwnerUserId ?? employee.UserId ?? caller.UserId!, false, false, "Preview");
                run.EmployeeId = employee.Id;
                preview.Decision = await _Authority.EvaluateAsync(run, AuthorityAct.ForTool(request.Tool.Trim(), request.Arguments), drafts, token).ConfigureAwait(false);
            }

            return AuthorityResult<AuthorityPreview>.Success(preview);
        }

        #endregion

        #region Internal-Methods

        // Builds an item that the caller may grant, and stores nothing. The employee need not exist yet.
        internal async Task<AuthorityResult<AuthorityItem>> BuildForAsync(AuthContext caller, Employee employee, AuthorityGrantRequest request, CancellationToken token)
        {
            AuthorityResult<AuthorityItem> built = await BuildAsync(employee, request, token).ConfigureAwait(false);
            if (built.Value == null) return built;
            AuthorityKindDefinition kind = AuthorityKindCatalog.For(built.Value.Kind);
            if (!await _Authority.PersonCanAsync(caller.UserId, employee.TenantId!, kind.GrantorLevel, token).ConfigureAwait(false))
                return Refuse(EmployeeWriteStatusEnum.Forbidden, "You cannot " + kind.Text + " yourself, so you cannot grant it.");
            built.Value.GrantedByUserId = caller.UserId;
            return built;
        }

        internal Task RecordGrantAsync(AuthContext caller, Employee employee, AuthorityItem item, CancellationToken token)
        {
            return RecordAsync(caller, employee, item, GrantedEvent, employee.Name + " may now " + AuthorityKindCatalog.For(item.Kind).Text + " without asking.", token);
        }

        internal Task RecordPassedDownAsync(AuthContext caller, Employee employee, AuthorityItem item, Employee manager, CancellationToken token)
        {
            return RecordAsync(caller, employee, item, GrantedEvent, employee.Name + " may now " + AuthorityKindCatalog.For(item.Kind).Text + " without asking. " + manager.Name + " passed it down.", token);
        }

        // Fills a preview with what the items give, what authority does not cover and what the containment level protects.
        internal async Task DescribeAsync(AuthorityPreview preview, AuthContext caller, Employee employee, List<AuthorityItem> items, CancellationToken token)
        {
            preview.EmployeeId = employee.Id;
            preview.EmployeeName = employee.Name;
            preview.NotCovered = _NotCovered.ToList();
            bool runsAnything = Containment == null || await Containment.HasUnrestrictedCaptainAsync(employee.TenantId, token).ConfigureAwait(false);
            Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (AuthorityKindDefinition kind in AuthorityKindCatalog.Rows)
            {
                List<AuthorityItem> active = items.Where(i => i.Kind == kind.Kind && i.State == AuthorityItemStateEnum.Active).ToList();
                AuthorityPreviewLine line = new AuthorityPreviewLine
                {
                    Kind = kind.Kind,
                    WithoutAsking = active.Count > 0,
                    ItemIds = active.Where(i => i.Id.Length > 0).Select(i => i.Id).ToList(),
                    CaptainsCanAnyway = runsAnything && _OnHost.Contains(kind.Kind),
                    CanBeGranted = kind.ArrivesWith == null && kind.HeldThrough == null
                };
                if (kind.Kind == AuthorityKindEnum.UseToolServer)
                {
                    List<EmployeeToolGrant> servers = await _Database.EmployeeToolGrants.ListByEmployeeAsync(employee.TenantId ?? Constants.DefaultTenantId, employee.Id, token).ConfigureAwait(false);
                    line.WithoutAsking = servers.Count > 0;
                    line.ItemIds = servers.Select(s => s.ToolServerId).ToList();
                    line.Text = servers.Count > 0
                        ? employee.Name + " uses the tool servers granted to it: " + String.Join(", ", servers.Select(s => s.ToolServerName)) + "."
                        : employee.Name + " has no tool server. Grant one on the Tool servers page or with armada toolserver grant.";
                }
                else if (active.Count == 0)
                {
                    line.Text = kind.ArrivesWith != null ? "A later version of Armada lets an employee " + kind.Text + "."
                        : line.CaptainsCanAnyway ? "Through Armada, " + employee.Name + " asks before it may " + kind.Text + ". A captain that runs every command without asking can do it on its own computer anyway."
                        : employee.Name + " asks each time before it may " + kind.Text + ".";
                }
                else
                {
                    List<string> parts = new List<string>();
                    foreach (AuthorityItem item in active)
                    {
                        parts.Add(await DescribeAsync(item, names, token).ConfigureAwait(false));
                        line.Grants.Add(new AuthorityPreviewGrant { ItemId = item.Id.Length > 0 ? item.Id : null, Limits = await LimitsAsync(item, names, token).ConfigureAwait(false) });
                    }

                    line.Text = employee.Name + " may " + kind.Text + " without asking" + String.Join("; and", parts) + ".";
                }

                preview.Lines.Add(line);
            }

            if (Containment != null)
                preview.Containment = await Containment.AssessGrantAsync(caller.IsAdmin ? null : employee.TenantId, items.Where(i => i.State == AuthorityItemStateEnum.Active).ToList(), token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        // Which items a person's "approve and allow from now on" created, and when each was last used, so that a person
        // sees what is given in passing and what was never needed.
        private async Task AddUseAsync(Employee employee, List<AuthorityItem> items, CancellationToken token)
        {
            if (items.Count == 0) return;
            List<string> ids = items.Select(item => item.Id).ToList();
            Dictionary<string, string> sources = await _Database.Proposals.ReadGrantSourcesAsync(employee.TenantId!, employee.Id, ids, token).ConfigureAwait(false);
            Dictionary<string, DateTime> uses = await _Database.AgentActs.ReadLastUsesAsync(employee.TenantId!, employee.Id, ids, token).ConfigureAwait(false);
            foreach (AuthorityItem item in items)
            {
                item.FromProposalId = sources.TryGetValue(item.Id, out string? proposalId) ? proposalId : null;
                item.LastUsedUtc = uses.TryGetValue(item.Id, out DateTime used) ? used : null;
            }
        }

        private async Task<Employee?> FindAsync(AuthContext caller, string employeeId, CancellationToken token)
        {
            if (String.IsNullOrEmpty(employeeId)) return null;
            Employee? employee = await _Database.Employees.ReadAsync(employeeId, token).ConfigureAwait(false);
            return employee != null && ScopedVisibility.CanView(caller, employee.Scope, employee.TenantId, employee.UserId) ? employee : null;
        }

        private static bool CanEdit(AuthContext caller, Employee employee)
        {
            return String.IsNullOrEmpty(caller.MissionId) && ScopedVisibility.CanEdit(caller, employee.Scope, employee.TenantId, employee.UserId);
        }

        internal async Task<AuthorityResult<AuthorityItem>> BuildAsync(Employee employee, AuthorityGrantRequest request, CancellationToken token)
        {
            if (!request.Kind.HasValue || !Enum.IsDefined(request.Kind.Value)) return Invalid("Kind is required: " + String.Join(", ", Enum.GetNames<AuthorityKindEnum>()) + ".");
            AuthorityKindDefinition kind = AuthorityKindCatalog.For(request.Kind.Value);
            if (kind.ArrivesWith != null) return Invalid(kind.Kind + " cannot be granted yet. Nothing in this version uses it.");
            if (kind.HeldThrough != null) return Invalid(kind.Kind + " is held through " + kind.HeldThrough + ", not as an authority item.");
            if (request.Reason != null && request.Reason.Length > MaxReasonLength) return Invalid("Reason is longer than " + MaxReasonLength + " characters.");
            DateTime? expires = request.ExpiresUtc?.ToUniversalTime();
            if (expires.HasValue && expires.Value <= DateTime.UtcNow) return Invalid("ExpiresUtc has passed.");
            string? limits = CheckLimits(kind, request);
            if (limits != null) return Invalid(limits);

            AuthorityItem item = new AuthorityItem
            {
                TenantId = employee.TenantId,
                EmployeeId = employee.Id,
                Kind = kind.Kind,
                Delegable = request.Delegable,
                ParallelLimit = request.ParallelLimit,
                HeadcountLimit = request.HeadcountLimit,
                DepthLimit = request.DepthLimit,
                RetuneLimit = request.RetuneLimit,
                RetunePeriodHours = request.RetuneLimit.HasValue ? request.RetunePeriodHours ?? 24 : request.RetunePeriodHours,
                TrialRequired = request.TrialRequired,
                AfterUntrusted = request.AfterUntrusted,
                RatePerHour = request.RatePerHour,
                Reason = String.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim(),
                ExpiresUtc = expires
            };
            foreach (AuthorityScope scope in request.Scopes)
            {
                if (scope == null || !Enum.IsDefined(scope.Kind) || !kind.Scopes.Contains(scope.Kind))
                    return Invalid(kind.Kind + (kind.Scopes.Count == 0 ? " takes no scope." : " takes these scopes: " + String.Join(", ", kind.Scopes) + "."));
                string? value = await ResolveScopeAsync(employee, kind.Kind, scope, token).ConfigureAwait(false);
                if (value == null) return Invalid(scope.Kind + " scope '" + scope.Value + "' was not found" + (scope.Kind == AuthorityScopeKindEnum.Subtree && kind.Kind != AuthorityKindEnum.ReadAcross ? " below " + employee.Name : "") + ". Send an id or a name that exists, or * for any.");
                if (!item.Scopes.Any(s => s.Kind == scope.Kind && s.Value == value)) item.Scopes.Add(new AuthorityScope(scope.Kind, value));
            }

            if (kind.RequiredScopes.Count > 0 && !item.Scopes.Any(s => kind.RequiredScopes.Contains(s.Kind)))
                return Invalid(kind.Kind + " needs a scope of one of these kinds: " + String.Join(", ", kind.RequiredScopes) + ". Send the value * to allow any.");
            return AuthorityResult<AuthorityItem>.Success(item);
        }

        private static string? CheckLimits(AuthorityKindDefinition kind, AuthorityGrantRequest request)
        {
            if (request.ParallelLimit.HasValue && !kind.HasParallelLimit) return kind.Kind + " takes no ParallelLimit.";
            if ((request.HeadcountLimit.HasValue || request.DepthLimit.HasValue) && !kind.HasTreeLimits) return kind.Kind + " takes no HeadcountLimit or DepthLimit.";
            if ((request.RetuneLimit.HasValue || request.RetunePeriodHours.HasValue || request.TrialRequired) && kind.Kind != AuthorityKindEnum.Retune)
                return kind.Kind + " takes no RetuneLimit, RetunePeriodHours or TrialRequired.";
            if (request.AfterUntrusted && !kind.HasOutwardLimits) return kind.Kind + " takes no AfterUntrusted.";
            if (request.RatePerHour.HasValue && !kind.HasOutwardLimits && !kind.HasPostRate) return kind.Kind + " takes no RatePerHour.";
            if (request.AfterUntrusted && !request.RatePerHour.HasValue) return "AfterUntrusted lets text written by strangers lead to a public post without a person reading it. Send RatePerHour with it.";
            if (request.AfterUntrusted && request.Scopes.Any(s => s?.Value == AuthorityScope.Any)) return "AfterUntrusted is given for named channels only. Name them instead of *.";
            if (request.RetunePeriodHours.HasValue && !request.RetuneLimit.HasValue) return "RetunePeriodHours counts RetuneLimit: send both.";
            if (request.RetunePeriodHours > 24 * 365) return "RetunePeriodHours must be at most 8760.";
            return request.ParallelLimit < 1 || request.HeadcountLimit < 1 || request.DepthLimit < 1 || request.RetuneLimit < 1 || request.RetunePeriodHours < 1 || request.RatePerHour < 1
                ? "A limit must be 1 or more. Leave it out for no limit." : null;
        }

        // The stored value: the id, or the exact name of an enum value. Null when there is no such thing.
        private async Task<string?> ResolveScopeAsync(Employee employee, AuthorityKindEnum kind, AuthorityScope scope, CancellationToken token)
        {
            string value = (scope.Value ?? "").Trim();
            string tenantId = employee.TenantId!;
            if (value.Length == 0) return null;
            if (value == AuthorityScope.Any) return value;
            switch (scope.Kind)
            {
                case AuthorityScopeKindEnum.Fleet: return (await _Database.Fleets.ReadAsync(tenantId, value, token).ConfigureAwait(false) ?? await _Database.Fleets.ReadByNameAsync(tenantId, value, token).ConfigureAwait(false))?.Id;
                case AuthorityScopeKindEnum.Vessel: return (await _Database.Vessels.ReadAsync(tenantId, value, token).ConfigureAwait(false) ?? await _Database.Vessels.ReadByNameAsync(tenantId, value, token).ConfigureAwait(false))?.Id;
                case AuthorityScopeKindEnum.Registry: return (await _Database.Registries.ReadAsync(tenantId, value, token).ConfigureAwait(false) ?? await _Database.Registries.ReadByNameAsync(tenantId, value, token).ConfigureAwait(false))?.Id;
                case AuthorityScopeKindEnum.Captain: return (await _Database.Captains.ReadAsync(tenantId, value, token).ConfigureAwait(false) ?? await _Database.Captains.ReadByNameAsync(tenantId, value, token).ConfigureAwait(false))?.Id;
                case AuthorityScopeKindEnum.Login: return (await _Database.RuntimeLogins.ReadAsync(tenantId, value, token).ConfigureAwait(false))?.Id;
                case AuthorityScopeKindEnum.Pipeline:
                    Pipeline? pipeline = await _Database.Pipelines.ReadAsync(value, token).ConfigureAwait(false) ?? await _Database.Pipelines.ReadByNameAsync(tenantId, value, token).ConfigureAwait(false);
                    return pipeline != null && (String.IsNullOrEmpty(pipeline.TenantId) || pipeline.TenantId == tenantId) ? pipeline.Id : null;
                case AuthorityScopeKindEnum.Subtree:
                    List<Employee> chain = await _Database.Employees.EnumerateChainAsync(tenantId, value, token).ConfigureAwait(false);
                    bool below = value != employee.Id && chain.Any(e => e.Id == employee.Id);
                    return chain.Count > 0 && (below || kind == AuthorityKindEnum.ReadAcross) ? value : null;
                case AuthorityScopeKindEnum.Duty: return NameOf<DutyEnum>(value);
                case AuthorityScopeKindEnum.Tier: return NameOf<CaptainTierEnum>(value);
                case AuthorityScopeKindEnum.Runtime: return NameOf<AgentRuntimeEnum>(value);
                case AuthorityScopeKindEnum.LandingMode: return NameOf<LandingModeEnum>(value);
                case AuthorityScopeKindEnum.RetuneClass: return NameOf<RetuneClassEnum>(value);
                case AuthorityScopeKindEnum.Channel:
                    // A linked channel, or a whole connection. What is on GitHub is no channel of UseChat.
                    if (value.StartsWith(Constants.ChatLinkIdPrefix, StringComparison.Ordinal)) return (await _Database.ChatLinks.ReadAsync(tenantId, value, token).ConfigureAwait(false))?.Id;
                    if (value.StartsWith(Constants.ChatConnectionIdPrefix, StringComparison.Ordinal)) return (await _Database.ChatConnections.ReadAsync(value, token).ConfigureAwait(false))?.TenantId == tenantId ? value : null;
                    return kind == AuthorityKindEnum.UseChat ? null : OutwardChannels.Normalize(value);
                default: return value.Length <= 450 ? value : null;
            }
        }

        private static string? NameOf<T>(string value) where T : struct, Enum
        {
            return Enum.GetNames<T>().FirstOrDefault(n => String.Equals(n, value, StringComparison.OrdinalIgnoreCase));
        }

        internal async Task<string> DescribeAsync(AuthorityItem item, Dictionary<string, string> names, CancellationToken token)
        {
            string text = "";
            foreach (IGrouping<AuthorityScopeKindEnum, AuthorityScope> group in item.Scopes.GroupBy(s => s.Kind))
            {
                if (group.Any(s => s.Value == AuthorityScope.Any)) continue;
                List<string> values = new List<string>();
                bool chat = item.Kind == AuthorityKindEnum.UseChat && group.Key == AuthorityScopeKindEnum.Channel;
                foreach (AuthorityScope scope in group) values.Add((chat && IsConnection(scope) ? "every channel of " : "") + await NameAsync(item.TenantId!, scope, names, token).ConfigureAwait(false));
                text += chat ? " in " + String.Join(" or ", values) : (text.Length == 0 ? " for " : ", ") + Label(group.Key) + " " + String.Join(" or ", values);
            }

            if (item.ParallelLimit.HasValue) text += ", with at most " + item.ParallelLimit.Value + " running at once";
            if (item.HeadcountLimit.HasValue) text += ", up to " + item.HeadcountLimit.Value + " employees below it";
            if (item.DepthLimit.HasValue) text += ", up to " + item.DepthLimit.Value + (item.DepthLimit.Value == 1 ? " level down" : " levels down");
            if (item.RatePerHour.HasValue) text += ", with at most " + item.RatePerHour.Value + (item.RatePerHour.Value == 1 ? " post" : " posts") + " an hour on each channel";
            if (item.AfterUntrusted) text += ", also after it has read text from strangers, with no person reading the post first";
            if (item.ExpiresUtc.HasValue) text += ", until " + item.ExpiresUtc.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC";
            if (item.Delegable) text += ", and may pass it down";
            return text;
        }

        private async Task<List<AuthorityPreviewLimit>> LimitsAsync(AuthorityItem item, Dictionary<string, string> names, CancellationToken token)
        {
            List<ServerMessage> limits = new List<ServerMessage>();
            foreach (IGrouping<string, AuthorityScope> group in item.Scopes.GroupBy(s => item.Kind == AuthorityKindEnum.UseChat ? (IsConnection(s) ? ServerMessages.AuthorityConnections : ServerMessages.AuthorityChannels) : AuthorityLimitText.SentenceFor(s.Kind)))
            {
                string? any = AuthorityLimitText.AnyOf(group.Key);
                if (group.Any(s => s.Value == AuthorityScope.Any))
                {
                    if (any != null) limits.Add(new ServerMessage(any));
                    continue;
                }

                List<string> values = new List<string>();
                foreach (AuthorityScope scope in group) values.Add(await NameAsync(item.TenantId!, scope, names, token).ConfigureAwait(false));
                limits.Add(new ServerMessage(group.Key, "names", String.Join(", ", values)));
            }

            if (item.ParallelLimit.HasValue) limits.Add(new ServerMessage(ServerMessages.AuthorityParallel, "count", item.ParallelLimit.Value.ToString(CultureInfo.InvariantCulture)));
            if (item.HeadcountLimit.HasValue) limits.Add(new ServerMessage(ServerMessages.AuthorityHeadcount, "count", item.HeadcountLimit.Value.ToString(CultureInfo.InvariantCulture)));
            if (item.DepthLimit.HasValue) limits.Add(new ServerMessage(ServerMessages.AuthorityDepth, "count", item.DepthLimit.Value.ToString(CultureInfo.InvariantCulture)));
            if (item.RatePerHour.HasValue) limits.Add(new ServerMessage(ServerMessages.AuthorityRate, "count", item.RatePerHour.Value.ToString(CultureInfo.InvariantCulture)));
            else if (item.Kind == AuthorityKindEnum.UseChat) limits.Add(new ServerMessage(ServerMessages.AuthorityChatPace));
            if (item.AfterUntrusted) limits.Add(new ServerMessage(ServerMessages.AuthorityAfterUntrusted));
            if (item.ExpiresUtc.HasValue) limits.Add(new ServerMessage(ServerMessages.AuthorityExpires, "time", item.ExpiresUtc.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)));
            if (item.Delegable) limits.Add(new ServerMessage(ServerMessages.AuthorityDelegable));
            return limits.Select(l => new AuthorityPreviewLimit(l)).ToList();
        }

        private static bool IsConnection(AuthorityScope scope)
        {
            return scope.Value.StartsWith(Constants.ChatConnectionIdPrefix, StringComparison.Ordinal);
        }

        private static string Label(AuthorityScopeKindEnum kind)
        {
            switch (kind)
            {
                case AuthorityScopeKindEnum.Subtree: return "the team of";
                case AuthorityScopeKindEnum.LandingMode: return "landing mode";
                case AuthorityScopeKindEnum.WorkspaceKind: return "workspace kind";
                case AuthorityScopeKindEnum.RetuneClass: return "changes of class";
                default: return kind.ToString().ToLowerInvariant();
            }
        }

        private async Task<string> NameAsync(string tenantId, AuthorityScope scope, Dictionary<string, string> names, CancellationToken token)
        {
            if (names.TryGetValue(scope.Value, out string? known)) return known;
            string? name = null;
            switch (scope.Kind)
            {
                case AuthorityScopeKindEnum.Fleet: name = (await _Database.Fleets.ReadAsync(tenantId, scope.Value, token).ConfigureAwait(false))?.Name; break;
                case AuthorityScopeKindEnum.Vessel: name = (await _Database.Vessels.ReadAsync(tenantId, scope.Value, token).ConfigureAwait(false))?.Name; break;
                case AuthorityScopeKindEnum.Registry: name = (await _Database.Registries.ReadAsync(tenantId, scope.Value, token).ConfigureAwait(false))?.Name; break;
                case AuthorityScopeKindEnum.Captain: name = (await _Database.Captains.ReadAsync(tenantId, scope.Value, token).ConfigureAwait(false))?.Name; break;
                case AuthorityScopeKindEnum.Login: name = (await _Database.RuntimeLogins.ReadAsync(tenantId, scope.Value, token).ConfigureAwait(false))?.Name; break;
                case AuthorityScopeKindEnum.Pipeline: name = (await _Database.Pipelines.ReadAsync(scope.Value, token).ConfigureAwait(false))?.Name; break;
                case AuthorityScopeKindEnum.Channel: name = await ChatNameAsync(tenantId, scope.Value, token).ConfigureAwait(false); break;
                case AuthorityScopeKindEnum.Subtree: name = (await _Database.Employees.ReadAsync(tenantId, scope.Value, token).ConfigureAwait(false))?.Name; break;
            }

            string text = name ?? scope.Value;
            names[scope.Value] = text;
            return text;
        }

        private async Task<string?> ChatNameAsync(string tenantId, string value, CancellationToken token)
        {
            if (value.StartsWith(Constants.ChatConnectionIdPrefix, StringComparison.Ordinal)) return (await _Database.ChatConnections.ReadAsync(value, token).ConfigureAwait(false))?.Name;
            ChatLink? link = value.StartsWith(Constants.ChatLinkIdPrefix, StringComparison.Ordinal) ? await _Database.ChatLinks.ReadAsync(tenantId, value, token).ConfigureAwait(false) : null;
            return link == null ? null : String.IsNullOrEmpty(link.ChannelName) ? link.ChannelId : "#" + link.ChannelName.TrimStart('#');
        }

        private async Task RecordAsync(AuthContext caller, Employee employee, AuthorityItem item, string eventType, string message, CancellationToken token)
        {
            ArmadaEvent recorded = new ArmadaEvent(eventType, message)
            {
                TenantId = employee.TenantId,
                UserId = caller.UserId,
                EntityType = "employee",
                EntityId = employee.Id,
                Payload = System.Text.Json.JsonSerializer.Serialize(new AuthorityEventPayload { ItemId = item.Id, Kind = item.Kind, UserId = caller.UserId })
            };
            await _Database.Events.CreateAsync(recorded, token).ConfigureAwait(false);
            _Database.Changes.Raise(new RecordChange(RecordChange.AuthorityChanged, item.TenantId, item.Id, employee.Id));
        }

        private static AuthorityResult<AuthorityItem> NotFound(string employeeId)
        {
            return Refuse(EmployeeWriteStatusEnum.NotFound, "Employee not found: " + employeeId + ". List the employees to see their names and ids.");
        }

        private static AuthorityResult<AuthorityItem> Invalid(string message)
        {
            return Refuse(EmployeeWriteStatusEnum.Invalid, message);
        }

        private static AuthorityResult<AuthorityItem> Refuse(EmployeeWriteStatusEnum status, string message)
        {
            return AuthorityResult<AuthorityItem>.Fail(status, message);
        }

        #endregion
    }
}
