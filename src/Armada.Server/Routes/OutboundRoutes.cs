namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Server.Responses;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes of the outbound address policy (AG-4.3): the private addresses and ranges a tenant admin lets the Admiral
    /// reach on the tenant's behalf.
    /// </summary>
    public sealed class OutboundRoutes
    {
        #region Private-Members

        private const string _Tag = "Outbound";
        private readonly DatabaseDriver _Database;
        private readonly IOutboundAddressPolicy _Policy;
        private readonly ArmadaSettings _Settings;
        private readonly JsonSerializerOptions _Json;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="policy">The policy, told when a list changes.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="json">Serializer options.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public OutboundRoutes(DatabaseDriver database, IOutboundAddressPolicy policy, ArmadaSettings settings, JsonSerializerOptions json)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Policy = policy ?? throw new ArgumentNullException(nameof(policy));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Json = json ?? throw new ArgumentNullException(nameof(json));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the routes.
        /// </summary>
        /// <param name="app">Webserver.</param>
        /// <param name="authenticate">Authenticates a request.</param>
        /// <param name="authz">Authorization service.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            ArgumentNullException.ThrowIfNull(app);
            ArgumentNullException.ThrowIfNull(authenticate);
            ArgumentNullException.ThrowIfNull(authz);

            Func<ApiRequest, Func<AuthContext, Task<object>>, Task<object>> authorized = async (req, handler) =>
            {
                AuthContext caller = await authenticate(req.Http).ConfigureAwait(false);
                if (authz.IsAuthorized(caller, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery) && !String.IsNullOrEmpty(caller.TenantId))
                    return await handler(caller).ConfigureAwait(false);
                req.Http.Response.StatusCode = caller.IsAuthenticated ? 403 : 401;
                return new ApiErrorResponse { Error = caller.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = caller.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
            };

            app.Get("/api/v1/outbound/allowed-networks", req => authorized(req, caller => ReadAsync(caller.TenantId!)),
                api => api.WithTag(_Tag).WithSummary("List the allowed private networks").WithDescription("Tenant admins. The loopback, private and link-local addresses and ranges the Admiral may reach for this tenant: an Agent Card fetch, an A2A push, a notification endpoint, a tool server, a registry probe. Everything else of that kind is refused (OutboundUrlRefused). A hosted Admiral keeps the list and never applies it.").WithResponse(200, OpenApiJson.For<OutboundAllowedNetworks>("The list")));

            app.Put("/api/v1/outbound/allowed-networks", req => authorized(req, async caller =>
                {
                    OutboundAllowedNetworksRequest? body = null;
                    try
                    {
                        string text = req.Http.Request.DataAsString;
                        body = String.IsNullOrWhiteSpace(text) ? null : JsonSerializer.Deserialize<OutboundAllowedNetworksRequest>(text, _Json);
                    }
                    catch (JsonException)
                    {
                        body = null;
                    }

                    if (body == null || body.Networks == null) return Bad(req, "A JSON body with Networks is required");
                    if (body.Networks.Count > OutboundAllowedNetworksRequest.MaxNetworks) return Bad(req, "At most " + OutboundAllowedNetworksRequest.MaxNetworks + " networks");
                    List<OutboundAllowedNetwork> rows = new List<OutboundAllowedNetwork>();
                    foreach (OutboundAllowedNetworkEntry entry in body.Networks)
                    {
                        string network = (entry?.Network ?? "").Trim();
                        if (!OutboundAddressPolicy.IsNetwork(network)) return Bad(req, "Not an address or a CIDR range: " + network + ". Host names are not accepted; allow the address the name resolves to");
                        if (rows.Any(r => String.Equals(r.Network, network, StringComparison.OrdinalIgnoreCase))) continue;
                        string? reason = String.IsNullOrWhiteSpace(entry!.Reason) ? null : entry.Reason.Trim();
                        if (reason != null && reason.Length > 1000) return Bad(req, "A reason has at most 1000 characters");
                        rows.Add(new OutboundAllowedNetwork { TenantId = caller.TenantId!, Network = network, Reason = reason, AddedByUserId = caller.UserId ?? "" });
                    }

                    await _Database.OutboundAllowedNetworks.ReplaceAsync(caller.TenantId!, rows, req.Http.Token).ConfigureAwait(false);
                    _Policy.Invalidate(caller.TenantId!);
                    return await ReadAsync(caller.TenantId!).ConfigureAwait(false);
                }),
                api => api.WithTag(_Tag).WithSummary("Set the allowed private networks").WithDescription("Tenant admins. Replaces the tenant's list of addresses (10.0.0.5, ::1) and CIDR ranges (10.1.0.0/16) the Admiral may reach although they are loopback, private or link-local. Host names are not accepted. An empty list allows none. Refused through the remote-access Proxy.").WithRequestBody(OpenApiJson.BodyFor<OutboundAllowedNetworksRequest>("The whole list", true)).WithResponse(200, OpenApiJson.For<OutboundAllowedNetworks>("The list")).WithResponse(400, OpenApiResponseMetadata.BadRequest()));
        }

        #endregion

        #region Private-Methods

        private async Task<object> ReadAsync(string tenantId)
        {
            return new OutboundAllowedNetworks
            {
                TenantId = tenantId,
                IgnoredInHostedMode = _Settings.HostedMode,
                Networks = await _Database.OutboundAllowedNetworks.EnumerateAsync(tenantId).ConfigureAwait(false)
            };
        }

        private static ApiErrorResponse Bad(ApiRequest req, string message)
        {
            req.Http.Response.StatusCode = 400;
            return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = message };
        }

        #endregion
    }
}
