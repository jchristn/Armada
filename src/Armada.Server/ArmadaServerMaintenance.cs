namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Runtime.CompilerServices;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Hosting;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Core.Storage;
    using Armada.Runtimes;
    using Armada.Server.Hosting;
    using Armada.Server.Mcp;
    using Armada.Server.Mcp.Tools;
    using Armada.Server.Routes;
    using Armada.Server.WebSocket;
    using ArmadaConstants = Armada.Core.Constants;
    using SyslogLogging;
    using Voltaic;
    using Voltaic.Core;
    using Voltaic.Mcp;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// Startup provisioning (local secrets, the default credential policy, the synthetic admin, bundled battery packs)
    /// and the background loops (health check, usage capture) plus the remote tunnel request handler. Split from
    /// ArmadaServer (R17-3.2).
    /// Thread safety: each loop runs on its own task; shared state lives on the server.
    /// </summary>
    internal sealed class ArmadaServerMaintenance
    {
        #region Private-Members

        private readonly string _Header = "[ArmadaServerMaintenance] ";
        private readonly ArmadaServer _Server;
        private readonly ArmadaServerComponents _Components;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal ArmadaServerMaintenance(ArmadaServer admiral)
        {
            _Server = admiral ?? throw new ArgumentNullException(nameof(admiral));
            _Components = admiral.Components;
        }

        #endregion

        #region Internal-Methods

        internal void SeedBundledBatteryPacks(BatteryPackCatalog catalog)
        {
            // A managed battery directory (Evaluation.BatteryDirectory or ARMADA_BATTERY_DIR, which the server image sets
            // under the data directory) is writable and survives upgrades; fill it with the bundled packs it lacks.
            string? target = catalog.ResolveExplicitDirectory();
            if (target == null) return;
            BatteryPackSeedResult seed = BatteryPackSeeder.Seed(BatteryPackCatalog.BundledDirectory(), target);
            if (seed.SkippedReason != null)
            {
                string message = _Header + "battery packs not seeded into " + target + ": " + seed.SkippedReason;
                if (seed.SkippedReason.StartsWith("Cannot", StringComparison.Ordinal)) _Components.Logging.Warn(message);
                else _Components.Logging.Info(message);
                return;
            }

            _Components.Logging.Info(_Header + "battery directory " + target + ": seeded " + seed.Added.Count + " bundled pack(s)"
                + (seed.Added.Count > 0 ? " (" + String.Join(", ", seed.Added) + ")" : "")
                + ", kept " + seed.Preserved.Count + " existing, " + seed.Retired.Count + " deleted by an operator");
            foreach (string failure in seed.Failed)
                _Components.Logging.Warn(_Header + "could not seed battery pack " + failure + " (the directory must be writable by the Admiral's user)");
        }

        internal async Task EnforceDefaultCredentialPolicyAsync()
        {
            DefaultCredentialService defaults = new DefaultCredentialService(_Components.Database, _Components.Logging);
            await defaults.ApplyInitialAdminPasswordAsync(Environment.GetEnvironmentVariable(DefaultCredentialService.InitialAdminPasswordEnvironmentVariable)).ConfigureAwait(false);
            await defaults.RetireDefaultBearerTokenAsync().ConfigureAwait(false);

            List<string> inUse = await defaults.GetDefaultsInUseAsync().ConfigureAwait(false);
            if (inUse.Count == 0) return;

            string summary = String.Join("; ", inUse);
            if (DefaultCredentialService.IsLoopbackHostname(_Components.Settings.Rest.Hostname))
            {
                _Components.Logging.Warn(_Header + "default credentials are in use (" + summary + "); change the admin password before exposing this Admiral beyond localhost");
                return;
            }

            if (_Components.Settings.AllowDefaultCredentialsOnNetwork)
            {
                _Components.Logging.Warn(_Header + "listening on non-loopback hostname " + _Components.Settings.Rest.Hostname + " with default credentials in use (" + summary + ") because AllowDefaultCredentialsOnNetwork is set");
                return;
            }

            string message =
                "Refusing to listen on non-loopback hostname '" + _Components.Settings.Rest.Hostname + "' while default credentials are in use (" + summary + "). " +
                "Set the " + DefaultCredentialService.InitialAdminPasswordEnvironmentVariable + " environment variable (first start), or start on localhost and change the admin password " +
                "(dashboard or PUT /api/v1/account/password), or set AllowDefaultCredentialsOnNetwork to true to accept the risk.";
            _Components.Logging.Warn(_Header + message);
            throw new UnsafeListenerConfigurationException(message, _Components.Settings.Rest.Hostname);
        }

        internal void EnsureLocalSecrets()
        {
            bool generatedApiKey = false;
            bool generatedSessionKey = false;

            // A hosted Admiral (2.0.0) has no API key: it is one shared secret that would bypass tenant identity.
            if (String.IsNullOrEmpty(_Components.Settings.ApiKey) && !_Components.Settings.HostedMode)
            {
                _Components.Settings.ApiKey = "ak_" + Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
                generatedApiKey = true;
            }

            if (String.IsNullOrEmpty(_Components.Settings.SessionTokenEncryptionKey))
            {
                // A new SessionTokenService with no key generates a random one; persist it so tokens survive restarts.
                _Components.Settings.SessionTokenEncryptionKey = new SessionTokenService().GetKeyBase64();
                generatedSessionKey = true;
            }

            // Settings built in code (no file) are only written when secrets were generated, as before. Settings loaded
            // from a file are always written back, so properties added by an upgrade appear in it with their defaults.
            bool loadedFromFile = !String.IsNullOrEmpty(_Components.Settings.SettingsFilePath);
            if (!generatedApiKey && !generatedSessionKey && !loadedFromFile) return;

            try
            {
                bool written = _Components.Settings.WriteBack();
                if (generatedApiKey) _Components.Logging.Info(_Header + "generated local API key for CLI authentication and saved to settings");
                if (generatedSessionKey) _Components.Logging.Info(_Header + "generated session token encryption key and saved to settings");
                if (written) _Components.Logging.Info(_Header + "settings file " + _Components.Settings.EffectiveSettingsFilePath + " rewritten with every current setting; the previous file is kept as a backup");
            }
            catch (Exception ex)
            {
                if (generatedApiKey || generatedSessionKey)
                    _Components.Logging.Warn(_Header + "generated local secrets but could not persist settings (sign-ins will not survive a restart): " + ex.ToString());
                else
                    _Components.Logging.Warn(_Header + "could not rewrite settings file " + _Components.Settings.EffectiveSettingsFilePath + " with current settings: " + ex.Message);
            }
        }

        internal async Task SeedSyntheticAdminAsync()
        {
            _Components.Logging.Debug(_Header + "seeding synthetic admin identity for API key");

            // Create system tenant if not exists
            TenantMetadata? existingTenant = await _Components.Database.Tenants.ReadAsync(ArmadaConstants.SystemTenantId).ConfigureAwait(false);
            if (existingTenant == null)
            {
                TenantMetadata systemTenant = new TenantMetadata();
                systemTenant.Id = ArmadaConstants.SystemTenantId;
                systemTenant.Name = ArmadaConstants.SystemTenantName;
                systemTenant.IsProtected = true;
                await _Components.Database.Tenants.CreateAsync(systemTenant).ConfigureAwait(false);
                await _Components.EmployeeSeeds.SeedTenantAsync(systemTenant.Id).ConfigureAwait(false);
            }

            // Create system user if not exists
            UserMaster? existingUser = await _Components.Database.Users.ReadByIdAsync(ArmadaConstants.SystemUserId).ConfigureAwait(false);
            if (existingUser == null)
            {
                UserMaster systemUser = new UserMaster();
                systemUser.Id = ArmadaConstants.SystemUserId;
                systemUser.TenantId = ArmadaConstants.SystemTenantId;
                systemUser.Email = ArmadaConstants.SystemUserEmail;
                // The system identity backs the local API key only; password login is refused for it, and its stored
                // password is a random value nobody knows.
                systemUser.PasswordSha256 = UserMaster.ComputePasswordHash(Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"));
                systemUser.IsAdmin = true;
                systemUser.IsTenantAdmin = true;
                systemUser.IsProtected = true;
                await _Components.Database.Users.CreateAsync(systemUser).ConfigureAwait(false);
            }

            _Components.Logging.Debug(_Header + "synthetic admin identity ready");
        }

        // Usage capture scheduler: rebuild the groups and start the due captures. Every attempt is its own dedicated
        // UsageProbe job, never a captain launch slot or state change. The tick is unconditional: a tick that observes the
        // switch turned off invalidates the generation and cancels the probes it still has in flight, which a call skipped
        // while capture is disabled could never do.
        internal async Task UsageCaptureLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(_Components.Settings.HeartbeatIntervalSeconds * 1000, token).ConfigureAwait(false);
                    await _Components.UsageCaptureScheduler.TickAsync(token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { break; }
                catch (Exception usageEx) { _Components.Logging.Warn(_Header + "usage capture scheduling error: " + usageEx.Message); }
            }
        }

        internal async Task TenantSweepLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(TenantLifecycleSweeper.Interval, token).ConfigureAwait(false);
                    await _Components.TenantSweeper.TickAsync(DateTime.UtcNow, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { break; }
                catch (Exception sweepEx) { _Components.Logging.Warn(_Header + "tenant housekeeping error: " + sweepEx.Message); }
            }
        }

        internal async Task SocketCredentialLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(ArmadaWebSocketHub.CredentialSweepInterval, token).ConfigureAwait(false);
                    if (_Components.WebSocketHub != null) await _Components.WebSocketHub.SweepCredentialsAsync(token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { break; }
                catch (Exception sweepEx) { _Components.Logging.Warn(_Header + "socket credential check error: " + sweepEx.Message); }
            }
        }

        internal async Task HealthCheckLoopAsync(CancellationToken token)
        {
            // Waits a previous server run left open end at this restart; the next evaluation opens fresh ones.
            try
            {
                int closed = await _Components.Admiral.CloseInterruptedWaitsAsync(token).ConfigureAwait(false);
                if (closed > 0) _Components.Logging.Info(_Header + "closed " + closed + " mission wait interval(s) left open by the previous run");
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "closing interrupted mission waits failed: " + ex.Message);
            }

            // Reset captains left in Working state with dead processes from previous server run
            try
            {
                await _Components.Admiral.CleanupStaleCaptainsAsync(token).ConfigureAwait(false);
                _Components.Logging.Debug(_Header + "startup stale captain cleanup completed");
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "startup stale captain cleanup error: " + ex.ToString());
            }

            // Cancel Armada checks left Running by the previous process. Their command died with that process.
            try
            {
                await _Components.CheckRunService.CancelInterruptedRunsAsync(_Components.StartUtc, token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "startup interrupted-check cancellation error: " + ex.Message);
            }

            // Run an immediate health check on startup to dispatch any pending missions
            try
            {
                await _Components.Admiral.HealthCheckAsync(token).ConfigureAwait(false);
                await _Components.DeploymentService.MonitorRolloutWindowsAsync(token).ConfigureAwait(false);
                _Components.Logging.Debug(_Header + "startup health check completed");
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "startup health check error: " + ex.ToString());
            }

            while (!token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(_Components.Settings.HeartbeatIntervalSeconds * 1000, token).ConfigureAwait(false);
                    await _Components.Admiral.HealthCheckAsync(token).ConfigureAwait(false);
                    await _Components.DeploymentService.MonitorRolloutWindowsAsync(token).ConfigureAwait(false);

                    // Drive the merge queue so auto-enqueued entries land without a manual trigger.
                    try { await _Components.MergeQueue.ProcessQueueAsync(token).ConfigureAwait(false); }
                    catch (Exception mqEx) { _Components.Logging.Warn(_Header + "merge queue processing error: " + mqEx.Message); }

                    // Harbor metrics: links closed past the reconnect grace become disconnects; idle minute samples are written.
                    try { await _Components.HarborMetricsRecorder.SweepAsync(token).ConfigureAwait(false); }
                    catch (Exception harborEx) when (!(harborEx is OperationCanceledException)) { _Components.Logging.Warn(_Header + "harbor metrics sweep error: " + harborEx.Message); }

                    // Reap background jobs whose worker died so they do not hang in Running.
                    try { await _Components.JobService.MaintainAsync(token).ConfigureAwait(false); }
                    catch (Exception jobEx) { _Components.Logging.Warn(_Header + "job maintenance error: " + jobEx.Message); }

                    // Vessel health schedule: start an evaluation per tenant every RepositoryHealth.IntervalMinutes
                    // (0 disables). Elapsed time is tracked from the last evaluation job, so restarts do not re-trigger.
                    try { await _Components.VesselHealthService.RunScheduleAsync(token).ConfigureAwait(false); }
                    catch (Exception healthEx) when (!(healthEx is OperationCanceledException)) { _Components.Logging.Warn(_Header + "vessel health schedule error: " + healthEx.Message); }

                    // Autonomous mission recovery: classify failures, open/link incidents, dispatch bounded
                    // rescue missions, and advance incidents Open -> Mitigated -> Closed from mission evidence.
                    try { await _Components.MissionRecovery.MaintainAsync(token).ConfigureAwait(false); }
                    catch (Exception recoveryEx) { _Components.Logging.Warn(_Header + "mission recovery error: " + recoveryEx.Message); }

                    // Fleet actions: follow Mission-run voyages and dispatch paced pending targets.
                    try { await _Components.FleetActionRunner.SyncMissionRunsAsync(token).ConfigureAwait(false); }
                    catch (Exception fleetActionEx) when (!(fleetActionEx is OperationCanceledException)) { _Components.Logging.Warn(_Header + "fleet action sync error: " + fleetActionEx.Message); }

                    // Run log rotation every 10 health check cycles
                    _Components.HealthCheckCycles++;
                    if (_Components.HealthCheckCycles % 10 == 0)
                    {
                        string captainLogDir = Path.Combine(_Components.Settings.LogDirectory, "captains");
                        _Components.LogRotation.RotateAllInDirectory(captainLogDir);
                        _Components.LogRotation.RotateIfNeeded(Path.Combine(_Components.Settings.LogDirectory, "admiral.log"));
                        await _Components.PlanningSessions.MaintainSessionsAsync(token).ConfigureAwait(false);
                        await _Components.ObjectiveRefinementSessions.MaintainSessionsAsync(token).ConfigureAwait(false);

                        // Sweep managed model endpoints, deduplicated by base URL, so their health status stays current.
                        try { await _Components.ModelEndpointService.CheckHealthAllAsync(token).ConfigureAwait(false); }
                        catch (Exception epEx) { _Components.Logging.Warn(_Header + "model endpoint health sweep error: " + epEx.Message); }
                    }

                    // Employee track records: at the start, which fills in the history after an upgrade, and then about every 17 minutes.
                    if (_Components.HealthCheckCycles % 100 == 1)
                    {
                        try { await new EmployeeTrackRecordService(_Components.Database).RefreshAllAsync(_Components.Settings.RoutingData.HalfLifeDays, token).ConfigureAwait(false); }
                        catch (Exception trackRecordEx) when (!(trackRecordEx is OperationCanceledException)) { _Components.Logging.Warn(_Header + "employee track record error: " + trackRecordEx.Message); }
                    }

                    // Run data expiry every 100 health check cycles (100 x HeartbeatIntervalSeconds plus loop time; about 17 minutes at the default 10 s)
                    if (_Components.HealthCheckCycles % 100 == 0)
                    {
                        // A data-expiry failure is logged and does not stop the later retention steps.
                        if (_Components.DataExpiry != null)
                        {
                            try { _Components.DataExpiry.RetentionDays = _Components.Settings.DataRetentionDays; await _Components.DataExpiry.PurgeExpiredDataAsync(token).ConfigureAwait(false); }
                            catch (Exception expiryEx) when (!(expiryEx is OperationCanceledException)) { _Components.Logging.Warn(_Header + "data expiry error: " + expiryEx.Message); }
                        }

                        // 2.0.0: a tenant whose plan keeps data for fewer days than the server gets its own pass.
                        try { await new TenantRetentionPass(_Components.Database, _Components.Settings, _Components.Logging).RunAsync(token).ConfigureAwait(false); }
                        catch (Exception tenantExpiryEx) when (!(tenantExpiryEx is OperationCanceledException)) { _Components.Logging.Warn(_Header + "tenant retention error: " + tenantExpiryEx.Message); }

                        // Wait storage uses its independent concurrency retention policy on every provider.
                        try { await _Components.Database.MissionWaitIntervals.DeleteExpiredAsync(DateTime.UtcNow.AddDays(-_Components.Settings.Concurrency.WaitIntervalRetentionDays), token).ConfigureAwait(false); }
                        catch (Exception waitExpiryEx) when (!(waitExpiryEx is OperationCanceledException)) { _Components.Logging.Warn(_Header + "mission wait expiry error: " + waitExpiryEx.Message); }

                        // Selection history keeps UsageSelection.DecisionRetentionDays on every provider; live and debt-bearing decisions stay.
                        try { await new CaptainSelectionRetentionService(_Components.Database).PruneAsync(DateTime.UtcNow, _Components.Settings.EffectiveUsageSelection.DecisionRetentionDays, token: token).ConfigureAwait(false); }
                        catch (Exception selectionExpiryEx) when (!(selectionExpiryEx is OperationCanceledException)) { _Components.Logging.Warn(_Header + "selection history expiry error: " + selectionExpiryEx.Message); }

                        await _Server.RequestHistory.PurgeExpiredRequestHistoryAsync(token).ConfigureAwait(false);

                        // Retention: Ask threads (archive/delete), finished jobs, finished import batches.
                        try { await _Components.Retention.PruneAsync(token).ConfigureAwait(false); }
                        catch (Exception retentionEx) when (!(retentionEx is OperationCanceledException)) { _Components.Logging.Warn(_Header + "retention pruning error: " + retentionEx.Message); }

                        // Fleet actions: prune finished runs older than FleetActions.RunRetentionDays.
                        try { await _Components.FleetActionRunner.PruneExpiredRunsAsync(token).ConfigureAwait(false); }
                        catch (Exception pruneEx) when (!(pruneEx is OperationCanceledException)) { _Components.Logging.Warn(_Header + "fleet action run pruning error: " + pruneEx.Message); }
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _Components.Logging.Warn(_Header + "health check error: " + ex.ToString());
                }
            }
        }

        internal async Task<RemoteTunnelRequestResult> HandleRemoteTunnelRequestAsync(RemoteTunnelEnvelope envelope, CancellationToken token)
        {
            string method = envelope.Method?.Trim().ToLowerInvariant() ?? String.Empty;
            switch (method)
            {
                case "armada.http.request":
                case "armada.ws.open":
                case "armada.ws.message":
                case "armada.ws.close":
                    return await _Components.RemoteDashboardRelay.HandleAsync(envelope, token).ConfigureAwait(false);
            }

            return new RemoteTunnelRequestResult
            {
                StatusCode = 404,
                ErrorCode = "unsupported_method",
                Message = "Tunnel method " + envelope.Method + " is not supported. Use generic dashboard relay methods instead."
            };
        }

        #endregion
    }
}
