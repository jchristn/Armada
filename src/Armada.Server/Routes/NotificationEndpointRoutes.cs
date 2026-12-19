namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.OpenApi;
    using Armada.Server.Responses;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes for notification endpoints (AG-5.11): the addresses Armada sends signed events to, and their delivery log.
    /// Tenant admins manage them; an employee's run may not.
    /// </summary>
    public class NotificationEndpointRoutes
    {
        #region Private-Members

        private const string _Tag = "Notification endpoints";
        private readonly DatabaseDriver _Database;
        private readonly NotificationEndpointService _Endpoints;
        private readonly NotificationDispatcher _Dispatcher;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="endpoints">Endpoint service.</param>
        /// <param name="dispatcher">Dispatcher, which sends a test.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public NotificationEndpointRoutes(DatabaseDriver database, NotificationEndpointService endpoints, NotificationDispatcher dispatcher, JsonSerializerOptions jsonOptions)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Endpoints = endpoints ?? throw new ArgumentNullException(nameof(endpoints));
            _Dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
            _JsonOptions = jsonOptions ?? throw new ArgumentNullException(nameof(jsonOptions));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the routes.
        /// </summary>
        /// <param name="app">Web server.</param>
        /// <param name="authenticate">Authentication delegate.</param>
        /// <param name="authz">Authorization service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            ArgumentNullException.ThrowIfNull(app);
            ArgumentNullException.ThrowIfNull(authenticate);
            ArgumentNullException.ThrowIfNull(authz);

            app.Get("/api/v1/notification-endpoints/events", req => RouteCalls.HandleAsync(req, authenticate, authz, ctx =>
                Task.FromResult<object>(NotificationEventCatalog.Events)),
                api => RouteCalls.Errors(api.WithTag(_Tag).WithSummary("List notification events")
                .WithDescription("The events an endpoint can subscribe to, with the severity each is sent at. \"*\" subscribes to all of them."))
                .WithResponse(200, OpenApiJson.For<List<NotificationEventDefinition>>("The events")));

            app.Post("/api/v1/notification-endpoints", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
            {
                NotificationEndpointRequest body = RouteCalls.ReadBody<NotificationEndpointRequest>(req, _JsonOptions) ?? throw new ArgumentException("A JSON body with Name, Url and Events is required.");
                NotificationEndpointWriteResult created = await _Endpoints.CreateAsync(ctx, TenantOf(ctx), body, req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return created;
            }), api => RouteCalls.Errors(api.WithTag(_Tag).WithSummary("Create a notification endpoint")
                .WithDescription("An address Armada posts signed JSON events to. Url must be http or https and pass the outbound address policy: a loopback, private or link-local address is refused unless a tenant admin allowed its network (PUT /api/v1/outbound/allowed-networks). Events lists event names (GET /api/v1/notification-endpoints/events) or \"*\". MinSeverity (Info, Warning, Critical) drops the events below it. CooldownSeconds (default 300) logs the same event about the same subject as Suppressed within it. CredentialSecret names a secret of the vault, sent as a bearer token. Armada makes the signing secret and returns it here once: each request carries X-Armada-Signature: t=<unix seconds>,v1=<hex HMAC-SHA256 of \"<t>.<body>\">, X-Armada-Event and X-Armada-Delivery. Tenant admins only." + SecretDestinationRule.Note)
                .WithRequestBody(OpenApiJson.BodyFor<NotificationEndpointRequest>("Name, URL, events, severity, cooldown and credential", true)))
                .WithResponse(201, OpenApiJson.For<NotificationEndpointWriteResult>("The endpoint and its signing secret, shown once"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("An endpoint of that name exists")));

            app.Post("/api/v1/notification-endpoints/enumerate", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
            {
                EnumerationQuery query = RouteCalls.ReadBody<EnumerationQuery>(req, _JsonOptions) ?? new EnumerationQuery();
                query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                return await _Database.NotificationEndpoints.EnumerateAsync(ctx.IsAdmin ? null : TenantOf(ctx), query, req.Http.Token).ConfigureAwait(false);
            }), api => RouteCalls.Errors(api.WithTag(_Tag).WithSummary("Enumerate notification endpoints")
                .WithDescription("One page of the tenant's endpoints, newest first, without any secret. A global admin sees every tenant's.")
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<NotificationEndpoint>>("One page of endpoints")));

            app.Get("/api/v1/notification-endpoints/{id}", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
                await FindAsync(ctx, req).ConfigureAwait(false)),
                api => RouteCalls.Errors(Id(api.WithTag(_Tag).WithSummary("Get a notification endpoint").WithDescription("An endpoint, without any secret.")))
                .WithResponse(200, OpenApiJson.For<NotificationEndpoint>("The endpoint")));

            app.Put("/api/v1/notification-endpoints/{id}", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
            {
                NotificationEndpointRequest body = RouteCalls.ReadBody<NotificationEndpointRequest>(req, _JsonOptions) ?? throw new ArgumentException("A JSON body is required.");
                NotificationEndpoint endpoint = await FindAsync(ctx, req).ConfigureAwait(false);
                return await _Endpoints.UpdateAsync(ctx, endpoint, body, req.Http.Token).ConfigureAwait(false);
            }), api => RouteCalls.Errors(Id(api.WithTag(_Tag).WithSummary("Change a notification endpoint")
                .WithDescription("A field left out is kept. CredentialSecret \"\" removes the credential. RotateSecret true makes a new signing secret, returned once; the old one stops signing at once." + SecretDestinationRule.Note)
                .WithRequestBody(OpenApiJson.BodyFor<NotificationEndpointRequest>("What changes", true))))
                .WithResponse(200, OpenApiJson.For<NotificationEndpointWriteResult>("The endpoint, and its new signing secret when it was rotated")));

            app.Delete("/api/v1/notification-endpoints/{id}", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
            {
                NotificationEndpoint endpoint = await FindAsync(ctx, req).ConfigureAwait(false);
                await _Endpoints.DeleteAsync(endpoint, req.Http.Token).ConfigureAwait(false);
                return new SuccessResult { Success = true };
            }), api => RouteCalls.Errors(Id(api.WithTag(_Tag).WithSummary("Delete a notification endpoint")
                .WithDescription("Removes the endpoint, its signing secret and its delivery log. The credential stays in the vault.")))
                .WithResponse(200, OpenApiJson.For<SuccessResult>("Deleted")));

            app.Post("/api/v1/notification-endpoints/{id}/test", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
            {
                NotificationEndpoint endpoint = await FindAsync(ctx, req).ConfigureAwait(false);
                NotificationDelivery delivery = await _Dispatcher.TestAsync(endpoint, ctx.UserId, req.Http.Token).ConfigureAwait(false);
                return new NotificationTestResult { Delivery = delivery };
            }), api => RouteCalls.Errors(Id(api.WithTag(_Tag).WithSummary("Test a notification endpoint")
                .WithDescription("Sends one signed event named test to the endpoint now, once, and logs it as a test delivery. Delivered says whether the endpoint answered 2xx; the delivery carries the status and the error.")))
                .WithResponse(200, OpenApiJson.For<NotificationTestResult>("What the test did")));

            app.Post("/api/v1/notification-endpoints/{id}/deliveries/enumerate", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
            {
                NotificationEndpoint endpoint = await FindAsync(ctx, req).ConfigureAwait(false);
                NotificationDeliveryQuery query = RouteCalls.ReadBody<NotificationDeliveryQuery>(req, _JsonOptions) ?? new NotificationDeliveryQuery();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Database.NotificationDeliveries.EnumerateAsync(endpoint.Id, query, req.Http.Token).ConfigureAwait(false);
            }), api => RouteCalls.Errors(Id(api.WithTag(_Tag).WithSummary("Enumerate the deliveries of a notification endpoint")
                .WithDescription("The delivery log, newest first: each event sent or to be sent, its state (Pending, Delivered, Failed, Suppressed), attempts, the last status and error, and the body that was signed. EventName and Status filter.")
                .WithRequestBody(OpenApiJson.BodyFor<NotificationDeliveryQuery>("Paging and filters", false))))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<NotificationDelivery>>("One page of deliveries")));
        }

        #endregion

        #region Private-Methods

        private static string TenantOf(AuthContext ctx)
        {
            if (!String.IsNullOrEmpty(ctx.EmployeeId)) throw new UnauthorizedAccessException("An employee's run does not manage notification endpoints; propose it to a person.");
            return ctx.TenantId ?? Armada.Core.Constants.DefaultTenantId;
        }

        private async Task<NotificationEndpoint> FindAsync(AuthContext ctx, ApiRequest req)
        {
            string tenantId = TenantOf(ctx);
            string? id = RouteParameters.Get(req, "id");
            NotificationEndpoint? endpoint = String.IsNullOrWhiteSpace(id) ? null : await _Database.NotificationEndpoints.ReadAsync(ctx.IsAdmin ? null : tenantId, id.Trim(), req.Http.Token).ConfigureAwait(false);
            return endpoint ?? throw new KeyNotFoundException("Notification endpoint not found.");
        }

        private static OpenApiRouteMetadata Id(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Notification endpoint ID (nep_ prefix)"));
        }

        #endregion
    }
}
