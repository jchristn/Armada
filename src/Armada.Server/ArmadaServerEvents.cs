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
    /// Records Admiral events and broadcasts them, resolving the tenant an event belongs to. Split from ArmadaServer
    /// (R17-3.2).
    /// Thread safety: safe to call from any thread.
    /// </summary>
    internal sealed class ArmadaServerEvents
    {
        #region Private-Members

        private readonly string _Header = "[ArmadaServerEvents] ";
        private readonly ArmadaServer _Server;
        private readonly ArmadaServerComponents _Components;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal ArmadaServerEvents(ArmadaServer admiral)
        {
            _Server = admiral ?? throw new ArgumentNullException(nameof(admiral));
            _Components = admiral.Components;
        }

        #endregion

        #region Internal-Methods

        internal Task EmitEventAsync(string eventType, string message,
            string? entityType = null, string? entityId = null,
            string? captainId = null, string? missionId = null,
            string? vesselId = null, string? voyageId = null)
        {
            return EmitEventCoreAsync(eventType, message, entityType, entityId, captainId, missionId, vesselId, voyageId, null, null);
        }

        /// <summary>
        /// Record and broadcast <c>mission.status_changed</c> with the new and previous status as typed fields (event
        /// Payload JSON and WebSocket <c>status</c> / <c>previousStatus</c>), not only in the message text.
        /// </summary>
        internal Task EmitMissionStatusChangedAsync(Mission mission, MissionStatusEnum? previousStatus, string message)
        {
            MissionStatusChangedPayload payload = new MissionStatusChangedPayload();
            payload.Status = mission.Status;
            payload.PreviousStatus = previousStatus;
            return EmitEventCoreAsync("mission.status_changed", message, "mission", mission.Id, mission.CaptainId, mission.Id, mission.VesselId, mission.VoyageId, payload, null);
        }

        internal async Task EmitEventCoreAsync(string eventType, string message,
            string? entityType, string? entityId,
            string? captainId, string? missionId,
            string? vesselId, string? voyageId,
            MissionStatusChangedPayload? statusPayload,
            object? payload)
        {
            try
            {
                ArmadaEvent evt = new ArmadaEvent(eventType, message);
                evt.EntityType = entityType;
                evt.EntityId = entityId;
                evt.CaptainId = captainId;
                evt.MissionId = missionId;
                evt.VesselId = vesselId;
                evt.VoyageId = voyageId;
                if (statusPayload != null) evt.Payload = System.Text.Json.JsonSerializer.Serialize(statusPayload, ArmadaServer.JsonOptions);
                else if (payload != null) evt.Payload = System.Text.Json.JsonSerializer.Serialize(payload, payload.GetType(), ArmadaServer.JsonOptions);
                await _Components.Database.Events.CreateAsync(evt).ConfigureAwait(false);

                // Broadcast to the WebSocket clients of the entity's tenant
                if (_Components.WebSocketHub != null)
                {
                    string? tenantId = await ResolveEventTenantAsync(entityType, entityId, captainId, missionId, vesselId, voyageId).ConfigureAwait(false);
                    object data = statusPayload == null
                        ? (object)new
                        {
                            entityType = entityType,
                            entityId = entityId,
                            captainId = captainId,
                            missionId = missionId,
                            vesselId = vesselId,
                            voyageId = voyageId
                        }
                        : new
                        {
                            entityType = entityType,
                            entityId = entityId,
                            captainId = captainId,
                            missionId = missionId,
                            vesselId = vesselId,
                            voyageId = voyageId,
                            status = statusPayload.Status.ToString(),
                            previousStatus = statusPayload.PreviousStatus?.ToString()
                        };
                    _Components.WebSocketHub.BroadcastToTenant(tenantId, eventType, message, data);
                }

                await _Components.RemoteTunnel.PublishEventAsync(eventType, new
                {
                    message = message,
                    entityType = entityType,
                    entityId = entityId,
                    captainId = captainId,
                    missionId = missionId,
                    vesselId = vesselId,
                    voyageId = voyageId
                }).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "error emitting event: " + ex.ToString());
            }
        }

        internal async Task<string?> ResolveEventTenantAsync(string? entityType, string? entityId, string? captainId, string? missionId, string? vesselId, string? voyageId)
        {
            try
            {
                if (!String.IsNullOrEmpty(missionId))
                {
                    Mission? mission = await _Components.Database.Missions.ReadAsync(missionId).ConfigureAwait(false);
                    if (!String.IsNullOrEmpty(mission?.TenantId)) return mission!.TenantId;
                }

                if (!String.IsNullOrEmpty(voyageId))
                {
                    Voyage? voyage = await _Components.Database.Voyages.ReadAsync(voyageId).ConfigureAwait(false);
                    if (!String.IsNullOrEmpty(voyage?.TenantId)) return voyage!.TenantId;
                }

                if (!String.IsNullOrEmpty(vesselId))
                {
                    Vessel? vessel = await _Components.Database.Vessels.ReadAsync(vesselId).ConfigureAwait(false);
                    if (!String.IsNullOrEmpty(vessel?.TenantId)) return vessel!.TenantId;
                }

                if (!String.IsNullOrEmpty(captainId))
                {
                    Captain? captain = await _Components.Database.Captains.ReadAsync(captainId).ConfigureAwait(false);
                    if (!String.IsNullOrEmpty(captain?.TenantId)) return captain!.TenantId;
                }

                if (!String.IsNullOrEmpty(entityId))
                {
                    string type = (entityType ?? String.Empty).ToLowerInvariant();
                    if (type == "fleet")
                    {
                        Fleet? fleet = await _Components.Database.Fleets.ReadAsync(entityId).ConfigureAwait(false);
                        return fleet?.TenantId;
                    }

                    if (type == "dock")
                    {
                        Dock? dock = await _Components.Database.Docks.ReadAsync(entityId).ConfigureAwait(false);
                        return dock?.TenantId;
                    }

                    if (type == "signal")
                    {
                        Signal? signal = await _Components.Database.Signals.ReadAsync(entityId).ConfigureAwait(false);
                        return signal?.TenantId;
                    }

                    if (type == "merge-entry" || type == "merge_entry" || type == "mergeentry")
                    {
                        MergeEntry? entry = await _Components.Database.MergeEntries.ReadAsync(entityId).ConfigureAwait(false);
                        return entry?.TenantId;
                    }

                    if (type == "planning-session")
                    {
                        PlanningSession? session = await _Components.Database.PlanningSessions.ReadAsync(entityId).ConfigureAwait(false);
                        return session?.TenantId;
                    }
                }
            }
            catch (Exception ex)
            {
                _Components.Logging.Debug(_Header + "event tenant resolution failed: " + ex.Message);
            }

            return null;
        }

        internal async Task NotifyRuntimeLoginAsync(RuntimeLogin login, string message)
        {
            // The verification service has already recorded the typed event (runtime_login.signed_out or .expiring) with
            // the login's tenant and user; this only pushes a sign-out to devices and broadcasts the event to live clients.
            // The service calls this with a sign-out only when the login is SignedOut or Expired, and with an expiry
            // warning only while it is SignedIn (N-1).
            string eventType = RuntimeLoginVerificationService.NotificationEventType(login);
            if (eventType == RuntimeLoginVerificationService.SignedOutEventType) _Components.PushNotifications?.OnRuntimeLoginSignedOut(login);
            try
            {
                _Components.WebSocketHub?.BroadcastToTenant(login.TenantId, eventType, message, new { entityType = "runtime_login", entityId = login.Id });
                await _Components.RemoteTunnel.PublishEventAsync(eventType, new { message = message, entityType = "runtime_login", entityId = login.Id }).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "error broadcasting " + eventType + " for " + login.Id + ": " + ex.Message);
            }
        }

        #endregion
    }
}
