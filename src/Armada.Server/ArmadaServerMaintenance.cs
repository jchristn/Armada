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
        private Task _MergeQueuePass = Task.CompletedTask;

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

        /// <summary>
        /// Give the default administrator a way in when it has none, and take the enrollment code of the environment. What
        /// they yield goes to the console and to a file only this account can read, never to the log.
        /// </summary>
        internal async Task EnsureFirstCredentialAsync()
        {
            FirstCredentialService first = _Components.FirstCredential;
            FirstSignIn? shown = await first.EnsureAsync(Environment.GetEnvironmentVariable(FirstCredentialService.InitialAdminPasswordEnvironmentVariable)).ConfigureAwait(false);
            await first.RegisterEnrollmentCodeAsync(Environment.GetEnvironmentVariable(FirstCredentialService.EnrollmentCodeEnvironmentVariable)).ConfigureAwait(false);

            // Nothing this process starts needs them.
            Environment.SetEnvironmentVariable(FirstCredentialService.InitialAdminPasswordEnvironmentVariable, null);
            Environment.SetEnvironmentVariable(FirstCredentialService.EnrollmentCodeEnvironmentVariable, null);
            if (shown == null) return;

            string file = Path.Combine(_Components.Settings.DataDirectory, FirstCredentialService.NoticeFileName);
            Console.Out.WriteLine();
            Console.Out.WriteLine("Sign in as " + shown.Email);
            Console.Out.WriteLine(shown.Password != null ? "Password: " + shown.Password : "One-time sign-in code: " + shown.Code);
            Console.Out.WriteLine("This is shown once. It is also in " + file + " until the first sign-in.");
            Console.Out.WriteLine();
            _Components.Logging.Warn(_Header + "the first sign-in of " + shown.Email + " is in " + file);
        }

        /// <summary>
        /// Write settings that were loaded from a file back, so that properties an upgrade added appear in it.
        /// </summary>
        internal void WriteSettingsBack()
        {
            if (String.IsNullOrEmpty(_Components.Settings.SettingsFilePath)) return;
            try
            {
                if (_Components.Settings.WriteBack())
                    _Components.Logging.Info(_Header + "settings file " + _Components.Settings.EffectiveSettingsFilePath + " rewritten with every current setting; the previous file is kept as a backup");
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "could not rewrite settings file " + _Components.Settings.EffectiveSettingsFilePath + " with current settings: " + ex.Message);
            }
        }

        internal async Task SeedSyntheticAdminAsync()
        {
            _Components.Logging.Debug(_Header + "seeding the system identity");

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
                // The system identity is for the Admiral's own work. Nobody signs in as it.
                systemUser.PasswordSha256 = UserMaster.PasswordNeverSet;
                systemUser.IsAdmin = true;
                systemUser.IsTenantAdmin = true;
                systemUser.IsProtected = true;
                await _Components.Database.Users.CreateAsync(systemUser).ConfigureAwait(false);
            }

            _Components.Logging.Debug(_Header + "system identity ready");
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

                    // Drive the merge queue so auto-enqueued entries land without a manual trigger. A pass builds and tests, so
                    // it runs beside the loop: the dispatch and the recoveries of the next cycles do not wait for it.
                    if (_MergeQueuePass.IsCompleted) _MergeQueuePass = Task.Run(() => ProcessMergeQueueAsync(token), CancellationToken.None);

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
                    if (_Components.Publishing != null) await _Components.Publishing.AdvanceAsync(token).ConfigureAwait(false);

                    // Run log rotation every 10 health check cycles
                    _Components.HealthCheckCycles++;
                    if (_Components.HealthCheckCycles % 10 == 0)
                    {
                        string captainLogDir = Path.Combine(_Components.Settings.LogDirectory, "captains");
                        _Components.LogRotation.RotateAllInDirectory(captainLogDir);
                        _Components.LogRotation.RotateIfNeeded(Path.Combine(_Components.Settings.LogDirectory, "admiral.log"));

                        // Scratch workspaces past their retention and the sizes of the open ones, then expired artifacts (AG-6.8, AG-6.9).
                        try
                        {
                            await _Components.ScratchWorkspaces.SweepAsync(token: token).ConfigureAwait(false);
                            await _Components.Artifacts.SweepExpiredAsync(token: token).ConfigureAwait(false);
                        }
                        catch (Exception storageEx) when (!(storageEx is OperationCanceledException)) { _Components.Logging.Warn(_Header + "scratch workspace and artifact sweep error: " + storageEx.Message); }

                        if (_Components.Publishing != null) await _Components.Publishing.SweepAsync(token).ConfigureAwait(false);

                        // Reading docks of conversations archived or idle past conversations.readingDockIdleMinutes (AG-3.13).
                        if (_Components.ReadingDocks != null)
                        {
                            try { await _Components.ReadingDocks.SweepAsync(token).ConfigureAwait(false); }
                            catch (Exception dockEx) when (!(dockEx is OperationCanceledException)) { _Components.Logging.Warn(_Header + "reading dock sweep error: " + dockEx.Message); }
                        }

                        // Sweep managed model endpoints, deduplicated by base URL, so their health status stays current.
                        try { await _Components.ModelEndpointService.CheckHealthAllAsync(token).ConfigureAwait(false); }
                        catch (Exception epEx) { _Components.Logging.Warn(_Header + "model endpoint health sweep error: " + epEx.Message); }
                    }

                    // Lineages that closed while the Admiral went down have no retrospective yet.
                    if (_Components.HealthCheckCycles == 1)
                    {
                        try { await _Components.Retrospectives.CatchUpAsync(token).ConfigureAwait(false); }
                        catch (Exception retrospectiveEx) when (!(retrospectiveEx is OperationCanceledException)) { _Components.Logging.Warn(_Header + "retrospective catch-up error: " + retrospectiveEx.Message); }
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
                        TenantRetentionPass tenantRetention = new TenantRetentionPass(_Components.Database, _Components.Settings, _Components.Logging);
                        foreach (Armada.Core.Services.Interfaces.ITenantRetainedRecords retained in _Components.TenantRetained) tenantRetention.Retained.Add(retained);
                        try { await tenantRetention.RunAsync(token).ConfigureAwait(false); }
                        catch (Exception tenantExpiryEx) when (!(tenantExpiryEx is OperationCanceledException)) { _Components.Logging.Warn(_Header + "tenant retention error: " + tenantExpiryEx.Message); }

                        // Wait storage uses its independent concurrency retention policy on every provider.
                        try { await _Components.Database.MissionWaitIntervals.DeleteExpiredAsync(DateTime.UtcNow.AddDays(-_Components.Settings.Concurrency.WaitIntervalRetentionDays), token).ConfigureAwait(false); }
                        catch (Exception waitExpiryEx) when (!(waitExpiryEx is OperationCanceledException)) { _Components.Logging.Warn(_Header + "mission wait expiry error: " + waitExpiryEx.Message); }

                        // Selection history keeps UsageSelection.DecisionRetentionDays on every provider; live and debt-bearing decisions stay.
                        try { await new CaptainSelectionRetentionService(_Components.Database).PruneAsync(DateTime.UtcNow, _Components.Settings.EffectiveUsageSelection.DecisionRetentionDays, token: token).ConfigureAwait(false); }
                        catch (Exception selectionExpiryEx) when (!(selectionExpiryEx is OperationCanceledException)) { _Components.Logging.Warn(_Header + "selection history expiry error: " + selectionExpiryEx.Message); }

                        await _Server.RequestHistory.PurgeExpiredRequestHistoryAsync(token).ConfigureAwait(false);

                        // Retention: conversations (archive/delete), finished jobs, finished import batches.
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
                case RemoteTunnelProtocol.A2ARequestMethod:
                case RemoteTunnelProtocol.A2ACancelMethod:
                    return await _Components.RemoteA2ARelay.HandleAsync(envelope, token).ConfigureAwait(false);
                case RemoteTunnelProtocol.ChatBotsMethod:
                    return new RemoteTunnelRequestResult { StatusCode = 200, Payload = await TeamsBotReader.ReadAsync(_Components.Database, token).ConfigureAwait(false) };
                case RemoteTunnelProtocol.A2APublishedMethod:
                    return new RemoteTunnelRequestResult
                    {
                        StatusCode = 200,
                        Payload = await new A2APublishedReader(_Components.Database, _Components.Settings, _Components.RemoteTunnel).ReadAsync(token).ConfigureAwait(false)
                    };
            }

            return new RemoteTunnelRequestResult
            {
                StatusCode = 404,
                ErrorCode = "unsupported_method",
                Message = "Tunnel method " + envelope.Method + " is not supported. Use generic dashboard relay methods instead."
            };
        }

        #endregion

        #region Private-Methods

        private async Task ProcessMergeQueueAsync(CancellationToken token)
        {
            try
            {
                await _Components.MergeQueue.ProcessQueueAsync(token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "merge queue processing error: " + ex.Message);
            }
        }

        #endregion
    }
}
