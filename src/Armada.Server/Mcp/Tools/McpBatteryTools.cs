namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Registers the fixture battery MCP tools: list_battery_packs, run_battery, get_battery_run, list_battery_runs, cancel_battery_run and list_battery_results. Every tool enforces
    /// the same rules as REST through <see cref="BatteryAccessService"/>; its typed exceptions become typed tool errors.
    /// </summary>
    public static class McpBatteryTools
    {
        #region Private-Members

        private const string UnavailableMessage = "The fixture battery is not available on this server.";

        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the tools. When <paramref name="service"/> is null every tool is still registered and answers a typed
        /// Unavailable error.
        /// </summary>
        /// <param name="register">Registration delegate.</param>
        /// <param name="service">Battery access service, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="register"/> is null.</exception>
        public static void Register(RegisterToolDelegate register, BatteryAccessService? service)
        {
            if (register == null) throw new ArgumentNullException(nameof(register));

            register(
                "list_battery_packs",
                "List the fixture battery packs (each a fixture repository plus its tasks, defined as data), with each task's employee, grader (command, byteComparison, seededSet, mutation, rubric) and toolchain. Malformed packs are listed with valid false and their validation errors. Returns an enumeration result (objects, totalRecords, maxResults, skip, continuationToken).",
                new
                {
                    type = "object",
                    properties = new
                    {
                        maxResults = McpPagingSchema.MaxResults(100),
                        skip = McpPagingSchema.Skip,
                        continuationToken = McpPagingSchema.ContinuationToken
                    }
                },
                (args) =>
                {
                    if (service == null) return Task.FromResult((object)McpToolError.Unavailable(UnavailableMessage));
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    BatteryPackListArgs request = Read<BatteryPackListArgs>(args);
                    return Task.FromResult((object)service.ListPacks(caller, request.ApplyTo(new PagedQuery(100))));
                });

            register("get_battery_pack", "Get battery pack. Writes require a global admin; paths cannot traverse or follow symlinks; text is limited to 1 MiB.",
                new { type = "object", properties = new { packId = new { type = "string" } }, required = new[] { "packId" } },
                args =>
                {
                    if (service == null) return Task.FromResult((object)McpToolError.Unavailable(UnavailableMessage));
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    string? id = PackArgument(args, "packId");
                    string? path = PackArgument(args, "path");
                    string? content = PackArgument(args, "content");
                    string? manifest = PackArgument(args, "manifestJson");
                    return Task.FromResult((object)service.Packs.GetPack(caller, id));
                });

            register("read_battery_pack_file", "Read battery pack text file. Writes require a global admin; paths cannot traverse or follow symlinks; text is limited to 1 MiB.",
                new { type = "object", properties = new { packId = new { type = "string" }, path = new { type = "string" } }, required = new[] { "packId", "path" } },
                args =>
                {
                    if (service == null) return Task.FromResult((object)McpToolError.Unavailable(UnavailableMessage));
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    string? id = PackArgument(args, "packId");
                    string? path = PackArgument(args, "path");
                    string? content = PackArgument(args, "content");
                    string? manifest = PackArgument(args, "manifestJson");
                    return Task.FromResult((object)service.Packs.ReadPackFile(caller, id, path));
                });

            register("write_battery_pack_file", "Write battery pack text file. Writes require a global admin; a manifest that sets a new command, or a file of a pack that runs commands, is a stored command, which takes a signed-in person with an elevation (an employee's call becomes a proposal); paths cannot traverse or follow symlinks; text is limited to 1 MiB.",
                new { type = "object", properties = new { packId = new { type = "string" }, path = new { type = "string" }, content = new { type = "string" } }, required = new[] { "packId", "path", "content" } },
                args =>
                {
                    if (service == null) return Task.FromResult((object)McpToolError.Unavailable(UnavailableMessage));
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    string? id = PackArgument(args, "packId");
                    string? path = PackArgument(args, "path");
                    string? content = PackArgument(args, "content");
                    string? manifest = PackArgument(args, "manifestJson");
                    return WrapAsync(service.Packs.WritePackFileAsync(caller, id, path, content));
                });

            register("delete_battery_pack_file", "Delete battery pack text file. Writes require a global admin; paths cannot traverse or follow symlinks; text is limited to 1 MiB.",
                new { type = "object", properties = new { packId = new { type = "string" }, path = new { type = "string" } }, required = new[] { "packId", "path" } },
                args =>
                {
                    if (service == null) return Task.FromResult((object)McpToolError.Unavailable(UnavailableMessage));
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    string? id = PackArgument(args, "packId");
                    string? path = PackArgument(args, "path");
                    string? content = PackArgument(args, "content");
                    string? manifest = PackArgument(args, "manifestJson");
                    return Task.FromResult((object)service.Packs.DeletePackFile(caller, id, path));
                });

            register("create_battery_pack", "Create battery pack. Writes require a global admin; a manifest that sets a new command, or a file of a pack that runs commands, is a stored command, which takes a signed-in person with an elevation (an employee's call becomes a proposal); paths cannot traverse or follow symlinks; text is limited to 1 MiB.",
                new { type = "object", properties = new { packId = new { type = "string" }, manifestJson = new { type = "string" } }, required = new[] { "packId", "manifestJson" } },
                args =>
                {
                    if (service == null) return Task.FromResult((object)McpToolError.Unavailable(UnavailableMessage));
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    string? id = PackArgument(args, "packId");
                    string? path = PackArgument(args, "path");
                    string? content = PackArgument(args, "content");
                    string? manifest = PackArgument(args, "manifestJson");
                    return WrapAsync(service.Packs.CreatePackAsync(caller, new BatteryPackEditRequest { PackId = id ?? String.Empty, ManifestJson = manifest ?? String.Empty }));
                });

            register("update_battery_pack_manifest", "Update battery pack manifest. Writes require a global admin; a manifest that sets a new command, or a file of a pack that runs commands, is a stored command, which takes a signed-in person with an elevation (an employee's call becomes a proposal); paths cannot traverse or follow symlinks; text is limited to 1 MiB.",
                new { type = "object", properties = new { packId = new { type = "string" }, manifestJson = new { type = "string" } }, required = new[] { "packId", "manifestJson" } },
                args =>
                {
                    if (service == null) return Task.FromResult((object)McpToolError.Unavailable(UnavailableMessage));
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    string? id = PackArgument(args, "packId");
                    string? path = PackArgument(args, "path");
                    string? content = PackArgument(args, "content");
                    string? manifest = PackArgument(args, "manifestJson");
                    return WrapAsync(service.Packs.UpdatePackManifestAsync(caller, id, manifest));
                });

            register("delete_battery_pack", "Delete battery pack. Writes require a global admin; paths cannot traverse or follow symlinks; text is limited to 1 MiB.",
                new { type = "object", properties = new { packId = new { type = "string" } }, required = new[] { "packId" } },
                args =>
                {
                    if (service == null) return Task.FromResult((object)McpToolError.Unavailable(UnavailableMessage));
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    string? id = PackArgument(args, "packId");
                    string? path = PackArgument(args, "path");
                    string? content = PackArgument(args, "content");
                    string? manifest = PackArgument(args, "manifestJson");
                    return Task.FromResult((object)service.Packs.DeletePack(caller, id));
                });

            register("validate_battery_pack", "Validate battery pack without writing. Writes require a global admin; paths cannot traverse or follow symlinks; text is limited to 1 MiB.",
                new { type = "object", properties = new { packId = new { type = "string" } }, required = new[] { "packId" } },
                args =>
                {
                    if (service == null) return Task.FromResult((object)McpToolError.Unavailable(UnavailableMessage));
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    string? id = PackArgument(args, "packId");
                    string? path = PackArgument(args, "path");
                    string? content = PackArgument(args, "content");
                    string? manifest = PackArgument(args, "manifestJson");
                    return Task.FromResult((object)service.Packs.ValidatePack(caller, id));
                });

            register(
                "run_battery",
                "Run fixture battery packs against a captain. Before each task the fixture is reset; the task is dispatched as a mission on the pack's fixture vessel under the built-in ModelEvaluation pipeline (pinned to the captain, no landing) and graded per its manifest. Returns the queued run at once; poll get_battery_run. runCount defaults to 3. A task whose toolchain the Harbor lacks is CouldNotRun, never Failed; rubric-graded tasks are PendingEvaluation. Battery missions never count in production stage outcomes. Needs a global admin or a tenant admin of the captain's tenant. Set createFixtureVessel to create a pack's fixture vessel the first time.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        packs = new { type = "array", items = new { type = "string" }, description = "Pack identifiers, for example [\"csharp\"]" },
                        captainId = new { type = "string", description = "Captain to run the tasks (cpt_ prefix)" },
                        runCount = new { type = "integer", description = "Runs of each task (1-10, default 3)" },
                        seed = new { type = "integer", description = "Seed to record with the run (default: picked at random)" },
                        createFixtureVessel = new { type = "boolean", description = "Create a pack's fixture vessel when it does not exist yet (default false)" },
                        promptVariant = new { type = "string", @enum = new[] { "Current", "Lean", "Compact" }, description = "Employee prompt variant every task renders with (default: the captain's own setting, else Current). Runs that differ only in this compare the variants." },
                        pipeline = new { type = "string", description = "Pipeline name to run each Worker task under as a full voyage (default: the built-in ModelEvaluation pipeline with captainId). Measures a mixed pipeline of models." },
                        captainOverrides = new
                        {
                            type = "array",
                            description = "Required with pipeline: the captain for each employee, for example [{\"employeeName\":\"Worker\",\"captainId\":\"cpt_...\"},{\"employeeName\":\"Judge\",\"captainId\":\"cpt_...\"}]",
                            items = new
                            {
                                type = "object",
                                properties = new
                                {
                                    employeeName = new { type = "string", description = "Employee name" },
                                    captainId = new { type = "string", description = "Captain ID (cpt_ prefix)" }
                                },
                                required = new[] { "employeeName", "captainId" }
                            }
                        }
                    },
                    required = new[] { "packs", "captainId" }
                },
                async (args) =>
                {
                    if (service == null) return (object)McpToolError.Unavailable(UnavailableMessage);
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    BatteryRunArgs request = Read<BatteryRunArgs>(args);
                    BatteryRunRequest body = new BatteryRunRequest
                    {
                        Packs = request.Packs ?? new List<string>(),
                        CaptainId = request.CaptainId,
                        RunCount = request.RunCount,
                        Seed = request.Seed,
                        CreateFixtureVessel = request.CreateFixtureVessel ?? false,
                        PromptVariant = PromptVariantResolver.Parse(request.PromptVariant),
                        Pipeline = request.Pipeline,
                        CaptainOverrides = request.CaptainOverrides
                    };
                    return (object)await service.RunAsync(caller, body).ConfigureAwait(false);
                });

            register(
                "run_reviewer_battery",
                "Measure whether the reviewers catch defects: queue one battery run for each verifying employee on each captain it uses. Each run reviews changes with seeded defects mixed with clean ones. What each review found enters the employee's track record (get_employee_track_record) as its detection rate and false positive rate. With no employees named it takes every verifying employee, and with no captains named the ones each employee uses. preview true starts nothing and says which runs it would start. The runs use real captains and their model allowance. Needs a global admin or a tenant admin. Poll each run with get_battery_run.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        employees = new { type = "array", items = new { type = "string" }, description = "Verifying employees by ID or name (default: every one)" },
                        captainIds = new { type = "array", items = new { type = "string" }, description = "Captains to measure them on (default: the captains each employee uses)" },
                        packs = new { type = "array", items = new { type = "string" }, description = "Packs with review tasks (default: [\"review\"])" },
                        runCount = new { type = "integer", description = "Runs of each task (1-10, default 3)" },
                        createFixtureVessel = new { type = "boolean", description = "Create a pack's fixture vessel when it does not exist yet (default false)" },
                        preview = new { type = "boolean", description = "Only say which runs it would start (default false)" }
                    }
                },
                async (args) =>
                {
                    if (service == null) return (object)McpToolError.Unavailable(UnavailableMessage);
                    return (object)await service.RunReviewersAsync(McpToolHelpers.ResolveCallerContext(), Read<ReviewerBatteryRequest>(args), McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register(
                "get_battery_run",
                "Get one fixture battery run visible to the caller: its provenance (seed, sampling settings, battery version, configuration revision) and outcome counts. The per-task results are not embedded: page them with list_battery_results.",
                new
                {
                    type = "object",
                    properties = new { id = new { type = "string", description = "Run ID (bat_ prefix)" } },
                    required = new[] { "id" }
                },
                async (args) =>
                {
                    if (service == null) return (object)McpToolError.Unavailable(UnavailableMessage);
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    BatteryRunIdArgs request = Read<BatteryRunIdArgs>(args);
                    return (object)await service.GetRunAsync(caller, request.Id).ConfigureAwait(false);
                });

            register(
                "list_battery_runs",
                "List one page of fixture battery runs visible to the caller, newest first, without their per-task results. A global admin sees every tenant (tenantId filters); everyone else their own tenant. Returns an enumeration result (objects, totalRecords, maxResults, skip, continuationToken).",
                new
                {
                    type = "object",
                    properties = new
                    {
                        tenantId = new { type = "string", description = "Tenant filter (global admins only)" },
                        captainId = new { type = "string", description = "Captain filter (cpt_ prefix)" },
                        status = new { type = "string", @enum = Enum.GetNames<BatteryRunStatusEnum>(), description = "Status filter" },
                        maxResults = McpPagingSchema.MaxResults(25),
                        skip = McpPagingSchema.Skip,
                        continuationToken = McpPagingSchema.ContinuationToken
                    }
                },
                async (args) =>
                {
                    if (service == null) return (object)McpToolError.Unavailable(UnavailableMessage);
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    BatteryRunListArgs request = Read<BatteryRunListArgs>(args);
                    BatteryRunQuery query = new BatteryRunQuery { TenantId = request.TenantId, CaptainId = request.CaptainId };
                    if (!String.IsNullOrWhiteSpace(request.Status))
                    {
                        if (!Enum.TryParse(request.Status.Trim(), true, out BatteryRunStatusEnum status) || !Enum.IsDefined(status))
                            return (object)McpToolError.InvalidArgument("status must be Queued, Running, Completed, Failed or Cancelled.");
                        query.Status = status;
                    }

                    request.ApplyTo(query);
                    return (object)await service.EnumerateRunsAsync(caller, query).ConfigureAwait(false);
                });

            register(
                "cancel_battery_run",
                "Cancel a fixture battery run as a stopped Full Evaluate does: no further task is dispatched, the open mission is cancelled (releasing its dock and captain), and the run ends Cancelled with finished results kept. Waits up to 10 seconds, then returns the run (still Running while its open mission stops; poll get_battery_run). A finished run is returned unchanged. Needs a global admin or a tenant admin of the run's tenant.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        id = new { type = "string", description = "Run ID (bat_ prefix)" },
                        reason = new { type = "string", description = "Reason recorded on the run (at most 500 characters)" }
                    },
                    required = new[] { "id" }
                },
                async (args) =>
                {
                    if (service == null) return (object)McpToolError.Unavailable(UnavailableMessage);
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    BatteryRunCancelArgs request = Read<BatteryRunCancelArgs>(args);
                    return (object)await service.CancelRunAsync(caller, request.Id, request.Reason).ConfigureAwait(false);
                });

            register(
                "list_battery_results",
                "List one page of a fixture battery run's per-task results (Passed, Failed, CouldNotRun or PendingEvaluation), each with the grader's evidence and the captain's raw output. Paged in the database; returns an enumeration result (objects, totalRecords, maxResults, skip, continuationToken).",
                new
                {
                    type = "object",
                    properties = new
                    {
                        runId = new { type = "string", description = "Run ID (bat_ prefix)" },
                        maxResults = McpPagingSchema.MaxResults(),
                        skip = McpPagingSchema.Skip,
                        continuationToken = McpPagingSchema.ContinuationToken,
                        status = new { type = "string", @enum = new[] { "Passed", "Failed", "CouldNotRun", "PendingEvaluation" }, description = "Outcome filter" },
                        order = new { type = "string", @enum = new[] { "CreatedDescending", "CreatedAscending" }, description = "Order by creation (default CreatedDescending)" }
                    },
                    required = new[] { "runId" }
                },
                async (args) =>
                {
                    if (service == null) return (object)McpToolError.Unavailable(UnavailableMessage);
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    BatteryResultListArgs request = Read<BatteryResultListArgs>(args);
                    EnumerationQuery query = new EnumerationQuery { Status = request.Status };
                    request.ApplyTo(query);
                    if (!String.IsNullOrWhiteSpace(request.Order))
                    {
                        if (!Enum.TryParse(request.Order.Trim(), true, out EnumerationOrderEnum order) || !Enum.IsDefined(order))
                            return (object)McpToolError.InvalidArgument("order must be CreatedDescending or CreatedAscending.");
                        query.Order = order;
                    }

                    return (object)await service.EnumerateResultsAsync(caller, request.RunId, query).ConfigureAwait(false);
                });
        }

        #endregion

        #region Private-Methods

        private static async Task<object> WrapAsync<T>(Task<T> task) where T : class
        {
            return await task.ConfigureAwait(false);
        }

        private static string? PackArgument(JsonElement? args, string name)
        {
            if (!args.HasValue || !args.Value.TryGetProperty(name, out JsonElement value)) return null;
            if (value.ValueKind != JsonValueKind.String) throw new ArgumentException(name + " must be a string.");
            return value.GetString();
        }

        private static T Read<T>(JsonElement? args) where T : class, new()
        {
            if (!args.HasValue || args.Value.ValueKind != JsonValueKind.Object) return new T();
            try
            {
                return JsonSerializer.Deserialize<T>(args.Value, _JsonOptions) ?? new T();
            }
            catch (JsonException ex)
            {
                throw new ArgumentException("Invalid arguments: " + ex.Message, ex);
            }
        }

        #endregion
    }
}
