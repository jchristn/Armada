namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Containment;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// Grants secrets, passes grants down and takes them back (AG-8.4). Only a signed-in person makes a first grant. A manager
    /// passes a delegable grant down to an employee below it, with the same reach or less. A remote employee never holds one.
    /// Nothing here reads a value. Thread safe.
    /// </summary>
    public sealed class SecretGrantService
    {
        #region Public-Members

        /// <summary>
        /// States the containment level beside every grant, or null when it is not known.
        /// </summary>
        public ContainmentService? Containment { get; set; } = null;

        /// <summary>
        /// Called after a grant was given or taken back and the event was stored, for the WebSocket. Null calls nothing.
        /// </summary>
        public Action<ArmadaEvent, SecretGrant>? OnChanged { get; set; } = null;

        /// <summary>
        /// Names the registry a mission publishes to, or null when there is no release pipeline.
        /// </summary>
        public IReleaseSecretGate? Release { get; set; } = null;

        #endregion

        #region Private-Members

        private static readonly MissionStatusEnum[] _Done = { MissionStatusEnum.Complete, MissionStatusEnum.Failed, MissionStatusEnum.Cancelled };
        private readonly DatabaseDriver _Database;
        private readonly AuthorityService _Authority;
        private readonly SecretDeliveryPlanner _Planner;
        private readonly SecretGrantChain _Chain;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="authority">Reads which employee a run is, and who stands behind it.</param>
        /// <param name="planner">Judges the runs of a preview with the rules of a delivery.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public SecretGrantService(DatabaseDriver database, AuthorityService authority, SecretDeliveryPlanner planner)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Authority = authority ?? throw new ArgumentNullException(nameof(authority));
            _Planner = planner ?? throw new ArgumentNullException(nameof(planner));
            _Chain = new SecretGrantChain(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Grant a secret. A person makes a first grant; a run passes one of its employee's grants down.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">What to grant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The grant, or why not.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<AuthorityResult<SecretGrant>> GrantAsync(AuthContext caller, SecretGrantRequest request, CancellationToken token = default)
        {
            AuthorityResult<SecretGrant> built = await DraftAsync(caller, request, token).ConfigureAwait(false);
            if (built.Value == null) return built;
            SecretGrant grant = built.Value;
            await _Database.SecretGrants.CreateAsync(grant, token).ConfigureAwait(false);
            string by = grant.GrantedByEmployeeId == null ? "" : " It was passed down by " + grant.GrantedByEmployeeId + ".";
            await RecordAsync(caller, grant, SecretGrant.GrantedEventType, grant.GranteeName + " may now receive the secret " + grant.SecretName + "." + by, token).ConfigureAwait(false);
            SecretDeliveryTelemetry.RecordGrant(grant.SourceGrantId == null ? "granted" : "passed_down");
            if (grant.SourceGrantId != null) AgentActScope.Allowed(grant.SourceGrantId);
            await DescribeAsync(grant, token).ConfigureAwait(false);
            return AuthorityResult<SecretGrant>.Success(grant);
        }

        /// <summary>
        /// Say what a grant would do: which open runs would receive the value, what it protects against, and what to know first.
        /// Nothing is stored.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">What to grant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preview. A grant that would be refused says so in Refusal.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<AuthorityResult<SecretGrantPreview>> PreviewAsync(AuthContext caller, SecretGrantRequest request, CancellationToken token = default)
        {
            AuthorityResult<SecretGrant> built = await DraftAsync(caller, request, token).ConfigureAwait(false);
            SecretGrantPreview preview = new SecretGrantPreview();
            if (built.Value == null)
            {
                preview.Refusal = built.Message;
                preview.Summary = "This grant would be refused. " + built.Message;
                return AuthorityResult<SecretGrantPreview>.Success(preview);
            }

            SecretGrant grant = built.Value;
            await DescribeAsync(grant, token).ConfigureAwait(false);
            preview.Grant = grant;
            preview.Containment = grant.Containment;
            if (grant.EmployeeId != null) await ReadRunsAsync(preview, grant, token).ConfigureAwait(false);
            preview.Summary = grant.GranteeName + " would receive the secret " + grant.SecretName + " as " + How(grant) + ", " + await WhereAsync(grant, token).ConfigureAwait(false) + ". "
                + (grant.EmployeeId == null ? "Checks that a person starts with the profile receive it when the profile declares it." : preview.ReceivingRuns == 0 ? "No open mission would receive it." : preview.ReceivingRuns + (preview.ReceivingRuns == 1 ? " open mission" : " open missions") + " would receive it.");
            preview.Later = grant.EmployeeId == null
                ? "Every later check of the profile receives it too, until the grant ends. A check with a command override never does."
                : "Every later mission that matches the grant receives it too, until the grant ends." + InConversations(grant);
            if (Containment != null) await Containment.WarnAboutSecretAsync(preview, grant, token).ConfigureAwait(false);
            grant.Id = "";
            return AuthorityResult<SecretGrantPreview>.Success(preview);
        }

        /// <summary>
        /// Take a grant back. Every grant that came from it ends with it. A person takes any back; a manager those it passed down.
        /// A run that has the value already keeps it until it ends.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Grant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The grant, or why not.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        public async Task<AuthorityResult<SecretGrant>> RevokeAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            SecretGrant? grant = String.IsNullOrWhiteSpace(id) ? null : await _Database.SecretGrants.ReadAsync(TenantOf(caller), id.Trim(), token).ConfigureAwait(false);
            if (grant == null) return Fail<SecretGrant>(EmployeeWriteStatusEnum.NotFound, "No secret grant " + id + ".");
            string? managerId = null;
            if (CallerKinds.IsRun(caller))
            {
                AuthorityActor actor = await _Authority.ReadActorAsync(caller, null, token).ConfigureAwait(false);
                managerId = actor.Employee?.Id;
                if (managerId == null || grant.GrantedByEmployeeId != managerId) return Fail<SecretGrant>(EmployeeWriteStatusEnum.Forbidden, "You take back only the grants you passed down yourself.", AuthorityDecisionTable.AuthorityRequiredCode);
            }

            else if (!caller.IsAdmin && !caller.IsTenantAdmin)
            {
                return Fail<SecretGrant>(EmployeeWriteStatusEnum.Forbidden, "Only a tenant admin takes a grant back.");
            }

            if (await _Database.SecretGrants.RevokeAsync(grant.TenantId, grant.Id, managerId == null ? caller.UserId : null, managerId, DateTime.UtcNow, token).ConfigureAwait(false))
            {
                await NameAsync(grant, token).ConfigureAwait(false);
                await RecordAsync(caller, grant, SecretGrant.RevokedEventType, grant.GranteeName + " no longer receives the secret " + grant.SecretName + " under " + grant.Id + ".", token).ConfigureAwait(false);
                SecretDeliveryTelemetry.RecordGrant("revoked");
            }

            SecretGrant stored = await _Database.SecretGrants.ReadAsync(grant.TenantId, grant.Id, token).ConfigureAwait(false) ?? grant;
            await DescribeAsync(stored, token).ConfigureAwait(false);
            return AuthorityResult<SecretGrant>.Success(stored);
        }

        /// <summary>
        /// Read one grant of the caller's tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Grant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The grant, or why not.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        public async Task<AuthorityResult<SecretGrant>> ReadAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            SecretGrant? grant = String.IsNullOrWhiteSpace(id) ? null : await _Database.SecretGrants.ReadAsync(TenantOf(caller), id.Trim(), token).ConfigureAwait(false);
            if (grant == null) return Fail<SecretGrant>(EmployeeWriteStatusEnum.NotFound, "No secret grant " + id + ".");
            await DescribeAsync(grant, token).ConfigureAwait(false);
            return AuthorityResult<SecretGrant>.Success(grant);
        }

        /// <summary>
        /// List grants. Every one states its containment level.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="query">Filters and paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the query is null.</exception>
        public async Task<EnumerationResult<SecretGrant>> EnumerateAsync(string? tenantId, SecretGrantQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            query.TenantId = tenantId;
            EnumerationResult<SecretGrant> page = await _Database.SecretGrants.EnumerateAsync(query, token).ConfigureAwait(false);
            foreach (SecretGrant grant in page.Objects) await DescribeAsync(grant, token).ConfigureAwait(false);
            return page;
        }

        /// <summary>
        /// List the uses of secrets.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="query">Filters and paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page, without values.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the query is null.</exception>
        public Task<EnumerationResult<SecretUse>> EnumerateUsesAsync(string? tenantId, SecretUseQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            query.TenantId = tenantId;
            return _Database.SecretUses.EnumerateAsync(query, token);
        }

        #endregion

        #region Private-Methods

        private async Task<AuthorityResult<SecretGrant>> DraftAsync(AuthContext caller, SecretGrantRequest request, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            CollectionBounds.Validate(request);
            if (CallerKinds.IsRun(caller)) return await PassDownAsync(caller, request, token).ConfigureAwait(false);
            if (!CallerKinds.IsPerson(caller)) return Fail<SecretGrant>(EmployeeWriteStatusEnum.Forbidden, "Only a signed-in person grants a secret. No token does.", AuthorityDecisionTable.PersonOnlyCode);
            if (!caller.IsAdmin && !caller.IsTenantAdmin) return Fail<SecretGrant>(EmployeeWriteStatusEnum.Forbidden, "Only a tenant admin grants a secret.");
            if (!String.IsNullOrEmpty(request.SourceGrantId)) return Invalid("SourceGrantId is for a manager that passes a grant down.");
            AuthorityResult<SecretGrant> built = await BuildAsync(TenantOf(caller), request, token).ConfigureAwait(false);
            if (built.Value != null) built.Value.GrantedByUserId = caller.UserId;
            return built;
        }

        private async Task<AuthorityResult<SecretGrant>> PassDownAsync(AuthContext caller, SecretGrantRequest request, CancellationToken token)
        {
            AuthorityActor manager = await _Authority.ReadActorAsync(caller, null, token).ConfigureAwait(false);
            if (manager.Employee == null) return Fail<SecretGrant>(EmployeeWriteStatusEnum.NotFound, "This run works for no employee.");
            if (manager.Employee.Status != EmployeeStatusEnum.Active) return Fail<SecretGrant>(EmployeeWriteStatusEnum.Forbidden, manager.Employee.Name + " is not active.");
            if (!String.IsNullOrEmpty(request.WorkflowProfileId)) return Lacks("A person grants a secret to a workflow profile.");
            AuthorityResult<SecretGrant> built = await BuildAsync(manager.TenantId, request, token).ConfigureAwait(false);
            if (built.Value == null) return built;
            SecretGrant grant = built.Value;
            List<Employee> chain = await _Database.Employees.EnumerateChainAsync(manager.TenantId, grant.EmployeeId!, token).ConfigureAwait(false);
            Employee employee = chain.First(e => e.Id == grant.EmployeeId);
            if (AuthorityDelegation.LevelsBelow(chain, employee, manager.Employee.Id) < 1) return Lacks("You pass a secret down to employees below you only. " + employee.Name + " is not one.");

            List<SecretGrant> held = new List<SecretGrant>();
            foreach (SecretGrant candidate in await _Database.SecretGrants.ListByEmployeeAsync(manager.TenantId, manager.Employee.Id, token).ConfigureAwait(false))
            {
                if (candidate.SecretId != grant.SecretId || (request.SourceGrantId != null && candidate.Id != request.SourceGrantId.Trim())) continue;
                if (await _Chain.ReadStateAsync(candidate, DateTime.UtcNow, token).ConfigureAwait(false) == SecretGrantStateEnum.Active) held.Add(candidate);
            }

            if (held.Count == 0) return Lacks("You hold no grant of the secret " + grant.SecretName + ", so you cannot pass it down.");
            held = held.Where(g => g.Delegable).ToList();
            if (held.Count == 0) return Lacks("You hold the secret " + grant.SecretName + ", but the person who granted it did not let you pass it down.");

            string refusal = "";
            SecretGrant? source = null;
            foreach (SecretGrant candidate in held)
            {
                string? wider = FindWider(candidate, grant);
                if (wider == null)
                {
                    source = candidate;
                    break;
                }

                refusal = wider;
            }

            if (source == null) return Lacks("That is more than you may pass down. " + refusal);
            if (!await _Authority.PersonBehindCanAsync(caller, manager.TenantId, PermissionLevel.TenantAdmin, new List<AuthorityKindEnum>(), token).ConfigureAwait(false))
                return Lacks("A person this work is for could not grant a secret themselves, so you cannot pass it down for them.");
            grant.SourceGrantId = source.Id;
            grant.GrantedByUserId = source.GrantedByUserId;
            grant.GrantedByEmployeeId = manager.Employee.Id;
            grant.ExpiresUtc ??= source.ExpiresUtc;
            grant.KeyReach = source.KeyReach;
            return built;
        }

        // Why a grant reaches further than the one it comes from, or null when it does not.
        internal static string? FindWider(SecretGrant source, SecretGrant grant)
        {
            if (source.GranteeKind != grant.GranteeKind) return "Yours is a grant to " + (source.GranteeKind == SecretGranteeKindEnum.ToolServer ? "a tool server" : "you") + " and passes down as the same kind.";
            if (source.ToolServerId != grant.ToolServerId) return "Yours is for tool server " + source.ToolServerId + " only.";
            if (source.DeliveryMode != grant.DeliveryMode) return "Set deliveryMode to " + source.DeliveryMode + ".";
            if (!String.Equals(source.VariableName, grant.VariableName, StringComparison.Ordinal)) return "Set variableName to " + source.VariableName + ".";
            if (!String.Equals(source.FileName, grant.FileName, StringComparison.Ordinal)) return "Set fileName to " + source.FileName + ".";
            if (source.HarborId != grant.HarborId && grant.HarborId != null) return source.HarborId == null ? "Yours does not let the value go to a Harbor." : "Set harborId to " + source.HarborId + ".";
            if (source.ExpiresUtc.HasValue && grant.ExpiresUtc.HasValue && grant.ExpiresUtc > source.ExpiresUtc) return "Yours ends at " + source.ExpiresUtc.Value.ToUniversalTime().ToString("O") + ".";
            foreach (SecretGrantScopeKindEnum kind in Enum.GetValues<SecretGrantScopeKindEnum>())
            {
                List<string> mine = source.Scopes.Where(s => s.Kind == kind).Select(s => s.Value).ToList();
                if (mine.Count == 0 || mine.Contains(SecretGrantScope.Any)) continue;
                List<string> asked = grant.Scopes.Where(s => s.Kind == kind).Select(s => s.Value).ToList();
                if (asked.Count == 0 || asked.Any(a => !mine.Contains(a, StringComparer.Ordinal))) return "Yours reaches only " + kind + " " + String.Join(", ", mine) + ".";
            }

            return null;
        }

        private async Task<AuthorityResult<SecretGrant>> BuildAsync(string tenantId, SecretGrantRequest request, CancellationToken token)
        {
            string key = (request.Secret ?? "").Trim();
            Secret? secret = key.Length == 0 ? null : await _Database.VaultSecrets.ReadAsync(tenantId, key, token).ConfigureAwait(false) ?? await _Database.VaultSecrets.ReadByNameAsync(tenantId, key, token).ConfigureAwait(false);
            if (secret == null) return Fail<SecretGrant>(EmployeeWriteStatusEnum.NotFound, key.Length == 0 ? "Secret is required: the id or the name of the secret." : "No secret " + key + ".");
            if (!SecretKinds.IsGrantable(secret.Kind)) return Invalid("A " + secret.Kind + " is used by Armada itself and never handed to a process.");
            if (!SecretPlacementPolicy.MayDeliver(secret, _Planner.Hosted)) return Invalid("This Admiral is hosted, so it hands out no value that it keeps itself. Keep the secret on a Harbor.");
            SecretGrant grant = new SecretGrant { TenantId = tenantId, SecretId = secret.Id, SecretName = secret.Name, DeliveryMode = request.DeliveryMode, Delegable = request.Delegable };

            AuthorityResult<SecretGrant>? refused = await AddGranteeAsync(grant, request, token).ConfigureAwait(false);
            if (refused != null) return refused;
            refused = AddDelivery(grant, request);
            if (refused != null) return refused;
            refused = await AddHostAsync(grant, secret, request, token).ConfigureAwait(false);
            if (refused != null) return refused;
            refused = await AddScopesAsync(grant, secret, request, token).ConfigureAwait(false);
            if (refused != null) return refused;

            if (request.ExpiresUtc.HasValue && request.ExpiresUtc.Value.ToUniversalTime() <= DateTime.UtcNow) return Invalid("ExpiresUtc is in the past.");
            grant.ExpiresUtc = request.ExpiresUtc?.ToUniversalTime();
            string? reach = String.IsNullOrWhiteSpace(request.KeyReach) ? null : request.KeyReach.Trim();
            if (reach != null && reach.Length > SecretGrant.MaxKeyReachLength) return Invalid("KeyReach has at most " + SecretGrant.MaxKeyReachLength + " characters.");
            grant.KeyReach = reach;
            return AuthorityResult<SecretGrant>.Success(grant);
        }

        private async Task<AuthorityResult<SecretGrant>?> AddGranteeAsync(SecretGrant grant, SecretGrantRequest request, CancellationToken token)
        {
            bool forProfile = !String.IsNullOrWhiteSpace(request.WorkflowProfileId);
            if (forProfile == !String.IsNullOrWhiteSpace(request.Employee)) return Invalid("Name who receives it: an Employee, or a WorkflowProfileId.");
            if (forProfile)
            {
                if (!String.IsNullOrWhiteSpace(request.ToolServer)) return Invalid("A workflow profile has no tool servers.");
                if (request.Delegable) return Invalid("Only a grant to an employee may be passed down.");
                WorkflowProfile? profile = await _Database.WorkflowProfiles.ReadAsync(request.WorkflowProfileId!.Trim(), null, token).ConfigureAwait(false);
                if (profile == null || (profile.TenantId != null && profile.TenantId != grant.TenantId)) return Fail<SecretGrant>(EmployeeWriteStatusEnum.NotFound, "No workflow profile " + request.WorkflowProfileId + ".");
                grant.GranteeKind = SecretGranteeKindEnum.WorkflowProfile;
                grant.WorkflowProfileId = profile.Id;
                grant.GranteeName = profile.Name;
                return null;
            }

            string key = request.Employee!.Trim();
            Employee? employee = await _Database.Employees.ReadAsync(grant.TenantId, key, token).ConfigureAwait(false) ?? await EmployeeNameLookup.ReadAsync(_Database, grant.TenantId, key, token).ConfigureAwait(false);
            if (employee == null) return Fail<SecretGrant>(EmployeeWriteStatusEnum.NotFound, "Employee not found: " + key + ". List the employees to see their names and ids.");
            if (employee.RuntimeKind != EmployeeRuntimeKindEnum.Local) return Invalid(employee.Name + " runs outside Armada. A remote employee never receives a secret.");
            if (employee.Status == EmployeeStatusEnum.Retired) return Invalid(employee.Name + " is retired.");
            grant.EmployeeId = employee.Id;
            grant.GranteeName = employee.Name;
            if (String.IsNullOrWhiteSpace(request.ToolServer)) return null;

            string serverKey = request.ToolServer.Trim();
            List<EmployeeToolGrant> held = await _Database.EmployeeToolGrants.ListByEmployeeAsync(grant.TenantId, employee.Id, token).ConfigureAwait(false);
            EmployeeToolGrant? tool = held.FirstOrDefault(g => g.ToolServerId == serverKey || g.ToolServerName == serverKey);
            if (tool == null) return Invalid(employee.Name + " holds no tool server " + serverKey + ". Grant it the tool server first.");
            ToolServer? server = await _Database.ToolServers.ReadAsync(grant.TenantId, tool.ToolServerId, token).ConfigureAwait(false);
            if (server == null || !server.Environment.Concat(server.Headers).Any(r => r.Secret == grant.SecretId || r.Secret == grant.SecretName)) return Invalid("Tool server " + serverKey + " names no variable or header for this secret.");
            grant.GranteeKind = SecretGranteeKindEnum.ToolServer;
            grant.ToolServerId = tool.ToolServerId;
            grant.GranteeName = tool.ToolServerName + " of " + employee.Name;
            return null;
        }

        private static AuthorityResult<SecretGrant>? AddDelivery(SecretGrant grant, SecretGrantRequest request)
        {
            string? variable = String.IsNullOrWhiteSpace(request.VariableName) ? null : request.VariableName.Trim();
            string? file = String.IsNullOrWhiteSpace(request.FileName) ? null : request.FileName.Trim();
            if (grant.DeliveryMode != SecretDeliveryModeEnum.File && file != null) return Invalid("FileName is for DeliveryMode File.");
            if (grant.GranteeKind == SecretGranteeKindEnum.ToolServer)
                return grant.DeliveryMode != SecretDeliveryModeEnum.EnvironmentVariable || variable != null ? Invalid("A tool server names its variables and headers itself. Leave VariableName out and DeliveryMode at EnvironmentVariable.") : null;
            if (grant.DeliveryMode == SecretDeliveryModeEnum.Brokered)
            {
                if (grant.GranteeKind == SecretGranteeKindEnum.WorkflowProfile) return Invalid("A check has no tool that uses a brokered secret. Choose EnvironmentVariable or File.");
                return variable != null ? Invalid("A brokered secret stays with Armada, so it has no VariableName.") : null;
            }

            string? wrong = SecretVariableNames.Refuse(variable);
            if (wrong != null) return Invalid(wrong);
            if (file != null && !Secret.IsValidName(file)) return Invalid("FileName has letters, digits, dots, dashes and underscores only.");
            grant.VariableName = variable;
            grant.FileName = file;
            return null;
        }

        private async Task<AuthorityResult<SecretGrant>?> AddHostAsync(SecretGrant grant, Secret secret, SecretGrantRequest request, CancellationToken token)
        {
            string? harborId = String.IsNullOrWhiteSpace(request.HarborId) ? null : request.HarborId.Trim();
            if (secret.HarborId != null && harborId != null && harborId != secret.HarborId) return Invalid("The value of " + secret.Name + " lives on Harbor " + secret.HarborId + " and is used there only.");
            if (secret.HarborId != null && grant.DeliveryMode == SecretDeliveryModeEnum.Brokered) return Invalid("Armada cannot use a value for a run that only a Harbor holds. Choose EnvironmentVariable or File.");
            if (harborId == null || harborId == secret.HarborId) return null;
            if (grant.DeliveryMode == SecretDeliveryModeEnum.Brokered) return Invalid("A brokered secret goes to no host, so it has no HarborId.");
            Harbor? harbor = await _Database.Harbors.ReadAsync(harborId, token).ConfigureAwait(false);
            if (harbor == null || (harbor.TenantId != null && harbor.TenantId != grant.TenantId)) return Fail<SecretGrant>(EmployeeWriteStatusEnum.NotFound, "No Harbor " + harborId + ".");
            grant.HarborId = harbor.Id;
            return null;
        }

        private async Task<AuthorityResult<SecretGrant>?> AddScopesAsync(SecretGrant grant, Secret secret, SecretGrantRequest request, CancellationToken token)
        {
            if (request.Scopes.Count > SecretGrant.MaxScopes) return Invalid("A grant has at most " + SecretGrant.MaxScopes + " scopes.");
            foreach (SecretGrantScope asked in request.Scopes)
            {
                string value = (asked?.Value ?? "").Trim();
                if (asked == null || value.Length == 0) return Invalid("Every scope names a Kind and a Value.");
                if (asked.Kind == SecretGrantScopeKindEnum.Vessel && value != SecretGrantScope.Any)
                {
                    Vessel? vessel = await _Database.Vessels.ReadAsync(grant.TenantId, value, token).ConfigureAwait(false) ?? await _Database.Vessels.ReadByNameAsync(grant.TenantId, value, token).ConfigureAwait(false);
                    if (vessel == null) return Fail<SecretGrant>(EmployeeWriteStatusEnum.NotFound, "No vessel " + value + ".");
                    value = vessel.Id;
                }
                else if (asked.Kind == SecretGrantScopeKindEnum.Duty)
                {
                    if (!Enum.TryParse(value, true, out DutyEnum duty) || !Enum.IsDefined(duty) || Char.IsAsciiDigit(value[0])) return Invalid("No duty " + value + ".");
                    value = duty.ToString();
                }
                else if (asked.Kind == SecretGrantScopeKindEnum.Registry && value == SecretGrantScope.Any)
                {
                    return Invalid("Name the registries. A key is never granted for every registry.");
                }
                else if (asked.Kind == SecretGrantScopeKindEnum.Registry)
                {
                    PackageRegistry? named = await _Database.Registries.ReadAsync(grant.TenantId, value, token).ConfigureAwait(false) ?? await _Database.Registries.ReadByNameAsync(grant.TenantId, value, token).ConfigureAwait(false);
                    if (named == null) return Fail<SecretGrant>(EmployeeWriteStatusEnum.NotFound, "No registry " + value + ".");
                    value = named.Id;
                }

                if (!grant.Scopes.Any(s => s.Kind == asked.Kind && s.Value == value)) grant.Scopes.Add(new SecretGrantScope(asked.Kind, value));
            }

            if (!grant.Scopes.Any(s => s.Kind == SecretGrantScopeKindEnum.Vessel)) return Invalid("Name at least one Vessel scope, or Vessel * for every vessel.");
            bool registry = grant.Scopes.Any(s => s.Kind == SecretGrantScopeKindEnum.Registry);
            if (SecretKinds.NeedsRegistry(secret.Kind) && !registry) return Invalid("A registry key is granted for a registry. Name a Registry scope.");
            if (registry && grant.GranteeKind != SecretGranteeKindEnum.Employee) return Invalid("Only an employee publishes, so only a grant to an employee names a registry.");
            if (grant.GranteeKind == SecretGranteeKindEnum.WorkflowProfile && grant.Scopes.Any(s => s.Kind == SecretGrantScopeKindEnum.Duty)) return Invalid("A check that a person starts has no duty.");
            return null;
        }

        // Follows SecretDeliveryPlanner: a conversation has no vessel, has the duty Converse and publishes nothing.
        private static string InConversations(SecretGrant grant)
        {
            if (grant.GranteeKind != SecretGranteeKindEnum.Employee || grant.DeliveryMode == SecretDeliveryModeEnum.Brokered || grant.Scopes.Any(s => s.Kind == SecretGrantScopeKindEnum.Registry)) return " Conversations do not get it.";
            List<SecretGrantScope> duties = grant.Scopes.Where(s => s.Kind == SecretGrantScopeKindEnum.Duty).ToList();
            if (duties.Count > 0 && !duties.Any(s => String.Equals(s.Value, nameof(DutyEnum.Converse), StringComparison.OrdinalIgnoreCase))) return " Conversations do not get it, because the grant names other duties.";
            return grant.Scopes.Any(s => s.Kind == SecretGrantScopeKindEnum.Vessel && s.Value == SecretGrantScope.Any)
                ? " In a conversation, the employee gets it when a person asks for it."
                : " Conversations do not get it. Only a grant for every vessel (*) covers them.";
        }

        private async Task ReadRunsAsync(SecretGrantPreview preview, SecretGrant grant, CancellationToken token)
        {
            EnumerationResult<Mission> missions = await _Database.Missions.EnumerateAsync(grant.TenantId, new EnumerationQuery { Employee = grant.EmployeeId, MaxResults = 1000 }, token).ConfigureAwait(false);
            Dictionary<string, string> vessels = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (Mission mission in missions.Objects.Where(m => m.EmployeeId == grant.EmployeeId && !_Done.Contains(m.Status)))
            {
                SecretWithheld? withheld = await _Planner.JudgeDraftAsync(await SecretRunReader.ReadAsync(_Database, Release, mission, null, token).ConfigureAwait(false), grant, token).ConfigureAwait(false);
                if (withheld == null) preview.ReceivingRuns++;
                if (preview.Runs.Count >= SecretGrantPreview.MaxRuns) continue;
                if (mission.VesselId != null && !vessels.ContainsKey(mission.VesselId)) vessels[mission.VesselId] = (await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false))?.Name ?? mission.VesselId;
                preview.Runs.Add(new SecretGrantRun
                {
                    MissionId = mission.Id, Title = mission.Title, Status = mission.Status.ToString(), VesselId = mission.VesselId, VesselName = mission.VesselId == null ? null : vessels[mission.VesselId],
                    Duty = DutyResolver.Of(mission), Withheld = withheld?.Reason, Message = withheld?.Message
                });
            }
        }

        private async Task DescribeAsync(SecretGrant grant, CancellationToken token)
        {
            await NameAsync(grant, token).ConfigureAwait(false);
            grant.State = await _Chain.ReadStateAsync(grant, DateTime.UtcNow, token).ConfigureAwait(false);
            if (Containment != null) grant.Containment = await Containment.AssessSecretAsync(grant, token).ConfigureAwait(false);
        }

        private async Task NameAsync(SecretGrant grant, CancellationToken token)
        {
            grant.SecretName ??= (await _Database.VaultSecrets.ReadAsync(grant.TenantId, grant.SecretId, token).ConfigureAwait(false))?.Name ?? grant.SecretId;
            if (grant.GranteeName != null) return;
            if (grant.WorkflowProfileId != null)
            {
                grant.GranteeName = (await _Database.WorkflowProfiles.ReadAsync(grant.WorkflowProfileId, null, token).ConfigureAwait(false))?.Name ?? grant.WorkflowProfileId;
                return;
            }

            string employee = grant.EmployeeId == null ? "" : (await _Database.Employees.ReadAsync(grant.TenantId, grant.EmployeeId, token).ConfigureAwait(false))?.Name ?? grant.EmployeeId;
            grant.GranteeName = grant.ToolServerId == null ? employee : ((await _Database.ToolServers.ReadAsync(grant.TenantId, grant.ToolServerId, token).ConfigureAwait(false))?.Name ?? grant.ToolServerId) + " of " + employee;
        }

        private async Task RecordAsync(AuthContext caller, SecretGrant grant, string eventType, string message, CancellationToken token)
        {
            ArmadaEvent evt = new ArmadaEvent(eventType, message)
            {
                TenantId = grant.TenantId, UserId = caller.UserId, EntityType = "secret_grant", EntityId = grant.Id,
                Payload = JsonSerializer.Serialize(new SecretGrantEventPayload { GrantId = grant.Id, SecretId = grant.SecretId, EmployeeId = grant.EmployeeId, WorkflowProfileId = grant.WorkflowProfileId, ToolServerId = grant.ToolServerId, SourceGrantId = grant.SourceGrantId, UserId = caller.UserId })
            };
            await _Database.Events.CreateAsync(evt, token).ConfigureAwait(false);
            OnChanged?.Invoke(evt, grant);
        }

        private static string How(SecretGrant grant)
        {
            if (grant.GranteeKind == SecretGranteeKindEnum.ToolServer) return "a variable or header of the tool server";
            return grant.DeliveryMode == SecretDeliveryModeEnum.Brokered ? "a value that only Armada's tools use" : grant.DeliveryMode == SecretDeliveryModeEnum.File ? "a file that " + grant.VariableName + " points to" : "the variable " + grant.VariableName;
        }

        private async Task<string> WhereAsync(SecretGrant grant, CancellationToken token)
        {
            List<string> parts = new List<string>();
            foreach (IGrouping<SecretGrantScopeKindEnum, SecretGrantScope> group in grant.Scopes.GroupBy(s => s.Kind).OrderBy(g => g.Key))
            {
                string kind = group.Key.ToString().ToLowerInvariant();
                List<string> names = new List<string>();
                foreach (SecretGrantScope scope in group)
                {
                    string? name = scope.Kind == SecretGrantScopeKindEnum.Vessel ? (await _Database.Vessels.ReadAsync(grant.TenantId, scope.Value, token).ConfigureAwait(false))?.Name
                        : scope.Kind == SecretGrantScopeKindEnum.Registry ? (await _Database.Registries.ReadAsync(grant.TenantId, scope.Value, token).ConfigureAwait(false))?.Name : null;
                    names.Add(name ?? scope.Value);
                }

                parts.Add(group.Any(s => s.Value == SecretGrantScope.Any) ? "for every " + kind : "for " + kind + " " + String.Join(", ", names));
            }

            return String.Join(", ", parts);
        }

        private static string TenantOf(AuthContext caller)
        {
            return String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
        }

        private static AuthorityResult<SecretGrant> Invalid(string message)
        {
            return Fail<SecretGrant>(EmployeeWriteStatusEnum.Invalid, message);
        }

        private static AuthorityResult<SecretGrant> Lacks(string message)
        {
            return Fail<SecretGrant>(EmployeeWriteStatusEnum.Forbidden, message + " A person grants it in the Vault.", AuthorityDecisionTable.AuthorityRequiredCode);
        }

        private static AuthorityResult<T> Fail<T>(EmployeeWriteStatusEnum status, string message, string? code = null) where T : class
        {
            return AuthorityResult<T>.Fail(status, message, code);
        }

        #endregion
    }
}
