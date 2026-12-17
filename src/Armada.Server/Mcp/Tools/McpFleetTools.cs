namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using ArmadaConstants = Armada.Core.Constants;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Registers MCP tools for fleet CRUD operations.
    /// </summary>
    public static class McpFleetTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        /// <summary>
        /// Registers fleet MCP tools with the server.
        /// </summary>
        /// <param name="register">Delegate to register each tool.</param>
        /// <param name="database">Database driver for fleet data access.</param>
        public static void Register(RegisterToolDelegate register, DatabaseDriver database)
        {
            register(
                "get_fleet",
                "Get one fleet and its vessel count (VesselCount). Vessels are not embedded: page them with enumerate entityType vessels and fleetId.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        fleetId = new { type = "string", description = "Fleet ID (flt_ prefix)" }
                    },
                    required = new[] { "fleetId" }
                },
                async (args) =>
                {
                    FleetIdArgs request = JsonSerializer.Deserialize<FleetIdArgs>(args!.Value, _JsonOptions)!;
                    string fleetId = request.FleetId;
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    Fleet? fleet = await database.Fleets.ReadAsync(fleetId).ConfigureAwait(false);
                    if (fleet == null || !CallerCanAccess(fleet, caller)) return (object)McpToolError.NotFound("Fleet not found");
                    // Vessels are not embedded: count them in the caller's scope; page them with enumerate entityType vessels + fleetId.
                    EnumerationQuery countQuery = new EnumerationQuery { FleetId = fleetId, MaxResults = 1 };
                    EnumerationResult<Vessel> vesselPage = await EnumerationScope.EnumerateScopedAsync(caller, countQuery, q => database.Vessels.EnumerateAsync(q), (t, q) => database.Vessels.EnumerateAsync(t, q), (t, u, q) => database.Vessels.EnumerateAsync(t, u, q)).ConfigureAwait(false);
                    return (object)new FleetDetailResponse { Fleet = fleet, VesselCount = vesselPage.TotalRecords };
                });

            register(
                "create_fleet",
                "Create a new fleet (collection of repositories)",
                new
                {
                    type = "object",
                    properties = new
                    {
                        name = new { type = "string", description = "Fleet name" },
                        description = new { type = "string", description = "Fleet description" }
                    },
                    required = new[] { "name" }
                },
                async (args) =>
                {
                    FleetCreateArgs request = JsonSerializer.Deserialize<FleetCreateArgs>(args!.Value, _JsonOptions)!;
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    Fleet fleet = new Fleet();
                    // Attribute the fleet to the authenticated caller so it is scoped like the REST API.
                    // Unauthenticated local callers resolve to the default tenant/user, preserving prior behavior.
                    fleet.TenantId = String.IsNullOrEmpty(caller.TenantId) ? ArmadaConstants.DefaultTenantId : caller.TenantId;
                    fleet.UserId = caller.UserId;
                    fleet.Name = request.Name;
                    fleet.Description = request.Description ?? "";
                    await DuplicateEntityGuard.EnsureFleetNameAvailableAsync(database, fleet).ConfigureAwait(false);
                    fleet = await database.Fleets.CreateAsync(fleet).ConfigureAwait(false);
                    return (object)fleet;
                });

            register(
                "update_fleet",
                "Update an existing fleet",
                new
                {
                    type = "object",
                    properties = new
                    {
                        fleetId = new { type = "string", description = "Fleet ID (flt_ prefix)" },
                        name = new { type = "string", description = "New fleet name" },
                        description = new { type = "string", description = "New fleet description" },
                        defaultPipelineId = new { type = "string", description = "Default pipeline ID for dispatches to vessels in this fleet (ppl_ prefix)" }
                    },
                    required = new[] { "fleetId" }
                },
                async (args) =>
                {
                    FleetUpdateArgs request = JsonSerializer.Deserialize<FleetUpdateArgs>(args!.Value, _JsonOptions)!;
                    string fleetId = request.FleetId;
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    Fleet? fleet = await database.Fleets.ReadAsync(fleetId).ConfigureAwait(false);
                    if (fleet == null || !CallerCanAccess(fleet, caller)) return (object)McpToolError.NotFound("Fleet not found");
                    if (request.Name != null)
                        fleet.Name = request.Name;
                    if (request.Description != null)
                        fleet.Description = request.Description;
                    if (request.DefaultPipelineId != null)
                        fleet.DefaultPipelineId = request.DefaultPipelineId;
                    await DuplicateEntityGuard.EnsureFleetNameAvailableAsync(database, fleet).ConfigureAwait(false);
                    fleet = await database.Fleets.UpdateAsync(fleet).ConfigureAwait(false);
                    return (object)fleet;
                });

            register(
                "delete_fleet",
                "Delete a fleet by ID",
                new
                {
                    type = "object",
                    properties = new
                    {
                        fleetId = new { type = "string", description = "Fleet ID (flt_ prefix)" }
                    },
                    required = new[] { "fleetId" }
                },
                async (args) =>
                {
                    FleetIdArgs request = JsonSerializer.Deserialize<FleetIdArgs>(args!.Value, _JsonOptions)!;
                    string fleetId = request.FleetId;
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    Fleet? fleet = await database.Fleets.ReadAsync(fleetId).ConfigureAwait(false);
                    if (fleet == null || !CallerCanAccess(fleet, caller)) return (object)McpToolError.NotFound("Fleet not found");
                    await database.Fleets.DeleteAsync(fleetId).ConfigureAwait(false);
                    return (object)new { Status = "deleted", FleetId = fleetId };
                });

            register(
                "delete_fleets",
                "Permanently delete multiple fleets from the database by ID. Returns a summary of deleted and skipped entries. This cannot be undone.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        ids = new { type = "array", items = new { type = "string" }, description = "List of fleet IDs to delete (flt_ prefix; at most 1000)" }
                    },
                    required = new[] { "ids" }
                },
                async (args) =>
                {
                    DeleteMultipleArgs request = JsonSerializer.Deserialize<DeleteMultipleArgs>(args!.Value, _JsonOptions)!;
                    if (request.Ids == null || request.Ids.Count == 0)
                        return (object)McpToolError.InvalidArgument("ids is required and must not be empty");
                    CollectionLimits.RequireRequestItems(request.Ids, "ids");

                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    DeleteMultipleResult result = new DeleteMultipleResult();
                    foreach (string id in request.Ids)
                    {
                        if (String.IsNullOrEmpty(id))
                        {
                            result.Skipped.Add(new DeleteMultipleSkipped(id ?? "", "Empty ID"));
                            continue;
                        }
                        Fleet? fleet = await database.Fleets.ReadAsync(id).ConfigureAwait(false);
                        if (fleet == null || !CallerCanAccess(fleet, caller))
                        {
                            result.Skipped.Add(new DeleteMultipleSkipped(id, "Not found"));
                            continue;
                        }
                        await database.Fleets.DeleteAsync(id).ConfigureAwait(false);
                        result.Deleted++;
                    }
                    result.ResolveStatus();
                    return (object)result;
                });
        }

        /// <summary>
        /// Whether the authenticated caller may access the given fleet. Admins may access any fleet;
        /// everyone else is confined to their own tenant, so a fleet in another tenant is treated as absent.
        /// </summary>
        /// <param name="fleet">Fleet to check.</param>
        /// <param name="caller">Resolved caller context.</param>
        /// <returns>True when the caller may see or mutate the fleet.</returns>
        private static bool CallerCanAccess(Fleet fleet, AuthContext caller)
        {
            if (caller.IsAdmin) return true;
            return String.Equals(fleet.TenantId, caller.TenantId, StringComparison.Ordinal);
        }
    }
}
