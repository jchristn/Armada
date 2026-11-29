namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// MCP tools for runtime logins (ML-6.3): get, summary, create, update, delete, verify, sign-in guidance, the sign-in terminal and discovery. Listing
    /// is the <c>runtime_logins</c> entity type of <c>enumerate</c>. Every tool is scoped to the caller's tenant through
    /// <see cref="RuntimeLoginAccessService"/>; no tool returns an API key.
    /// </summary>
    public static class McpRuntimeLoginTools
    {
        #region Private-Members

        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new JsonStringEnumConverter() }
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the runtime login tools. Without a service each tool answers a typed Unavailable error.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="logins">Caller-scoped login access, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="register"/> is null.</exception>
        public static void Register(RegisterToolDelegate register, RuntimeLoginAccessService? logins)
        {
            ArgumentNullException.ThrowIfNull(register);
            object idOnly = new { type = "object", properties = new { loginId = new { type = "string", description = "Runtime login ID (rlg_ prefix)" } }, required = new[] { "loginId" } };

            register("get_runtime_login",
                "Inspect one runtime login (a vendor account for one harness on one host): mode, directory, observed account email (per RuntimeLogins.IdentityDisplay), plan, status and expiry. Never a credential; API keys show only HasApiKey and ApiKeyPreview. List logins with enumerate entityType runtime_logins.",
                idOnly,
                args => RunAsync(logins, args, async (service, request, caller) =>
                    (object)await service.ReadAsync(caller, Require(request.LoginId)).ConfigureAwait(false)));

            register("get_runtime_logins_summary",
                "Summarize every runtime login in the caller's tenant in one small read: total, active and signed-in counts; counts by status, by harness and by host; the logins that need an operator (at most 25, most urgent first: SignedOut, Expired, Unreachable, Error, RenewalFailing, Expiring) with attentionCount; and the active login closest to its weekly and to its five-hour limit (leftPercent, resetsUtc). Optional runtime, harborId, name (contains) and active filters. Same as REST GET /api/v1/runtime-logins/summary. Never a credential.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        runtime = new { type = "string", description = "Only logins for this runtime: " + McpToolHelpers.EnumNames<AgentRuntimeEnum>() },
                        harborId = new { type = "string", description = "Only logins on this Harbor (hbr_ prefix)" },
                        name = new { type = "string", description = "Only logins whose name contains this text" },
                        active = new { type = "boolean", description = "Only active (true) or inactive (false) logins" }
                    }
                },
                args => RunAsync(logins, args, async (service, request, caller) =>
                    (object)await service.SummaryAsync(caller, new RuntimeLoginEnumerateRequest { Runtime = request.Runtime, HarborId = request.HarborId, Name = request.Name, Active = request.Active }).ConfigureAwait(false)));

            register("create_runtime_login",
                "Create a runtime login in the caller's tenant. runtime is required: " + McpToolHelpers.EnumNames<AgentRuntimeEnum>() + " (not ApiEndpoint or Custom); mode is " + McpToolHelpers.EnumNames<RuntimeLoginModeEnum>() + " (default ConfigDirectory, with a managed directory when configDirectory is omitted). apiKey is write-only; an ApiKey login without configDirectory gets the managed directory on its host. A configDirectory on the Admiral host must be absolute, and a missing one must be under the host's home or managed root. The login starts Unverified: sign in on the host (get_runtime_login_sign_in), then verify_runtime_login.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        name = new { type = "string", description = "Display name, unique per tenant, host and runtime (1 to 64 characters)" },
                        runtime = new { type = "string", description = McpToolHelpers.EnumNames<AgentRuntimeEnum>() },
                        harborId = new { type = "string", description = "Harbor that hosts the login (hbr_ prefix); omit for the Admiral host" },
                        mode = new { type = "string", description = McpToolHelpers.EnumNames<RuntimeLoginModeEnum>() },
                        configDirectory = new { type = "string", description = "CLI config directory on the host, for example ~/.armada/logins/personal" },
                        apiKey = new { type = "string", description = "API key for mode ApiKey (write-only; never returned)" },
                        maxConcurrentMissions = new { type = "integer", minimum = 1, maximum = 64, description = "Most missions at once across every captain on the login; omit for unlimited" },
                        notes = new { type = "string", description = "Operator notes" },
                        active = new { type = "boolean", description = "Whether the login accepts new missions (default true)" }
                    },
                    required = new[] { "name", "runtime" }
                },
                args => RunAsync(logins, args, async (service, request, caller) =>
                    (object)await service.CreateAsync(caller, request.ToRequest()).ConfigureAwait(false)));

            register("update_runtime_login",
                "Update a runtime login. Omitted fields keep their values; an empty string clears configDirectory, harborId and notes, and maxConcurrentMissions 0 clears the cap. Changing runtime or host while captains are bound is refused (RuntimeLoginMismatch); changes that need the login idle are refused while missions run (RuntimeLoginBusy). apiKey is write-only.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        loginId = new { type = "string", description = "Runtime login ID (rlg_ prefix)" },
                        name = new { type = "string" },
                        runtime = new { type = "string", description = McpToolHelpers.EnumNames<AgentRuntimeEnum>() },
                        harborId = new { type = "string" },
                        mode = new { type = "string", description = McpToolHelpers.EnumNames<RuntimeLoginModeEnum>() },
                        configDirectory = new { type = "string" },
                        apiKey = new { type = "string", description = "Replacement API key (write-only)" },
                        maxConcurrentMissions = new { type = "integer", minimum = 0, maximum = 64 },
                        notes = new { type = "string" },
                        active = new { type = "boolean", description = "false drains the login: no new missions start on it" }
                    },
                    required = new[] { "loginId" }
                },
                args => RunAsync(logins, args, async (service, request, caller) =>
                    (object)await service.UpdateAsync(caller, Require(request.LoginId), request.ToRequest()).ConfigureAwait(false)));

            register("delete_runtime_login",
                "Delete a runtime login. When captains are bound, give replacementLoginId (same runtime and host) to move them, or unbind true to return them to the host default login; with neither the delete is refused (RuntimeLoginInUse, naming the captains).",
                new
                {
                    type = "object",
                    properties = new
                    {
                        loginId = new { type = "string", description = "Runtime login ID (rlg_ prefix)" },
                        replacementLoginId = new { type = "string", description = "Login that takes over the bound captains" },
                        unbind = new { type = "boolean", description = "Unbind the bound captains instead" }
                    },
                    required = new[] { "loginId" }
                },
                args => RunAsync(logins, args, async (service, request, caller) =>
                    (object)await service.DeleteAsync(caller, Require(request.LoginId), new RuntimeLoginDeleteOptions { ReplacementLoginId = request.ReplacementLoginId, Unbind = request.Unbind ?? false }).ConfigureAwait(false)));

            register("verify_runtime_login",
                "Probe a runtime login on its host now and record the observed status, account and expiry. Unavailable when this Admiral has no host-side login operations.",
                idOnly,
                args => RunAsync(logins, args, async (service, request, caller) =>
                    (object)await service.VerifyAsync(caller, Require(request.LoginId)).ConfigureAwait(false)));

            register("get_runtime_login_sign_in",
                "Get the exact command to sign a runtime login in on its host, per shell (POSIX and PowerShell), with notes. Armada never runs it; the operator does, then calls verify_runtime_login.",
                idOnly,
                args => RunAsync(logins, args, async (service, request, caller) =>
                    (object)await service.GetSignInAsync(caller, Require(request.LoginId)).ConfigureAwait(false)));

            register("open_runtime_login_terminal",
                "Open a terminal on the login's host desktop that runs its sign-in command, so the operator can finish the sign-in there, then call verify_runtime_login. Only when get_runtime_login_sign_in reports CanOpenTerminal (the login's Harbor has a desktop session and advertises runtime-login-terminal; an Admiral-host login only with RuntimeLogins.AdmiralOpensSignInTerminal). Returns Opened, and Message with the Command to run by hand when no terminal started. Conflict (RuntimeLoginUnsupportedOnHost) when the host cannot open terminals.",
                idOnly,
                args => RunAsync(logins, args, async (service, request, caller) =>
                    (object)await service.OpenTerminalAsync(caller, Require(request.LoginId)).ConfigureAwait(false)));

            register("discover_runtime_logins",
                "List login locations on the Admiral host (or a Harbor) that Armada does not track yet, ready to adopt. Read-only.",
                new { type = "object", properties = new { harborId = new { type = "string", description = "Harbor to inspect (hbr_ prefix); omit for the Admiral host" } } },
                args => RunAsync(logins, args, async (service, request, caller) =>
                    (object)await service.DiscoverAsync(caller, request.HarborId).ConfigureAwait(false)));
        }

        /// <summary>
        /// Translate a runtime login exception into a typed tool error with a stable code.
        /// </summary>
        /// <param name="ex">Exception.</param>
        /// <returns>The tool error.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="ex"/> is null.</exception>
        public static McpToolError ToError(Exception ex)
        {
            ArgumentNullException.ThrowIfNull(ex);
            return ex switch
            {
                RuntimeLoginOperationsUnavailableException unavailable => McpToolError.Unavailable(unavailable.Message, RuntimeLoginOperationsUnavailableException.ErrorCode),
                RuntimeLoginUnavailableException hostDown => McpToolError.Unavailable(hostDown.Message, "RuntimeLoginUnavailable"),
                RuntimeLoginInUseException inUse => McpToolError.Conflict(inUse.Message + " Captains: " + String.Join(", ", inUse.CaptainIds.Take(50)) + ".", RuntimeLoginInUseException.ErrorCode),
                RuntimeLoginBusyException busy => McpToolError.Conflict(busy.Message, "RuntimeLoginBusy"),
                RuntimeLoginMismatchException mismatch => McpToolError.InvalidArgument(mismatch.Message, RuntimeLoginMismatchException.ErrorCode),
                NotSupportedException unsupported => McpToolError.Conflict(unsupported.Message, Armada.Server.Routes.RuntimeLoginRoutes.UnsupportedOnHostCode),
                _ => McpToolError.FromException(ex)
            };
        }

        #endregion

        #region Private-Methods

        private static async Task<object> RunAsync(RuntimeLoginAccessService? logins, JsonElement? args, Func<RuntimeLoginAccessService, RuntimeLoginToolArgs, AuthContext, Task<object>> body)
        {
            if (logins == null) return McpToolError.Unavailable("Runtime logins are not available on this server.", RuntimeLoginOperationsUnavailableException.ErrorCode);
            RuntimeLoginToolArgs request = args.HasValue
                ? JsonSerializer.Deserialize<RuntimeLoginToolArgs>(args.Value, _JsonOptions) ?? new RuntimeLoginToolArgs()
                : new RuntimeLoginToolArgs();
            AuthContext caller = McpToolHelpers.ResolveCallerContext();
            try
            {
                return await body(logins, request, caller).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException && McpToolRegistrar.IsMappedToolException(ex))
            {
                return ToError(ex);
            }
        }

        private static string Require(string? loginId)
        {
            if (String.IsNullOrWhiteSpace(loginId)) throw new ArgumentException("loginId is required.");
            return loginId;
        }

        #endregion
    }
}
