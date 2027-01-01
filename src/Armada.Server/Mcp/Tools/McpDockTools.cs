namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Registers MCP tools for dock operations (get, delete, purge).
    /// </summary>
    public static class McpDockTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        /// <summary>
        /// Registers dock MCP tools with the server.
        /// </summary>
        /// <param name="register">Delegate to register each tool.</param>
        /// <param name="database">Database driver for dock data access.</param>
        /// <param name="dockService">Optional dock service for worktree operations.</param>
        /// <param name="emitEvent">Event sink used by the REST delete route. Null leaves the tool without an audit record.</param>
        public static void Register(
            RegisterToolDelegate register,
            DatabaseDriver database,
            IDockService? dockService = null,
            Func<string, string, string?, string?, string?, string?, string?, string?, Task>? emitEvent = null)
        {
            register(
                "get_dock",
                "Get a dock (git worktree) by ID.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        dockId = new { type = "string", description = "Dock ID (dck_ prefix)" }
                    },
                    required = new[] { "dockId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    DockIdArgs request = JsonSerializer.Deserialize<DockIdArgs>(args!.Value, _JsonOptions)!;
                    Dock? dock = await McpCallerScope.ReadDockAsync(database, caller, request.DockId).ConfigureAwait(false);
                    if (dock == null) return (object)McpToolError.NotFound("Dock not found");
                    return (object)dock;
                });

            register(
                "delete_dock",
                "Delete a dock and clean up its git worktree. Blocked if the dock is actively in use by a captain.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        dockId = new { type = "string", description = "Dock ID (dck_ prefix)" }
                    },
                    required = new[] { "dockId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    if (dockService == null) return (object)McpToolError.Unavailable("Dock service not available");
                    DockIdArgs request = JsonSerializer.Deserialize<DockIdArgs>(args!.Value, _JsonOptions)!;
                    Dock? dock = await McpCallerScope.ReadDockAsync(database, caller, request.DockId).ConfigureAwait(false);
                    if (dock == null) return (object)McpToolError.NotFound("Dock not found");

                    bool deleted = await dockService.DeleteAsync(request.DockId).ConfigureAwait(false);
                    if (!deleted) return (object)McpToolError.Conflict("Cannot delete dock while it is actively in use by a captain");
                    if (emitEvent != null)
                    {
                        await emitEvent("dock.deleted", "Dock " + request.DockId + " deleted",
                            "dock", request.DockId, null, null, null, null).ConfigureAwait(false);
                    }
                    return (object)new { Status = "deleted", DockId = request.DockId };
                });

            register(
                "purge_dock",
                "Force purge a dock and its git worktree, even if a mission references it. This cannot be undone.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        dockId = new { type = "string", description = "Dock ID (dck_ prefix)" }
                    },
                    required = new[] { "dockId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    if (dockService == null) return (object)McpToolError.Unavailable("Dock service not available");
                    DockIdArgs request = JsonSerializer.Deserialize<DockIdArgs>(args!.Value, _JsonOptions)!;
                    Dock? dock = await McpCallerScope.ReadDockAsync(database, caller, request.DockId).ConfigureAwait(false);
                    if (dock == null) return (object)McpToolError.NotFound("Dock not found");

                    await dockService.PurgeAsync(request.DockId).ConfigureAwait(false);
                    return (object)new { Status = "purged", DockId = request.DockId };
                });

            register(
                "repair_dock",
                "Repair a dock's git worktree to fix a corrupted or relocated registration. Non-destructive: no work is removed.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        dockId = new { type = "string", description = "Dock ID (dck_ prefix)" }
                    },
                    required = new[] { "dockId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    if (dockService == null) return (object)McpToolError.Unavailable("Dock service not available");
                    DockIdArgs request = JsonSerializer.Deserialize<DockIdArgs>(args!.Value, _JsonOptions)!;
                    Dock? dock = await McpCallerScope.ReadDockAsync(database, caller, request.DockId).ConfigureAwait(false);
                    if (dock == null) return (object)McpToolError.NotFound("Dock not found");

                    await dockService.RepairAsync(request.DockId).ConfigureAwait(false);
                    return (object)new { Status = "repaired", DockId = request.DockId };
                });

            register(
                "unstick_dock",
                "Unstick a wedged dock: release any captain still holding it back to Idle and reclaim its worktree so it stops pinning capacity. Committed branch history is preserved. Status is unstuck, or reclaiming while the worktree is not confirmed removed; Armada then keeps trying.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        dockId = new { type = "string", description = "Dock ID (dck_ prefix)" }
                    },
                    required = new[] { "dockId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    if (dockService == null) return (object)McpToolError.Unavailable("Dock service not available");
                    DockIdArgs request = JsonSerializer.Deserialize<DockIdArgs>(args!.Value, _JsonOptions)!;
                    Dock? dock = await McpCallerScope.ReadDockAsync(database, caller, request.DockId).ConfigureAwait(false);
                    if (dock == null) return (object)McpToolError.NotFound("Dock not found");

                    DockRemovalResult removal = await dockService.UnstickAsync(request.DockId).ConfigureAwait(false);
                    return (object)new { Status = removal.Outcome == DockRemovalOutcomeEnum.Removed ? "unstuck" : "reclaiming", DockId = request.DockId };
                });

            register(
                "delete_docks",
                "Permanently delete multiple docks and their git worktrees from the database by ID. Returns a summary of deleted and skipped entries. This cannot be undone.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        ids = new { type = "array", items = new { type = "string" }, description = "List of dock IDs to delete (dck_ prefix; at most 1000)" }
                    },
                    required = new[] { "ids" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    if (dockService == null) return (object)McpToolError.Unavailable("Dock service not available");
                    DeleteMultipleArgs request = JsonSerializer.Deserialize<DeleteMultipleArgs>(args!.Value, _JsonOptions)!;
                    if (request.Ids == null || request.Ids.Count == 0)
                        return (object)McpToolError.InvalidArgument("ids is required and must not be empty");
                    CollectionLimits.RequireRequestItems(request.Ids, "ids");

                    DeleteMultipleResult result = new DeleteMultipleResult();
                    foreach (string id in request.Ids)
                    {
                        if (String.IsNullOrEmpty(id))
                        {
                            result.Skipped.Add(new DeleteMultipleSkipped(id ?? "", "Empty ID"));
                            continue;
                        }
                        Dock? dock = await McpCallerScope.ReadDockAsync(database, caller, id).ConfigureAwait(false);
                        if (dock == null)
                        {
                            result.Skipped.Add(new DeleteMultipleSkipped(id, "Not found"));
                            continue;
                        }
                        try { await dockService.PurgeAsync(id).ConfigureAwait(false); }
                        catch (DockReleasePendingException ex)
                        {
                            result.Skipped.Add(new DeleteMultipleSkipped(id, ex.Message));
                            continue;
                        }
                        result.Deleted++;
                    }
                    result.ResolveStatus();
                    return (object)result;
                });
        }
    }
}
