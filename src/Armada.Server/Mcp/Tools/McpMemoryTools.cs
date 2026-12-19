namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Registers MCP tools for durable agent memory: search (consolidate against existing), get, create/upsert
    /// (idempotent by key), update, and delete. All tools are scoped to the authenticated caller. Beside the tenant memories of
    /// 1.x they read and write employee, team and organization notes (AG-5.1) through <see cref="EmployeeMemoryService"/>.
    /// </summary>
    public static class McpMemoryTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        /// <summary>
        /// Registers memory MCP tools with the server.
        /// </summary>
        /// <param name="register">Delegate to register each tool.</param>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="settings">Memory settings, or null for the defaults.</param>
        public static void Register(RegisterToolDelegate register, DatabaseDriver database, LoggingModule logging, MemorySettings? settings = null)
        {
            MemoryService service = new MemoryService(database, logging);
            EmployeeMemoryService notes = new EmployeeMemoryService(database, settings ?? new MemorySettings(), logging);

            register(
                "search_memory",
                "Search durable memories (episodic/semantic/procedural). Use this BEFORE writing to find existing memories to consolidate against. Returns matches ordered by salience, newest first. A run searches the tenant memories it may read and every note its employee reads: its own, its team's and its organization's.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        search = new { type = "string", description = "Case-insensitive substring across key, summary, content, topic, and tags" },
                        type = new { type = "string", description = "Filter by memory type: Episodic, Semantic, or Procedural" },
                        topic = new { type = "string", description = "Filter by exact topic/grouping" },
                        vesselId = new { type = "string", description = "Filter by associated or originating vessel id (vsl_ prefix)" },
                        memoryScope = new { type = "string", description = "Filter by scope: Tenant, Employee, Team, or Organization" },
                        employee = new { type = "string", description = "For a person: the employee (id or name) whose notes, and what it reads, to search. Ignored for a run" },
                        pinned = new { type = "boolean", description = "Only pinned (true) or unpinned (false) notes" },
                        maxResults = McpPagingSchema.MaxResults(),
                        skip = McpPagingSchema.Skip,
                        continuationToken = McpPagingSchema.ContinuationToken
                    }
                },
                async (args) =>
                {
                    MemorySearchArgs request = args.HasValue ? JsonSerializer.Deserialize<MemorySearchArgs>(args.Value, _JsonOptions)! : new MemorySearchArgs();
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();

                    EnumerationQuery query = new EnumerationQuery();
                    request.ApplyTo(query);
                    if (!String.IsNullOrWhiteSpace(request.VesselId)) query.VesselId = request.VesselId;

                    MemoryEnumerateRequest filter = MemoryEnumerateRequest.FromQuery(query);
                    if (!String.IsNullOrWhiteSpace(request.Search)) filter.Search = request.Search.Trim();
                    filter.Type = ParseType(request.Type);
                    if (!String.IsNullOrWhiteSpace(request.Topic)) filter.Topic = request.Topic.Trim();
                    filter.MemoryScope = ParseMemoryScope(request.MemoryScope);
                    filter.Pinned = request.Pinned;
                    filter.ApplyDefaultSort(false);
                    string? employeeId = null;
                    if (!String.IsNullOrWhiteSpace(request.Employee) && String.IsNullOrEmpty(caller.EmployeeId))
                    {
                        Employee? named = await EmployeeScopeLookup.ReadAsync(database, caller.TenantId, request.Employee, caller.UserId).ConfigureAwait(false);
                        if (named == null) return (object)McpToolError.NotFound("Employee not found");
                        employeeId = named.Id;
                    }

                    try
                    {
                        return (object)await notes.SearchAsync(caller, filter, employeeId).ConfigureAwait(false);
                    }
                    catch (KeyNotFoundException ex)
                    {
                        return (object)McpToolError.NotFound(ex.Message);
                    }
                });

            register(
                "get_memory",
                "Read a single memory by id, including its full content.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        memoryId = new { type = "string", description = "Memory id (mem_ prefix)" }
                    },
                    required = new[] { "memoryId" }
                },
                async (args) =>
                {
                    MemoryIdArgs request = JsonSerializer.Deserialize<MemoryIdArgs>(args!.Value, _JsonOptions)!;
                    if (String.IsNullOrWhiteSpace(request.MemoryId)) return (object)McpToolError.InvalidArgument("memoryId is required");
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    Memory? memory = await notes.ReadAsync(caller, request.MemoryId).ConfigureAwait(false);
                    if (memory == null) return (object)McpToolError.NotFound("Memory not found");
                    return (object)memory;
                });

            register(
                "create_memory",
                "Create a durable memory, or update it in place when a memory with the same key already exists (idempotent consolidation). Classify the content as Episodic (what happened/when), Semantic (a standalone fact), or Procedural (how to do something). Working memory is never stored. memoryScope Employee writes your own note; Team (a manager only) a note everyone below you reads; Organization (the root executive only) a note your whole organization reads. Pinned notes are in every prompt of the employees that read them, so pin only what each run needs.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        type = new { type = "string", description = "Episodic, Semantic, or Procedural (default Semantic)" },
                        topic = new { type = "string", description = "Grouping within the type, e.g. 'code-style'" },
                        key = new { type = "string", description = "Stable idempotency key/slug; re-using it updates the existing memory in place" },
                        summary = new { type = "string", description = "One-line recall hook" },
                        content = new { type = "string", description = "The memory itself, written to stand on its own" },
                        salience = new { type = "number", description = "Importance 0.0-1.0 (default 0.5)" },
                        tags = new { type = "array", items = new { type = "string" }, description = "Tags for retrieval/consolidation" },
                        sourceKind = new { type = "string", description = "Voyage, Mission, Vessel, Conversation, Manual, or Other" },
                        sourceVoyageId = new { type = "string", description = "Originating voyage id (vyg_ prefix)" },
                        sourceMissionId = new { type = "string", description = "Originating mission id (msn_ prefix)" },
                        sourceVesselId = new { type = "string", description = "Originating vessel id (vsl_ prefix)" },
                        sourceDetail = new { type = "string", description = "Free-text note on where this came from" },
                        vesselId = new { type = "string", description = "Vessel this memory is about (vsl_ prefix)" },
                        scope = new { type = "string", description = "TenantWide or UserSpecific (admins only for TenantWide); tenant memories only" },
                        memoryScope = new { type = "string", description = "Tenant (default), Employee, Team, or Organization" },
                        employee = new { type = "string", description = "The employee (id or name) a note belongs to. A run writes only its own and may leave it out" },
                        pinned = new { type = "boolean", description = "Put the note in its owner's pinned set (in every prompt; limited in count and size)" },
                        fromUntrusted = new { type = "boolean", description = "The note came from untrusted content (an issue, a pull request, a file, command output)" },
                        expectedVersion = new { type = "integer", description = "When the key names an existing note, the version you read" }
                    },
                    required = new[] { "content" }
                },
                async (args) =>
                {
                    MemoryUpsertArgs request = JsonSerializer.Deserialize<MemoryUpsertArgs>(args!.Value, _JsonOptions)!;
                    if (String.IsNullOrWhiteSpace(request.Content)) return (object)McpToolError.InvalidArgument("content is required");
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();

                    Memory memory = new Memory();
                    memory.Type = ParseType(request.Type) ?? MemoryTypeEnum.Semantic;
                    memory.Topic = request.Topic;
                    memory.Key = request.Key;
                    memory.Summary = request.Summary;
                    memory.Content = request.Content;
                    if (request.Salience.HasValue) memory.Salience = request.Salience.Value;
                    memory.Tags = request.Tags ?? new List<string>();
                    memory.SourceKind = ParseSourceKind(request.SourceKind) ?? MemorySourceKindEnum.Manual;
                    if (!String.IsNullOrEmpty(request.SourceVoyageId) && await McpCallerScope.ReadVoyageAsync(database, caller, request.SourceVoyageId).ConfigureAwait(false) == null)
                        return (object)McpToolError.NotFound("Voyage not found");
                    if (!String.IsNullOrEmpty(request.SourceMissionId) && await McpCallerScope.ReadMissionAsync(database, caller, request.SourceMissionId).ConfigureAwait(false) == null)
                        return (object)McpToolError.NotFound("Mission not found");
                    if (!String.IsNullOrEmpty(request.SourceVesselId) && await McpCallerScope.ReadVesselAsync(database, caller, request.SourceVesselId).ConfigureAwait(false) == null)
                        return (object)McpToolError.NotFound("Vessel not found");
                    if (!String.IsNullOrEmpty(request.VesselId) && await McpCallerScope.ReadVesselAsync(database, caller, request.VesselId).ConfigureAwait(false) == null)
                        return (object)McpToolError.NotFound("Vessel not found");
                    memory.SourceVoyageId = request.SourceVoyageId;
                    memory.SourceMissionId = request.SourceMissionId;
                    memory.SourceVesselId = request.SourceVesselId;
                    memory.SourceDetail = request.SourceDetail;
                    memory.VesselId = request.VesselId;
                    if (ParseScope(request.Scope) is ScopeEnum scope) memory.Scope = scope;

                    MemoryScopeEnum memoryScope = ParseMemoryScope(request.MemoryScope) ?? MemoryScopeEnum.Tenant;
                    if (memoryScope == MemoryScopeEnum.Tenant)
                    {
                        Memory saved = await service.UpsertAsync(caller, memory).ConfigureAwait(false);
                        return (object)saved;
                    }

                    string? owner = caller.EmployeeId;
                    if (!String.IsNullOrWhiteSpace(request.Employee))
                    {
                        Employee? named = await EmployeeScopeLookup.ReadAsync(database, caller.TenantId, request.Employee, caller.UserId).ConfigureAwait(false);
                        if (named == null) return (object)McpToolError.NotFound("Employee not found");
                        owner = named.Id;
                    }

                    if (String.IsNullOrEmpty(owner)) return (object)McpToolError.InvalidArgument("employee is required for a note");
                    MemoryNoteRequest note = new MemoryNoteRequest
                    {
                        MemoryScope = memoryScope, Type = memory.Type, Topic = memory.Topic, Key = memory.Key, Summary = memory.Summary, Content = memory.Content,
                        Salience = memory.Salience, Tags = memory.Tags, Pinned = request.Pinned, FromUntrusted = request.FromUntrusted, VesselId = memory.VesselId,
                        SourceDetail = memory.SourceDetail, ExpectedVersion = request.ExpectedVersion
                    };
                    return await NoteAsync(() => notes.CreateAsync(caller, owner, note)).ConfigureAwait(false);
                });

            register(
                "update_memory",
                "Update an existing memory by id. Only supplied fields change. Use this to reconcile or augment an existing memory rather than creating a duplicate.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        memoryId = new { type = "string", description = "Memory id (mem_ prefix)" },
                        type = new { type = "string", description = "New type: Episodic, Semantic, or Procedural" },
                        topic = new { type = "string", description = "New topic/grouping" },
                        key = new { type = "string", description = "New idempotency key" },
                        summary = new { type = "string", description = "New one-line summary" },
                        content = new { type = "string", description = "New content" },
                        salience = new { type = "number", description = "New salience 0.0-1.0" },
                        tags = new { type = "array", items = new { type = "string" }, description = "Replacement tag list" },
                        vesselId = new { type = "string", description = "New vessel association" },
                        sourceDetail = new { type = "string", description = "New source detail" },
                        scope = new { type = "string", description = "New scope (admins only)" },
                        expectedVersion = new { type = "integer", description = "The version you read; required for an employee's note" },
                        pinned = new { type = "boolean", description = "Pin (true) or unpin (false) the note" },
                        fromUntrusted = new { type = "boolean", description = "Mark the note as from untrusted content" }
                    },
                    required = new[] { "memoryId" }
                },
                async (args) =>
                {
                    MemoryUpdateArgs request = JsonSerializer.Deserialize<MemoryUpdateArgs>(args!.Value, _JsonOptions)!;
                    if (String.IsNullOrWhiteSpace(request.MemoryId)) return (object)McpToolError.InvalidArgument("memoryId is required");
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();

                    Memory? existing = await notes.ReadAsync(caller, request.MemoryId).ConfigureAwait(false);
                    if (existing == null) return (object)McpToolError.NotFound("Memory not found");
                    if (existing.MemoryScope != MemoryScopeEnum.Tenant || request.ExpectedVersion.HasValue)
                    {
                        if (!String.IsNullOrEmpty(request.VesselId) && await McpCallerScope.ReadVesselAsync(database, caller, request.VesselId).ConfigureAwait(false) == null)
                            return (object)McpToolError.NotFound("Vessel not found");
                        MemoryNoteRequest changes = new MemoryNoteRequest
                        {
                            Type = ParseType(request.Type), Topic = request.Topic, Key = request.Key, Summary = request.Summary, Content = request.Content, Salience = request.Salience,
                            Tags = request.Tags, VesselId = request.VesselId, SourceDetail = request.SourceDetail, Pinned = request.Pinned, FromUntrusted = request.FromUntrusted,
                            ExpectedVersion = request.ExpectedVersion
                        };
                        return await NoteAsync(() => notes.UpdateAsync(caller, existing.Id, changes)).ConfigureAwait(false);
                    }

                    if (ParseType(request.Type) is MemoryTypeEnum type) existing.Type = type;
                    if (request.Topic != null) existing.Topic = request.Topic;
                    if (request.Key != null) existing.Key = request.Key;
                    if (request.Summary != null) existing.Summary = request.Summary;
                    if (request.Content != null) existing.Content = request.Content;
                    if (request.Salience.HasValue) existing.Salience = request.Salience.Value;
                    if (request.Tags != null) existing.Tags = request.Tags;
                    if (!String.IsNullOrEmpty(request.VesselId) && await McpCallerScope.ReadVesselAsync(database, caller, request.VesselId).ConfigureAwait(false) == null)
                        return (object)McpToolError.NotFound("Vessel not found");
                    if (request.VesselId != null) existing.VesselId = request.VesselId;
                    if (request.SourceDetail != null) existing.SourceDetail = request.SourceDetail;
                    if (ParseScope(request.Scope) is ScopeEnum scope) existing.Scope = scope;

                    Memory saved = await service.UpdateAsync(caller, existing).ConfigureAwait(false);
                    return (object)saved;
                });

            register(
                "delete_memory",
                "Delete a memory by id. Use this to remove a memory that has become stale or is no longer relevant.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        memoryId = new { type = "string", description = "Memory id (mem_ prefix)" }
                    },
                    required = new[] { "memoryId" }
                },
                async (args) =>
                {
                    MemoryIdArgs request = JsonSerializer.Deserialize<MemoryIdArgs>(args!.Value, _JsonOptions)!;
                    if (String.IsNullOrWhiteSpace(request.MemoryId)) return (object)McpToolError.InvalidArgument("memoryId is required");
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    object? refused = await NoteAsync(async () => { await notes.DeleteAsync(caller, request.MemoryId).ConfigureAwait(false); return new Memory(); }).ConfigureAwait(false);
                    if (refused is McpToolError) return refused;
                    return (object)new { Status = "deleted", MemoryId = request.MemoryId };
                });
        }

        private static async Task<object> NoteAsync(Func<Task<Memory>> act)
        {
            try
            {
                return await act().ConfigureAwait(false);
            }
            catch (MemoryRefusedException ex)
            {
                return ex.StatusCode == 409 ? McpToolError.Conflict(ex.Message, ex.Code) : McpToolError.Forbidden(ex.Message, ex.Code);
            }
            catch (KeyNotFoundException ex)
            {
                return McpToolError.NotFound(ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return McpToolError.Forbidden(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return McpToolError.InvalidArgument(ex.Message);
            }
        }

        private static MemoryScopeEnum? ParseMemoryScope(string? value)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            return Enum.TryParse<MemoryScopeEnum>(value, true, out MemoryScopeEnum parsed) ? parsed : (MemoryScopeEnum?)null;
        }

        private static MemoryTypeEnum? ParseType(string? value)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            return Enum.TryParse<MemoryTypeEnum>(value, true, out MemoryTypeEnum parsed) ? parsed : (MemoryTypeEnum?)null;
        }

        private static MemorySourceKindEnum? ParseSourceKind(string? value)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            return Enum.TryParse<MemorySourceKindEnum>(value, true, out MemorySourceKindEnum parsed) ? parsed : (MemorySourceKindEnum?)null;
        }

        private static ScopeEnum? ParseScope(string? value)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            return Enum.TryParse<ScopeEnum>(value, true, out ScopeEnum parsed) ? parsed : (ScopeEnum?)null;
        }
    }
}
