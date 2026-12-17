namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Services;
    using Armada.Core.Models;

    /// <summary>Account usage tools with the same caller scope as REST.</summary>
    public static class McpUsageTools
    {
        private static readonly string[] _CaptureRequired = new[] { "captainId" };

        /// <summary>
        /// Usage tools whose missing required arguments are answered with the JSON-RPC invalid-params protocol error
        /// (-32602) by <see cref="McpRequiredArgumentGuard"/>. The same arrays are the tools' schema <c>required</c> lists.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> ProtocolRequiredArguments = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            { "capture_captain_usage", _CaptureRequired }
        };

        /// <summary>Register: account usage contract.</summary>
        public static void Register(RegisterToolDelegate register, UsageAccessService? service)
        {
            JsonSerializerOptions options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            register("usage_status", "Read sanitized account usage. Without dates returns latest; dated reads use [from,to). Returns 25 rows by default, at most 100.",
                new { type = "object", properties = new { captainId = new { type = "string" }, harborId = new { type = "string" }, hostId = new { type = "string" }, accountKey = new { type = "string" }, runtime = new { type = "string" }, provider = new { type = "string" }, tenantId = new { type = "string" }, from = new { type = "string" }, to = new { type = "string" }, maxResults = McpPagingSchema.MaxResults(25, 100), skip = McpPagingSchema.Skip, continuationToken = McpPagingSchema.ContinuationToken } },
                async args => {
                    if (service == null) return (object)McpToolError.Unavailable("Usage service unavailable.");
                    UsageIdentityArgs identity = Read<UsageIdentityArgs>(args, options);
                    await service.ScopeAsync(McpToolHelpers.ResolveCallerContext(), new UsageStatusArgs { TenantId = identity.TenantId, CaptainId = identity.CaptainId, HarborId = identity.HarborId }).ConfigureAwait(false);
                    UsageStatusArgs query = Read<UsageStatusArgs>(args, options);
                    return query.FromUtc.HasValue || query.ToUtc.HasValue ? (object)await service.SnapshotsAsync(McpToolHelpers.ResolveCallerContext(), query).ConfigureAwait(false) : await service.LatestAsync(McpToolHelpers.ResolveCallerContext(), query).ConfigureAwait(false);
                });
            register("capture_captain_usage", "Capture usage for a tenant-owned captain. Requires tenant administrator. Optional harborId selects and saves the credential Harbor for idle and scheduled capture. Returns an idempotent queued job receipt; disabled capture is Conflict, cooldown is rate limited and offline host is Unavailable.",
                new { type = "object", properties = new { captainId = new { type = "string" }, harborId = new { type = "string" } }, required = _CaptureRequired },
                async args => {
                    if (service == null) return (object)McpToolError.Unavailable("Usage service unavailable.");
                    UsageCaptureArgs request = Read<UsageCaptureArgs>(args, options);
                    if (String.IsNullOrWhiteSpace(request.CaptainId)) throw new ArgumentException("captainId is required.");
                    try { return await service.CaptureAsync(McpToolHelpers.ResolveCallerContext(), request.CaptainId, request.HarborId).ConfigureAwait(false); }
                    catch (UsageRequestException ex) { return ex.StatusCode == 503 ? McpToolError.Unavailable(ex.Message, ex.Code) : McpToolError.Conflict(ex.Message, ex.Code); }
                });
            register("get_usage_pricing_status", "Read the status of the optional Weathertop rate catalog behind the usage cost fields (same as GET /api/v1/usage/pricing): enabled, baseUrl, state (Disabled, Pending, Ready, Stale, Error), lastAttemptUtc, lastSuccessUtc, lastError, asOf, providerCount, modelCount, historyModelCount. Cost is computed locally from the rates; usage is never sent to Weathertop.",
                new { type = "object", properties = new { } },
                args => {
                    if (service == null) return Task.FromResult((object)McpToolError.Unavailable("Usage service unavailable."));
                    return Task.FromResult((object)service.PricingStatus(McpToolHelpers.ResolveCallerContext()));
                });
        }
        private static T Read<T>(JsonElement? args, JsonSerializerOptions options) where T : new()
        {
            try { return args == null ? new T() : JsonSerializer.Deserialize<T>(args.Value, options) ?? new T(); }
            catch (JsonException) { throw new ArgumentException("Invalid usage arguments."); }
        }
    }
}
