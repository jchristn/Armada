namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.A2A;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes that manage the A2A binding (AG-4.22): an employee's exposure, and the keys that sign the tenant's Agent
    /// Cards. The protocol itself is served under /a2a and is not a REST route.
    /// </summary>
    public class A2AManagementRoutes
    {
        #region Private-Members

        private const string _Tag = "A2A";
        private readonly EmployeeExposureService _Exposure;
        private readonly Func<A2ACardSigning?> _Signing;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="exposure">Exposure service.</param>
        /// <param name="signing">The card signing keys, or null when A2A is not hosted.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public A2AManagementRoutes(EmployeeExposureService exposure, Func<A2ACardSigning?> signing, JsonSerializerOptions jsonOptions)
        {
            _Exposure = exposure ?? throw new ArgumentNullException(nameof(exposure));
            _Signing = signing ?? throw new ArgumentNullException(nameof(signing));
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

            app.Put("/api/v1/employees/{id}/exposure", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                EmployeeExposureEnum exposure = ReadBody<EmployeeExposureRequest>(req)?.Exposure ?? throw new ArgumentException("Say who may reach the employee: {\"Exposure\": \"None\" | \"Tenant\" | \"Public\"}. Nothing was changed.");
                return await _Exposure.SetAsync(ctx, RouteParameters.Get(req, "id"), exposure, false, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Set an employee's exposure")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Employee ID (emp_ prefix)"))
                .WithDescription("Who outside the tree may reach the employee over A2A at /a2a/{tenant}/{handle}: None, Tenant (people and peers of the tenant, with a credential) or Public (the card without a credential; tasks still need one). The owner and the tenant's administrators change it. Raising it is a person's act: a token or an agent gets 403 with Data.Code PersonOnly. Lowering it is open to any of them.")
                .WithRequestBody(OpenApiJson.BodyFor<EmployeeExposureRequest>("The exposure", true)))
                .WithResponse(200, OpenApiJson.For<Employee>("The employee")));

            app.Get("/api/v1/a2a/signing-keys", req => HandleAsync(req, authenticate, authz, async ctx =>
                await Signing().ValidKeysAsync(TenantOf(ctx), req.Http.Token).ConfigureAwait(false)),
                api => Errors(api.WithTag(_Tag).WithSummary("List the card signing keys")
                .WithDescription("The keys that sign the tenant's Agent Cards and still verify one: the active key, and the previous key until its period (a2a.previousKeyDays) ends. Only public halves are returned. The same public keys are served without a credential at /a2a/{tenant}/.well-known/jwks.json."))
                .WithResponse(200, OpenApiJson.For<List<A2ASigningKey>>("The keys, newest first")));

            app.Post("/api/v1/a2a/signing-keys/rotate", req => HandleAsync(req, authenticate, authz, async ctx =>
                await Signing().RotateAsync(TenantOf(ctx), ctx.UserId, req.Http.Token).ConfigureAwait(false)),
                api => Errors(api.WithTag(_Tag).WithSummary("Rotate the card signing key")
                .WithDescription("Makes a new key that signs every card from now on. The key before it stays in the key set for a2a.previousKeyDays (7 by default), so a caller holding a card signed with it can still verify it."))
                .WithResponse(200, OpenApiJson.For<List<A2ASigningKey>>("The keys after the rotation, newest first")));
        }

        #endregion

        #region Private-Methods

        private A2ACardSigning Signing()
        {
            return _Signing() ?? throw new InvalidOperationException("A2A is not hosted on this Admiral.");
        }

        private static string TenantOf(AuthContext ctx)
        {
            return String.IsNullOrEmpty(ctx.TenantId) ? Constants.DefaultTenantId : ctx.TenantId;
        }

        private static async Task<object> HandleAsync(ApiRequest req, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz, Func<AuthContext, Task<object>> body)
        {
            AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
            if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
            {
                req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                return new ApiErrorResponse
                {
                    Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                    Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
                };
            }

            try
            {
                return await body(ctx).ConfigureAwait(false);
            }
            catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
            {
                return RouteErrorMapper.ToResponse(req, ex, 409);
            }
        }

        private T? ReadBody<T>(ApiRequest req) where T : class
        {
            string? text = req.Http.Request.DataAsString;
            if (String.IsNullOrWhiteSpace(text)) return null;
            try
            {
                return JsonSerializer.Deserialize<T>(text, _JsonOptions);
            }
            catch (JsonException ex)
            {
                throw new ArgumentException("The body is not valid: " + ex.Message);
            }
        }

        private static OpenApiRouteMetadata Errors(OpenApiRouteMetadata api)
        {
            return api
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed. Data.Code is PersonOnly when no token may do it (HoldErrorDetail)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound());
        }

        #endregion
    }
}
