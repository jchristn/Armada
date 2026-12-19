namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// MCP tools that place, preview and release freezes. The list is the enumerate type freezes.
    /// </summary>
    public static class McpFreezeTools
    {
        #region Private-Members

        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, NumberHandling = JsonNumberHandling.AllowReadingFromString };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="freezes">Freeze service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, FreezeService freezes)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(freezes);

            object scope = new { type = "string", @enum = Enum.GetNames<FreezeScopeEnum>(), description = "What to hold. Subtree is an employee with everyone below it; Server needs a global admin" };
            object scopeId = new { type = "string", description = "Employee or lineage ID; none for Tenant and Server" };
            object tenantId = new { type = "string", description = "Another tenant, with scope Tenant (global admin only)" };

            register("freeze",
                "Hold an employee, subtree, lineage, tenant or the server until a person releases the freeze. Queued work waits; a running mission finishes and its landing waits. With cancel the running work stops too: its missions end Cancelled, with what they did kept on their branches. A person may freeze an executive whose office they belong to and anything under it. An employee may freeze those below it and their lineages; anything wider becomes a proposal.",
                new
                {
                    type = "object",
                    properties = new { scope, scopeId, tenantId, reason = new { type = "string", description = "Why; shown to everyone it holds" }, cancel = new { type = "boolean", description = "Also stop what runs now (default false)" } },
                    required = new[] { "scope", "reason" }
                },
                async args => await freezes.PlaceAsync(McpToolHelpers.ResolveCallerContext(), Read(args), "MCP", McpToolHelpers.CallToken).ConfigureAwait(false));

            register("preview_freeze",
                "List the work a freeze would hold, and the running work that cancel would stop. Changes nothing.",
                new { type = "object", properties = new { scope, scopeId, tenantId }, required = new[] { "scope" } },
                async args => await freezes.PreviewAsync(McpToolHelpers.ResolveCallerContext(), Read(args), McpToolHelpers.CallToken).ConfigureAwait(false));

            register("unfreeze",
                "Release a freeze, so that the work it holds starts again. Takes an approver of the frozen scope (the owner of its executive, a member of its office who may approve, a tenant admin), a tenant admin for the tenant and a global admin for the server. A run is refused with PersonOnly, and so is every token for a freeze that a guard placed.",
                new
                {
                    type = "object",
                    properties = new { freezeId = new { type = "string", description = "Freeze ID (frz_ prefix)" }, reason = new { type = "string" },
                        action = new { type = "string", @enum = Enum.GetNames<FreezeReleaseActionEnum>(), description = "For a lineage that a guard froze: Release (default) lets it go on, CloseLineage cancels its work and closes it" },
                        limit = new { type = "integer", description = "For a lineage that a guard froze: a higher limit of that guard for this lineage only" } },
                    required = new[] { "freezeId" }
                },
                async args =>
                {
                    FreezeToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.FreezeId)) return McpToolError.InvalidArgument("freezeId is required");
                    return await freezes.SettleAsync(McpToolHelpers.ResolveCallerContext(), request.FreezeId, new FreezeReleaseRequest { Reason = request.Reason, Action = request.Action, Limit = request.Limit }, "MCP", McpToolHelpers.CallToken).ConfigureAwait(false);
                });
        }

        #endregion

        #region Private-Methods

        private static FreezeToolArgs Read(JsonElement? args)
        {
            return args.HasValue ? JsonSerializer.Deserialize<FreezeToolArgs>(args.Value, _JsonOptions) ?? new FreezeToolArgs() : new FreezeToolArgs();
        }

        #endregion
    }
}
