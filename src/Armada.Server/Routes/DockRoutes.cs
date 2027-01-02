namespace Armada.Server.Routes
{
    using System.Diagnostics;
    using System.Text.Json;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;
    using Armada.Server;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.Responses;

    /// <summary>
    /// REST API routes for dock management.
    /// </summary>
    public class DockRoutes
    {
        private readonly DatabaseDriver _database;
        private readonly IDockService _dockService;
        private readonly Func<string, string, string?, string?, string?, string?, string?, string?, Task> _emitEvent;
        private readonly JsonSerializerOptions _jsonOptions;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="dockService">Dock management service.</param>
        /// <param name="emitEvent">Event broadcast callback.</param>
        /// <param name="jsonOptions">JSON serializer options.</param>
        public DockRoutes(
            DatabaseDriver database,
            IDockService dockService,
            Func<string, string, string?, string?, string?, string?, string?, string?, Task> emitEvent,
            JsonSerializerOptions jsonOptions)
        {
            _database = database;
            _dockService = dockService;
            _emitEvent = emitEvent;
            _jsonOptions = jsonOptions;
        }

        /// <summary>
        /// Register routes with the application.
        /// </summary>
        /// <param name="app">Webserver.</param>
        /// <param name="authenticate">Authentication middleware.</param>
        /// <param name="authz">Authorization service.</param>
        public void Register(
            Webserver app,
            Func<WatsonWebserver.Core.HttpContextBase, Task<AuthContext>> authenticate,
            IAuthorizationService authz)
        {
            // Docks
            app.Get("/api/v1/docks", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                EnumerationQuery query = new EnumerationQuery();
                query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                Stopwatch sw = Stopwatch.StartNew();
                EnumerationResult<Dock> result = await Armada.Core.Models.EnumerationScope.EnumerateScopedAsync(ctx, query, q => _database.Docks.EnumerateAsync(q), (t, q) => _database.Docks.EnumerateAsync(t, q), (t, u, q) => _database.Docks.EnumerateAsync(t, u, q)).ConfigureAwait(false);
                result.TotalMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2);
                return result;
            },
            api => api
                .WithTag("Docks")
                .WithSummary("List docks")
                .WithDescription("Returns all docks (git worktrees) with optional filtering by vesselId.")
                .WithParameter(OpenApiParameterMetadata.Query("vesselId", "Filter by vessel ID", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Dock>>("Paginated dock list")));

            app.Post<EnumerationQuery>("/api/v1/docks/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string requestBody = req.Http.Request.DataAsString;
                EnumerationQuery query = String.IsNullOrWhiteSpace(requestBody)
                    ? new EnumerationQuery()
                    : JsonSerializer.Deserialize<EnumerationQuery>(requestBody, _jsonOptions) ?? new EnumerationQuery();
                query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                Stopwatch sw = Stopwatch.StartNew();
                EnumerationResult<Dock> result = await Armada.Core.Models.EnumerationScope.EnumerateScopedAsync(ctx, query, q => _database.Docks.EnumerateAsync(q), (t, q) => _database.Docks.EnumerateAsync(t, q), (t, u, q) => _database.Docks.EnumerateAsync(t, u, q)).ConfigureAwait(false);
                result.TotalMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2);
                return result;
            },
            api => api
                .WithTag("Docks")
                .WithSummary("Enumerate docks")
                .WithDescription("Paginated enumeration of docks with optional filtering and sorting.")
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Enumeration query", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Dock>>("One page")));

            app.Get("/api/v1/docks/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Dock? dock = ctx.IsAdmin
                    ? await _database.Docks.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Docks.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Docks.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (dock == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Dock not found" }; }
                return (object)dock;
            },
            api => api
                .WithTag("Docks")
                .WithSummary("Get a dock")
                .WithDescription("Returns a single dock by ID.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Dock ID (dck_ prefix)"))
                .WithResponse(200, OpenApiJson.For<Dock>("Dock details"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Delete("/api/v1/docks/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Dock? dock = ctx.IsAdmin
                    ? await _database.Docks.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Docks.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Docks.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (dock == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Dock not found" }; }

                bool deleted;
                try { deleted = await _dockService.DeleteAsync(id).ConfigureAwait(false); }
                catch (DockReleasePendingException ex) { return RouteErrorMapper.ToResponse(req, ex, 409); }
                if (!deleted)
                {
                    req.Http.Response.StatusCode = 409;
                    return (object)new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = "Cannot delete dock while it is actively in use by a captain" };
                }

                await _emitEvent("dock.deleted", "Dock " + id + " deleted",
                    "dock", id, null, null, null, null).ConfigureAwait(false);

                req.Http.Response.StatusCode = 204;
                return null;
            },
            api => api
                .WithTag("Docks")
                .WithSummary("Delete a dock")
                .WithDescription("Deletes a dock and cleans up its git worktree. Blocked if the dock is actively in use by a captain.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Dock ID (dck_ prefix)"))
                .WithResponse(204, OpenApiResponseMetadata.NoContent())
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Dock is actively in use, or its worktree is not confirmed removed")));

            app.Delete("/api/v1/docks/{id}/purge", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Dock? dock = ctx.IsAdmin
                    ? await _database.Docks.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Docks.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Docks.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (dock == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Dock not found" }; }

                try { await _dockService.PurgeAsync(id).ConfigureAwait(false); }
                catch (DockReleasePendingException ex) { return RouteErrorMapper.ToResponse(req, ex, 409); }

                await _emitEvent("dock.purged", "Dock " + id + " force purged",
                    "dock", id, null, null, null, null).ConfigureAwait(false);

                return (object)new DockOperationResult { Status = "purged", DockId = id };
            },
            api => api
                .WithTag("Docks")
                .WithSummary("Force purge a dock")
                .WithDescription("Force purges a dock and its git worktree, even if a mission references it. This cannot be undone.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Dock ID (dck_ prefix)"))
                .WithResponse(200, OpenApiJson.For<DockOperationResult>("Purged dock"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The worktree is not confirmed removed; the dock stays in state Reclaiming")));

            app.Post("/api/v1/docks/{id}/repair", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Dock? dock = ctx.IsAdmin
                    ? await _database.Docks.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Docks.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Docks.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (dock == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Dock not found" }; }

                await _dockService.RepairAsync(id).ConfigureAwait(false);
                await _emitEvent("dock.repaired", "Dock " + id + " worktree repaired",
                    "dock", id, null, null, null, null).ConfigureAwait(false);
                return (object)new DockOperationResult { Status = "repaired", DockId = id };
            },
            api => api
                .WithTag("Docks")
                .WithSummary("Repair a dock worktree")
                .WithDescription("Runs git worktree repair on the dock's worktree to fix a corrupted or relocated registration. Non-destructive: no work is removed.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Dock ID (dck_ prefix)"))
                .WithResponse(200, OpenApiJson.For<DockOperationResult>("Repaired dock"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/docks/{id}/unstick", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Dock? dock = ctx.IsAdmin
                    ? await _database.Docks.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Docks.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Docks.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (dock == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Dock not found" }; }

                DockRemovalResult removal = await _dockService.UnstickAsync(id).ConfigureAwait(false);
                bool removed = removal.Outcome == DockRemovalOutcomeEnum.Removed;
                await _emitEvent("dock.unstuck", "Dock " + id + " unstuck (held captain released, " + (removed ? "worktree reclaimed)"
                        : "but its worktree is not confirmed removed and its release is pending: " + removal.Message + ")"),
                    "dock", id, null, null, null, null).ConfigureAwait(false);
                return (object)new DockOperationResult { Status = removed ? "unstuck" : "reclaiming", DockId = id };
            },
            api => api
                .WithTag("Docks")
                .WithSummary("Unstick a wedged dock")
                .WithDescription("Releases any captain still holding the dock back to Idle and reclaims its worktree so it stops pinning capacity. Committed branch history is preserved. Status is unstuck, or reclaiming while the worktree is not confirmed removed; Armada then keeps trying.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Dock ID (dck_ prefix)"))
                .WithResponse(200, OpenApiJson.For<DockOperationResult>("Unstuck dock, or a dock whose release is pending"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post<DeleteMultipleRequest>("/api/v1/docks/delete/multiple", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                DeleteMultipleRequest? body = JsonSerializer.Deserialize<DeleteMultipleRequest>(req.Http.Request.DataAsString, _jsonOptions);
                if (body == null || body.Ids == null || body.Ids.Count == 0)
                    { req.Http.Response.StatusCode = 400; return (object)new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Ids is required and must not be empty" }; }
                CollectionLimits.RequireRequestItems(body.Ids, "Ids");

                DeleteMultipleResult result = new DeleteMultipleResult();
                foreach (string id in body.Ids)
                {
                    if (String.IsNullOrEmpty(id))
                    {
                        result.Skipped.Add(new DeleteMultipleSkipped(id ?? "", "Empty ID"));
                        continue;
                    }
                    Dock? dock = ctx.IsAdmin
                        ? await _database.Docks.ReadAsync(id).ConfigureAwait(false)
                        : ctx.IsTenantAdmin
                            ? await _database.Docks.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                            : await _database.Docks.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                    if (dock == null)
                    {
                        result.Skipped.Add(new DeleteMultipleSkipped(id, "Not found"));
                        continue;
                    }
                    try { await _dockService.PurgeAsync(id).ConfigureAwait(false); }
                    catch (DockReleasePendingException ex)
                    {
                        result.Skipped.Add(new DeleteMultipleSkipped(id, ex.Message));
                        continue;
                    }
                    result.Deleted++;
                }

                await _emitEvent("dock.batch_deleted", "Batch deleted " + result.Deleted + " docks",
                    "dock", null, null, null, null, null).ConfigureAwait(false);

                result.ResolveStatus();
                return (object)result;
            },
            api => api
                .WithTag("Docks")
                .WithSummary("Batch delete multiple docks")
                .WithDescription("Permanently deletes multiple docks and their git worktrees from the database by ID (at most 1000 Ids; more is 400 CollectionLimitExceeded). Returns a summary of deleted and skipped entries. This cannot be undone.")
                .WithRequestBody(OpenApiJson.BodyFor<DeleteMultipleRequest>("List of dock IDs to delete"))
                .WithResponse(200, OpenApiJson.For<DeleteMultipleResult>("Delete result summary"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest()));
        }
    }
}
