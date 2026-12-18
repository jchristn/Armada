namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes of the What Changed page (AG-2.31): what the last upgrade did, and that the caller has seen it.
    /// </summary>
    public sealed class UpgradeReportRoutes
    {
        private const string _Tag = "Status";
        private const string _Clients = "Client must be one of Dashboard, Tui, Mobile, Cli, Harbor or VSCode";
        private readonly UpgradeReportPageService _Pages;
        private readonly JsonSerializerOptions _Json;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="pages">Page service.</param>
        /// <param name="json">Serializer options.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        public UpgradeReportRoutes(UpgradeReportPageService pages, JsonSerializerOptions json)
        {
            _Pages = pages ?? throw new ArgumentNullException(nameof(pages));
            _Json = json ?? throw new ArgumentNullException(nameof(json));
        }

        /// <summary>
        /// Register the routes.
        /// </summary>
        /// <param name="app">Webserver.</param>
        /// <param name="authenticate">Authentication.</param>
        /// <param name="authz">Authorization.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        public void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            if (app == null) throw new ArgumentNullException(nameof(app));
            if (authenticate == null) throw new ArgumentNullException(nameof(authenticate));
            if (authz == null) throw new ArgumentNullException(nameof(authz));

            app.Get("/api/v1/upgrade-report", req => HandleAsync(req, authenticate, authz, async caller =>
                {
                    string? named = QueryValueReader.Read(req.Query, "client");
                    CredentialClientEnum client = CredentialClientEnum.Unknown;
                    if (!String.IsNullOrEmpty(named) && (!Enum.TryParse(named, true, out client) || !Enum.IsDefined(client))) return Error(req, 400, ApiResultEnum.BadRequest, _Clients);
                    return await _Pages.ReadAsync(caller, client).ConfigureAwait(false);
                }),
                api => api.WithTag(_Tag).WithSummary("Read what the last upgrade changed")
                    .WithDescription("The report of the last finished upgrade from an older major version, with the caller's Harbors that need an update. Report is null when the server was installed with this version. Show says whether the client should open its What Changed page by itself: once per person in each kind of client. A caller who is no global administrator gets only what concerns its tenant, and Restricted is true.")
                    .WithParameter(OpenApiParameterMetadata.Query("client", "The client that asks: Dashboard, Tui or Mobile. Without it Show is false", false))
                    .WithResponse(200, OpenApiJson.For<UpgradeReportPage>("The page"))
                    .WithResponse(400, OpenApiResponseMetadata.BadRequest()));

            app.Post("/api/v1/upgrade-report/seen", req => HandleAsync(req, authenticate, authz, async caller =>
                {
                    UpgradeReportSeenRequest? body = null;
                    try { body = JsonSerializer.Deserialize<UpgradeReportSeenRequest>(String.IsNullOrWhiteSpace(req.Http.Request.DataAsString) ? "{}" : req.Http.Request.DataAsString, _Json); }
                    catch (JsonException) { }
                    if (body == null || body.Client == CredentialClientEnum.Unknown) return Error(req, 400, ApiResultEnum.BadRequest, _Clients);
                    return await _Pages.MarkSeenAsync(caller, body.Client).ConfigureAwait(false);
                }),
                api => api.WithTag(_Tag).WithSummary("Record that the caller has seen what the upgrade changed")
                    .WithDescription("The page then no longer opens by itself for this person in this kind of client. It stays readable.")
                    .WithRequestBody(OpenApiJson.BodyFor<UpgradeReportSeenRequest>("The client the page was shown in", true))
                    .WithResponse(200, OpenApiJson.For<UpgradeReportPage>("The page"))
                    .WithResponse(400, OpenApiResponseMetadata.BadRequest()));
        }

        private static async Task<object> HandleAsync(ApiRequest req, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz, Func<AuthContext, Task<object>> body)
        {
            AuthContext caller = await authenticate(req.Http).ConfigureAwait(false);
            if (!authz.IsAuthorized(caller, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                return caller.IsAuthenticated
                    ? Error(req, 403, ApiResultEnum.Forbidden, "You do not have permission to perform this action")
                    : Error(req, 401, ApiResultEnum.NotAuthorized, "Authentication required");
            return await body(caller).ConfigureAwait(false);
        }

        private static ApiErrorResponse Error(ApiRequest req, int status, ApiResultEnum error, string message)
        {
            req.Http.Response.StatusCode = status;
            return new ApiErrorResponse { Error = error, Message = message };
        }
    }
}
