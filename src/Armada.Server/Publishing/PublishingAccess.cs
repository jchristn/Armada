namespace Armada.Server.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Publishing;
    using Armada.Core.Settings;
    using Armada.Server.Mcp.Tools;

    /// <summary>
    /// What a caller may see and do of publishing, for REST, WebSocket and MCP alike. A global admin of an Admiral its owner runs
    /// sees every tenant, a tenant admin the tenant, anyone else what is their own.
    /// </summary>
    public sealed class PublishingAccess
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly ReleaseService _Releases;
        private readonly LineageContext _Lineages;
        private readonly ServerPublishing _Publishing;

        #endregion

        #region Constructors-and-Factories

        internal PublishingAccess(DatabaseDriver database, ArmadaSettings settings, ReleaseService releases, LineageContext lineages, ServerPublishing publishing)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Releases = releases ?? throw new ArgumentNullException(nameof(releases));
            _Lineages = lineages ?? throw new ArgumentNullException(nameof(lineages));
            _Publishing = publishing ?? throw new ArgumentNullException(nameof(publishing));
        }

        #endregion

        #region Internal-Methods

        internal async Task<PublishingOutcome<EnumerationResult<FleetDependency>>> DependenciesAsync(AuthContext caller, string fleetId, EnumerationQuery query, CancellationToken token)
        {
            Fleet? fleet = await McpCallerScope.ReadFleetAsync(_Database, caller, fleetId).ConfigureAwait(false);
            if (fleet == null) return PublishingOutcome<EnumerationResult<FleetDependency>>.Fail(404, "Fleet not found: " + fleetId + ".");
            EnumerationResult<FleetDependency> page = await _Publishing.Dependencies.EnumerateAsync(fleet.TenantId ?? TenantOf(caller), fleet.Id, query, token).ConfigureAwait(false);
            if (!caller.IsAdmin && !caller.IsTenantAdmin) await HideAsync(caller, page).ConfigureAwait(false);
            return PublishingOutcome<EnumerationResult<FleetDependency>>.Ok(page);
        }

        internal async Task<PublishingOutcome<FleetDependencyScanResult>> ScanAsync(AuthContext caller, string fleetId, CancellationToken token)
        {
            Fleet? fleet = await McpCallerScope.ReadFleetAsync(_Database, caller, fleetId).ConfigureAwait(false);
            if (fleet == null) return PublishingOutcome<FleetDependencyScanResult>.Fail(404, "Fleet not found: " + fleetId + ".");
            return PublishingOutcome<FleetDependencyScanResult>.Ok(await _Publishing.Dependencies.ScanAsync(fleet.TenantId ?? TenantOf(caller), fleet.Id, null, token).ConfigureAwait(false));
        }

        internal Task<EnumerationResult<Propagation>> PropagationsAsync(AuthContext caller, EnumerationQuery query, string? releaseId, CancellationToken token)
        {
            return _Publishing.Propagations.EnumerateAsync(Scope(caller, query), query, releaseId, token);
        }

        internal async Task<PublishingOutcome<Propagation>> PropagationAsync(AuthContext caller, string id, CancellationToken token)
        {
            Propagation? propagation = await _Database.Propagations.ReadAsync(TenantOf(caller), id, token).ConfigureAwait(false);
            return propagation == null || !Owns(caller, propagation.UserId)
                ? PublishingOutcome<Propagation>.Fail(404, "Propagation not found: " + id + ".") : PublishingOutcome<Propagation>.Ok(propagation);
        }

        internal async Task<PublishingOutcome<Propagation>> SettleAsync(AuthContext caller, string? id, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(id)) return PublishingOutcome<Propagation>.Fail(400, "PropagationId is required.");
            PublishingOutcome<Propagation> found = await PropagationAsync(caller, id, token).ConfigureAwait(false);
            return found.Value == null ? found : PublishingOutcome<Propagation>.Ok(await _Publishing.Propagations.SettleByPersonAsync(found.Value, token).ConfigureAwait(false));
        }

        internal async Task<PublishingOutcome<Propagation>> OpenAsync(AuthContext caller, PropagationOpenRequest? request, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(request?.ReleaseId)) return PublishingOutcome<Propagation>.Fail(400, "ReleaseId is required.");
            Release? release = await _Releases.ReadAsync(caller, request.ReleaseId, token).ConfigureAwait(false);
            if (release == null) return PublishingOutcome<Propagation>.Fail(404, "Release not found: " + request.ReleaseId + ".");
            PropagationOpening opening = new PropagationOpening
            {
                TenantId = release.TenantId ?? TenantOf(caller),
                ReleaseId = release.Id,
                Packages = request.Packages ?? new List<string>(),
                Cause = await _Lineages.PositionOfAsync(caller, token).ConfigureAwait(false),
                EmployeeId = caller.EmployeeId,
                UserId = caller.UserId
            };
            try
            {
                return PublishingOutcome<Propagation>.Ok(await _Publishing.Propagations.OpenAsync(opening, token).ConfigureAwait(false), 201);
            }
            catch (InvalidOperationException e)
            {
                return PublishingOutcome<Propagation>.Fail(409, e.Message);
            }
        }

        internal Task<EnumerationResult<OutwardPost>> PostsAsync(AuthContext caller, EnumerationQuery query, string? releaseId, CancellationToken token)
        {
            return _Publishing.Posts.EnumerateAsync(Scope(caller, query), query, releaseId, token);
        }

        internal async Task<PublishingOutcome<OutwardPost>> PostAsync(AuthContext caller, string id, CancellationToken token)
        {
            OutwardPost? post = await _Database.OutwardPosts.ReadAsync(TenantOf(caller), id, token).ConfigureAwait(false);
            return post == null || !Owns(caller, post.UserId) ? PublishingOutcome<OutwardPost>.Fail(404, "Outward post not found: " + id + ".") : PublishingOutcome<OutwardPost>.Ok(post);
        }

        internal Task<PublishingOutcome<OutwardPost>> SendAsync(AuthContext caller, OutwardPostRequest? request, CancellationToken token)
        {
            return _Publishing.Posts.PostAsync(caller, request, token);
        }

        internal Task<EnumerationResult<HostToolchain>> ToolchainsAsync(AuthContext caller, EnumerationQuery query, string? hostId, CancellationToken token)
        {
            return _Publishing.Toolchains.EnumerateAsync(SeesAll(caller) ? null : TenantOf(caller), query, hostId, token);
        }

        internal async Task<EnumerationResult<HostToolchain>> ProbeAsync(AuthContext caller, CancellationToken token)
        {
            await _Publishing.Toolchains.ProbeAsync(SeesAll(caller) ? null : TenantOf(caller), token).ConfigureAwait(false);
            return await ToolchainsAsync(caller, new EnumerationQuery(), null, token).ConfigureAwait(false);
        }

        internal async Task<PublishingOutcome<RemoteProtection>> ProtectionAsync(AuthContext caller, string vesselId, CancellationToken token)
        {
            Vessel? vessel = await McpCallerScope.ReadVesselAsync(_Database, caller, vesselId).ConfigureAwait(false);
            return vessel == null ? PublishingOutcome<RemoteProtection>.Fail(404, "Vessel not found: " + vesselId + ".")
                : PublishingOutcome<RemoteProtection>.Ok(await _Publishing.Protection.ReadAsync(vessel, token).ConfigureAwait(false));
        }

        internal async Task<PublishingOutcome<ReleaseWorkflow>> StartWorkflowAsync(AuthContext caller, string? vesselId, string? releaseId, CancellationToken token)
        {
            Release? release = String.IsNullOrWhiteSpace(releaseId) ? null : await _Releases.ReadAsync(caller, releaseId, token).ConfigureAwait(false);
            return release == null ? PublishingOutcome<ReleaseWorkflow>.Fail(404, "Release not found: " + releaseId + ".")
                : await _Publishing.Workflows.StartAsync(caller, vesselId, release.Id, token).ConfigureAwait(false);
        }

        internal async Task<PublishingOutcome<ReleaseWorkflow>> WorkflowAsync(AuthContext caller, string releaseId, CancellationToken token)
        {
            Release? release = await _Releases.ReadAsync(caller, releaseId, token).ConfigureAwait(false);
            ReleaseWorkflow? workflow = release == null ? null : await _Database.ReleaseWorkflows.ReadAsync(release.TenantId ?? TenantOf(caller), release.Id, token).ConfigureAwait(false);
            return workflow == null ? PublishingOutcome<ReleaseWorkflow>.Fail(404, "No workflow was started for release " + releaseId + ".") : PublishingOutcome<ReleaseWorkflow>.Ok(workflow);
        }

        internal async Task<PublishingOutcome<ReleaseAudit>> AuditAsync(AuthContext caller, string releaseId, CancellationToken token)
        {
            Release? release = await _Releases.ReadAsync(caller, releaseId, token).ConfigureAwait(false);
            return release == null ? PublishingOutcome<ReleaseAudit>.Fail(404, "Release not found: " + releaseId + ".")
                : PublishingOutcome<ReleaseAudit>.Ok(await _Publishing.Audits.ReadAsync(release, token).ConfigureAwait(false));
        }

        #endregion

        #region Private-Methods

        private static string TenantOf(AuthContext caller)
        {
            return String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
        }

        private bool SeesAll(AuthContext caller)
        {
            return caller.IsAdmin && !_Settings.HostedMode;
        }

        private static bool Owns(AuthContext caller, string? userId)
        {
            return caller.IsAdmin || caller.IsTenantAdmin || String.Equals(userId, caller.UserId, StringComparison.Ordinal);
        }

        private string? Scope(AuthContext caller, EnumerationQuery query)
        {
            query.UserId = caller.IsAdmin || caller.IsTenantAdmin ? null : caller.UserId;
            return SeesAll(caller) ? null : TenantOf(caller);
        }

        // Another person's repository is not named to someone who cannot see it. That something publishes the package stays.
        private async Task HideAsync(AuthContext caller, EnumerationResult<FleetDependency> page)
        {
            foreach (IGrouping<string?, FleetDependency> rows in page.Objects.GroupBy(r => r.PublisherVesselId).ToList())
            {
                if (rows.Key == null || await McpCallerScope.ReadVesselAsync(_Database, caller, rows.Key).ConfigureAwait(false) != null) continue;
                foreach (FleetDependency row in rows)
                {
                    row.PublisherVesselId = null;
                    row.PublisherVesselName = null;
                }
            }
        }

        #endregion
    }
}
