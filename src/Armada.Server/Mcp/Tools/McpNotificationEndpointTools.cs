namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// MCP tools of notification endpoints (AG-5.11), for tenant admins. An executive's call becomes a proposal.
    /// </summary>
    public static class McpNotificationEndpointTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="database">Database driver.</param>
        /// <param name="endpoints">Endpoint service, or null where the vault is not set up (the tools answer Unavailable).</param>
        /// <param name="dispatcher">Dispatcher, which sends a test, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when register or database is null.</exception>
        public static void Register(RegisterToolDelegate register, DatabaseDriver database, NotificationEndpointService? endpoints, NotificationDispatcher? dispatcher)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(database);
            McpToolError unavailable = McpToolError.Unavailable("Notification endpoints are not available on this server.");

            object fields = new
            {
                name = new { type = "string", description = "Name, unique in the tenant" },
                url = new { type = "string", description = "http or https address; a private address needs its network allowed by a tenant admin" },
                events = new { type = "array", items = new { type = "string" }, description = "Event names (proposal.waiting, escalation.raised, freeze.placed, mission.failed and the others), or \"*\"" },
                minSeverity = new { type = "string", @enum = Enum.GetNames<NotificationEventSeverityEnum>(), description = "Events below it are not sent (default Info)" },
                credentialSecret = new { type = "string", description = "A vault secret (id or name) sent as a bearer token; \"\" removes it" },
                cooldownSeconds = new { type = "integer", description = "Seconds within which the same event about the same subject is not sent again, 0 to 86400 (default 300)" },
                active = new { type = "boolean", description = "Whether it is sent to" }
            };

            register("create_notification_endpoint",
                "Create a notification endpoint: an address Armada posts signed JSON events to. Returns the endpoint and its signing secret, once. Each request carries "
                + "X-Armada-Signature: t=<unix seconds>,v1=<hex HMAC-SHA256 of \"<t>.<body>\">. Tenant admins only.",
                new { type = "object", properties = fields, required = new[] { "name", "url", "events" } },
                async args =>
                {
                    if (endpoints == null) return unavailable;
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    NotificationEndpointToolArgs request = Read(args);
                    return await endpoints.CreateAsync(caller.TenantId ?? Constants.DefaultTenantId, request, caller.UserId, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("update_notification_endpoint",
                "Change a notification endpoint; a field left out is kept. rotateSecret makes a new signing secret, returned once.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        endpointId = new { type = "string", description = "Endpoint (nep_ prefix)" },
                        name = new { type = "string" },
                        url = new { type = "string" },
                        events = new { type = "array", items = new { type = "string" } },
                        minSeverity = new { type = "string", @enum = Enum.GetNames<NotificationEventSeverityEnum>() },
                        credentialSecret = new { type = "string" },
                        cooldownSeconds = new { type = "integer" },
                        active = new { type = "boolean" },
                        rotateSecret = new { type = "boolean", description = "Make a new signing secret" }
                    },
                    required = new[] { "endpointId" }
                },
                async args =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    NotificationEndpointToolArgs request = Read(args);
                    NotificationEndpoint? endpoint = await FindAsync(database, caller, request).ConfigureAwait(false);
                    if (endpoint == null) return McpToolError.NotFound("Notification endpoint not found: " + request.EndpointId);
                    if (endpoints == null) return unavailable;
                    return await endpoints.UpdateAsync(endpoint, request, caller.UserId, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("delete_notification_endpoint",
                "Delete a notification endpoint, its signing secret and its delivery log. The credential stays in the vault.",
                new { type = "object", properties = new { endpointId = new { type = "string", description = "Endpoint (nep_ prefix)" } }, required = new[] { "endpointId" } },
                async args =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    NotificationEndpointToolArgs request = Read(args);
                    NotificationEndpoint? endpoint = await FindAsync(database, caller, request).ConfigureAwait(false);
                    if (endpoint == null) return McpToolError.NotFound("Notification endpoint not found: " + request.EndpointId);
                    if (endpoints == null) return unavailable;
                    await endpoints.DeleteAsync(endpoint, McpToolHelpers.CallToken).ConfigureAwait(false);
                    return new { deleted = endpoint.Id };
                });

            register("test_notification_endpoint",
                "Send one signed test event to a notification endpoint now, and log it. Returns the delivery: its state, status and error.",
                new { type = "object", properties = new { endpointId = new { type = "string", description = "Endpoint (nep_ prefix)" } }, required = new[] { "endpointId" } },
                async args =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    NotificationEndpointToolArgs request = Read(args);
                    NotificationEndpoint? endpoint = await FindAsync(database, caller, request).ConfigureAwait(false);
                    if (endpoint == null) return McpToolError.NotFound("Notification endpoint not found: " + request.EndpointId);
                    if (dispatcher == null) return unavailable;
                    return new NotificationTestResult { Delivery = await dispatcher.TestAsync(endpoint, caller.UserId, McpToolHelpers.CallToken).ConfigureAwait(false) };
                });
        }

        private static NotificationEndpointToolArgs Read(JsonElement? args)
        {
            return args.HasValue ? JsonSerializer.Deserialize<NotificationEndpointToolArgs>(args.Value, _JsonOptions) ?? new NotificationEndpointToolArgs() : new NotificationEndpointToolArgs();
        }

        private static async System.Threading.Tasks.Task<NotificationEndpoint?> FindAsync(DatabaseDriver database, AuthContext caller, NotificationEndpointToolArgs request)
        {
            if (String.IsNullOrWhiteSpace(request.EndpointId)) throw new ArgumentException("endpointId is required");
            return await database.NotificationEndpoints.ReadAsync(caller.IsAdmin ? null : caller.TenantId ?? Constants.DefaultTenantId, request.EndpointId.Trim(), McpToolHelpers.CallToken).ConfigureAwait(false);
        }
    }
}
