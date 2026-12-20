namespace Armada.Server.Routes
{
    using System.Diagnostics;
    using System.Text.Json;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;
    using Armada.Server;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.Responses;

    /// <summary>
    /// REST API routes for merge queue management.
    /// </summary>
    public class MergeQueueRoutes
    {
        private readonly DatabaseDriver _database;
        private readonly IMergeQueueService _mergeQueue;
        private readonly Func<string, string, string?, string?, string?, string?, string?, string?, Task> _emitEvent;
        private readonly JsonSerializerOptions _jsonOptions;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="mergeQueue">Merge queue service.</param>
        /// <param name="emitEvent">Event broadcast callback.</param>
        /// <param name="jsonOptions">JSON serializer options.</param>
        public MergeQueueRoutes(
            DatabaseDriver database,
            IMergeQueueService mergeQueue,
            Func<string, string, string?, string?, string?, string?, string?, string?, Task> emitEvent,
            JsonSerializerOptions jsonOptions)
        {
            _database = database;
            _mergeQueue = mergeQueue;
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
            // Merge Queue
            app.Get("/api/v1/merge-queue", async (ApiRequest req) =>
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
                EnumerationResult<MergeEntry> result = await Armada.Core.Models.EnumerationScope.EnumerateScopedAsync(ctx, query, q => _database.MergeEntries.EnumerateAsync(q), (t, q) => _database.MergeEntries.EnumerateAsync(t, q), (t, u, q) => _database.MergeEntries.EnumerateAsync(t, u, q)).ConfigureAwait(false);
                result.TotalMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2);
                return result;
            },
            api => api
                .WithTag("MergeQueue")
                .WithSummary("List merge queue entries")
                .WithDescription("Returns all entries in the merge queue, with optional status filter via query parameter.")
                .WithResponse(200, OpenApiJson.For<EnumerationResult<MergeEntry>>("Paginated merge queue list")));

            app.Post<EnumerationQuery>("/api/v1/merge-queue/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                EnumerationQuery query = JsonSerializer.Deserialize<EnumerationQuery>(req.Http.Request.DataAsString, _jsonOptions) ?? new EnumerationQuery();
                query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                Stopwatch sw = Stopwatch.StartNew();
                EnumerationResult<MergeEntry> result = await Armada.Core.Models.EnumerationScope.EnumerateScopedAsync(ctx, query, q => _database.MergeEntries.EnumerateAsync(q), (t, q) => _database.MergeEntries.EnumerateAsync(t, q), (t, u, q) => _database.MergeEntries.EnumerateAsync(t, u, q)).ConfigureAwait(false);
                result.TotalMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2);
                return result;
            },
            api => api
                .WithTag("MergeQueue")
                .WithSummary("Enumerate merge queue entries")
                .WithDescription("Paginated enumeration of merge queue entries with optional filtering and sorting.")
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Enumeration query", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<MergeEntry>>("One page")));

            app.Post<MergeEntry>("/api/v1/merge-queue", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                MergeEntry entry = JsonSerializer.Deserialize<MergeEntry>(req.Http.Request.DataAsString, _jsonOptions)
                    ?? throw new InvalidOperationException("Request body could not be deserialized as MergeEntry.");
                entry.TenantId = ctx.TenantId;
                entry.UserId = ctx.UserId;
                if (_mergeQueue is MergeQueueService queueImpl)
                {
                    // A hosted Admiral (2.0.0) ignores a test command sent with the entry by anyone but a global admin.
                    queueImpl.Policy.ScrubMergeEntry(entry, ctx);
                    await HostCommandRule.RequireMergeTestAsync(_database, ctx, entry, queueImpl.Policy.IsHosted).ConfigureAwait(false);
                    string? landed = await queueImpl.GetAlreadyLandedReasonAsync(entry).ConfigureAwait(false)
                        ?? await queueImpl.GetLeftOutWorkReasonAsync(entry).ConfigureAwait(false);
                    if (landed != null)
                    {
                        req.Http.Response.StatusCode = 409;
                        return new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = "Not enqueued: " + landed };
                    }
                }
                else await HostCommandRule.RequireMergeTestAsync(_database, ctx, entry, false).ConfigureAwait(false);
                entry = await _mergeQueue.EnqueueAsync(entry).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return entry;
            },
            api => api
                .WithTag("MergeQueue")
                .WithSummary("Enqueue a branch for merge")
                .WithDescription("Adds a branch to the merge queue for testing and merging into the target branch. A TestCommand is a stored command, run when the entry is tested." + HostCommandRule.StoreNote)
                .WithRequestBody(OpenApiJson.BodyFor<MergeEntry>("Merge entry", true))
                .WithResponse(201, OpenApiJson.For<MergeEntry>("Enqueued entry"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly, ElevationRequired, AccountHeld or AdmiralHostAdminOnly"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The mission already landed, or the branch is already contained in the target branch")));

            app.Get("/api/v1/merge-queue/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                MergeEntry? entry = ctx.IsAdmin
                    ? await _mergeQueue.GetAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _mergeQueue.GetAsync(id, ctx.TenantId).ConfigureAwait(false)
                        : await _database.MergeEntries.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (entry == null)
                {
                    req.Http.Response.StatusCode = 404;
                    return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Merge entry not found" };
                }
                return (object)entry;
            },
            api => api
                .WithTag("MergeQueue")
                .WithSummary("Get a merge queue entry")
                .WithDescription("Returns a single merge queue entry by ID.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Merge entry ID (mrg_ prefix)"))
                .WithResponse(200, OpenApiJson.For<MergeEntry>("Merge entry details"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Delete("/api/v1/merge-queue/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                MergeEntry? existing = ctx.IsAdmin
                    ? await _mergeQueue.GetAsync(id).ConfigureAwait(false)
                    : await _mergeQueue.GetAsync(id, ctx.TenantId).ConfigureAwait(false);
                if (existing == null)
                {
                    req.Http.Response.StatusCode = 404;
                    return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Merge entry not found" };
                }

                bool deleted = ctx.IsAdmin
                    ? await _mergeQueue.DeleteAsync(id).ConfigureAwait(false)
                    : await _mergeQueue.DeleteAsync(id, ctx.TenantId).ConfigureAwait(false);
                if (!deleted)
                {
                    // Fall back to cancel if not in a terminal state
                    await _mergeQueue.CancelAsync(id, ctx.IsAdmin ? null : ctx.TenantId).ConfigureAwait(false);
                }
                req.Http.Response.StatusCode = 204;
                return null;
            },
            api => api
                .WithTag("MergeQueue")
                .WithSummary("Delete or cancel a merge queue entry")
                .WithDescription("Permanently deletes a terminal merge entry (Cancelled, Landed, Failed) or cancels an active one.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Merge entry ID (mrg_ prefix)"))
                .WithResponse(204, OpenApiResponseMetadata.NoContent())
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/merge-queue/{id}/process", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                MergeEntry? entry = ctx.IsAdmin
                    ? await _mergeQueue.ProcessSingleAsync(id).ConfigureAwait(false)
                    : await _mergeQueue.ProcessSingleAsync(id, ctx.TenantId).ConfigureAwait(false);
                if (entry == null)
                {
                    req.Http.Response.StatusCode = 404;
                    return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Merge entry not found or not in Queued status" };
                }
                return (object)entry;
            },
            api => api
                .WithTag("MergeQueue")
                .WithSummary("Process a single merge queue entry")
                .WithDescription("Processes a single merge queue entry by ID: creates integration branch, runs tests, and lands if passing.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Merge entry ID (mrg_ prefix)"))
                .WithResponse(200, OpenApiJson.For<MergeEntry>("Processed merge entry"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/merge-queue/process", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                await _mergeQueue.ProcessQueueAsync(ctx.IsAdmin ? null : ctx.TenantId).ConfigureAwait(false);
                return new OperationStatus { Status = "processed" };
            },
            api => api
                .WithTag("MergeQueue")
                .WithSummary("Process the merge queue")
                .WithDescription("Triggers processing of every queued entry of the caller's tenant (of every tenant for a global admin): creates integration branches, runs tests, and lands passing batches.")
                .WithResponse(200, OpenApiJson.For<OperationStatus>("The queue was processed")));

            app.Delete("/api/v1/merge-queue/{id}/purge", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                MergeEntry? entry = ctx.IsAdmin
                    ? await _mergeQueue.GetAsync(id).ConfigureAwait(false)
                    : await _mergeQueue.GetAsync(id, ctx.TenantId).ConfigureAwait(false);
                if (entry == null)
                {
                    req.Http.Response.StatusCode = 404;
                    return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Merge entry not found" };
                }

                bool deleted = ctx.IsAdmin
                    ? await _mergeQueue.DeleteAsync(id).ConfigureAwait(false)
                    : await _mergeQueue.DeleteAsync(id, ctx.TenantId).ConfigureAwait(false);
                if (!deleted)
                {
                    req.Http.Response.StatusCode = 409;
                    return (object)new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = "Cannot purge merge entry in non-terminal status " + entry.Status + ". Only Landed, Failed, or Cancelled entries can be purged." };
                }

                await _emitEvent("merge.purged", "Merge entry " + id + " purged",
                    "merge_entry", id, null, null, null, null).ConfigureAwait(false);

                return (object)new MergeEntryPurgeResult { Status = "purged", EntryId = id };
            },
            api => api
                .WithTag("MergeQueue")
                .WithSummary("Purge a single merge queue entry")
                .WithDescription("Permanently deletes a terminal merge queue entry from the database. Only entries in Landed, Failed, or Cancelled status can be purged. This cannot be undone.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Merge entry ID (mrg_ prefix)"))
                .WithResponse(200, OpenApiJson.For<MergeEntryPurgeResult>("Purged merge entry"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Entry is not in a terminal state")));

            app.Post<PurgeMergeEntriesRequest>("/api/v1/merge-queue/purge", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                PurgeMergeEntriesRequest? body = JsonSerializer.Deserialize<PurgeMergeEntriesRequest>(req.Http.Request.DataAsString, _jsonOptions);
                if (body == null || body.EntryIds == null || body.EntryIds.Count == 0)
                    { req.Http.Response.StatusCode = 400; return (object)new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "EntryIds is required and must not be empty" }; }

                MergeQueuePurgeResult result = await _mergeQueue.DeleteMultipleAsync(body.EntryIds, ctx.IsAdmin ? null : ctx.TenantId).ConfigureAwait(false);

                await _emitEvent("merge.batch_purged", "Batch purged " + result.EntriesPurged + " merge entries",
                    "merge_entry", null, null, null, null, null).ConfigureAwait(false);

                return (object)result;
            },
            api => api
                .WithTag("MergeQueue")
                .WithSummary("Batch purge merge queue entries")
                .WithDescription("Permanently deletes multiple terminal merge queue entries from the database by ID (at most 1000 ids; more is a 400 CollectionLimitExceeded). Returns a summary of purged and skipped entries. This cannot be undone.")
                .WithRequestBody(OpenApiJson.BodyFor<PurgeMergeEntriesRequest>("List of merge entry IDs to purge"))
                .WithResponse(200, OpenApiJson.For<MergeQueuePurgeResult>("Purge result summary"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest()));
        }
    }
}
