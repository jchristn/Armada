namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Settings;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes for secret grants and the record of their use (AG-8.4, AG-8.5). No answer carries a value.
    /// </summary>
    public class SecretGrantRoutes
    {
        #region Private-Members

        private const string _Tag = "Vault";
        private readonly SecretGrantService _Grants;
        private readonly ArmadaSettings _Settings;
        private readonly JsonSerializerOptions _Json;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="grants">Secret grants.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="json">JSON options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public SecretGrantRoutes(SecretGrantService grants, ArmadaSettings settings, JsonSerializerOptions json)
        {
            _Grants = grants ?? throw new ArgumentNullException(nameof(grants));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Json = json ?? throw new ArgumentNullException(nameof(json));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the routes.
        /// </summary>
        /// <param name="app">Web server.</param>
        /// <param name="authenticate">Reads the caller.</param>
        /// <param name="authz">Route permissions.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            ArgumentNullException.ThrowIfNull(app);
            ArgumentNullException.ThrowIfNull(authenticate);
            ArgumentNullException.ThrowIfNull(authz);

            Func<ApiRequest, Func<AuthContext, Task<object>>, Task<object>> authorized = async (req, handler) =>
            {
                AuthContext caller = await authenticate(req.Http).ConfigureAwait(false);
                if (authz.IsAuthorized(caller, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery)) return await handler(caller).ConfigureAwait(false);
                return caller.IsAuthenticated
                    ? Error(req, 403, "You do not have permission to perform this action")
                    : Error(req, 401, "Authentication required");
            };

            app.Get("/api/v1/secret-grants", req => authorized(req, async caller => await _Grants.EnumerateAsync(TenantOf(caller), ReadQuery(req), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Tag).WithSummary("List secret grants").WithDescription("One page of grants: the secret, who receives it, where, how, and the containment level in a sentence. Filters: secretId, employeeId, workflowProfileId, grantedByEmployeeId, includeRevoked. Never a value.").WithPaging().WithResponse(200, OpenApiJson.For<EnumerationResult<SecretGrant>>("One page")));

            app.Post("/api/v1/secret-grants/enumerate", req => authorized(req, async caller => await _Grants.EnumerateAsync(TenantOf(caller), EnumerationRequestReader.Read<SecretGrantQuery>(req, _Json), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Tag).WithSummary("Enumerate secret grants").WithDescription("One page of grants, as GET /api/v1/secret-grants with the filters in the body.").WithRequestBody(OpenApiJson.BodyFor<SecretGrantQuery>("Filters and paging", false)).WithResponse(200, OpenApiJson.For<EnumerationResult<SecretGrant>>("One page")));

            app.Post("/api/v1/secret-grants", req => authorized(req, async caller =>
                {
                    SecretGrantRequest? body = Read(req);
                    if (body == null) return Error(req, 400, "A JSON body with Secret, Scopes and an Employee or a WorkflowProfileId is required");
                    return Result(req, await _Grants.GrantAsync(caller, body, req.Http.Token).ConfigureAwait(false), 201);
                }),
                api => api.WithTag(_Tag).WithSummary("Grant a secret").WithDescription("A tenant admin's act from an elevated session: no token grants a secret. The grantee is an employee, a tool server the employee holds, or a workflow profile (for checks people start). Scopes name at least one vessel, or * for every vessel; a registry key also names a registry. DeliveryMode EnvironmentVariable or File sets VariableName for the run alone; Brokered keeps the value with Armada. HarborId lets a value that the Admiral stores be sent to that Harbor. A remote employee is refused. Every grant ends with the one it was passed down from. Refused through the remote-access Proxy.").WithRequestBody(OpenApiJson.BodyFor<SecretGrantRequest>("What to grant", true)).WithResponse(201, OpenApiJson.For<SecretGrant>("The grant")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly or ElevationRequired")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/secret-grants/preview", req => authorized(req, async caller =>
                {
                    SecretGrantRequest? body = Read(req);
                    if (body == null) return Error(req, 400, "A JSON body with Secret, Scopes and an Employee or a WorkflowProfileId is required");
                    return Result(req, await _Grants.PreviewAsync(caller, body, req.Http.Token).ConfigureAwait(false), 200);
                }),
                api => api.WithTag(_Tag).WithSummary("Preview a secret grant").WithDescription("Stores nothing. Lists the open missions that would receive the value and, for the others of the employee, why not; states the containment level and warns when captains of other employees run any command where the value is used. A grant that would be refused says why in Refusal.").WithRequestBody(OpenApiJson.BodyFor<SecretGrantRequest>("What to grant", true)).WithResponse(200, OpenApiJson.For<SecretGrantPreview>("What it would do")).WithResponse(400, OpenApiResponseMetadata.BadRequest()));

            app.Get("/api/v1/secret-grants/{id}", req => authorized(req, async caller => Result(req, await _Grants.ReadAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false), 200)),
                api => api.WithTag(_Tag).WithSummary("Get a secret grant").WithDescription("One grant with its state (Active, Expired, Revoked, or Ended with the grant it came from) and its containment level.").WithParameter(OpenApiParameterMetadata.Path("id", "Grant ID (sgr_ prefix)")).WithResponse(200, OpenApiJson.For<SecretGrant>("The grant")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Delete("/api/v1/secret-grants/{id}", req => authorized(req, async caller => Result(req, await _Grants.RevokeAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false), 200)),
                api => api.WithTag(_Tag).WithSummary("Revoke a secret grant").WithDescription("Tenant admins. The grant ends, and so does every grant passed down from it. A run that has the value keeps it until it ends. The record stays.").WithParameter(OpenApiParameterMetadata.Path("id", "Grant ID (sgr_ prefix)")).WithResponse(200, OpenApiJson.For<SecretGrant>("The grant, revoked")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/secret-uses", req => authorized(req, async caller =>
                {
                    SecretUseQuery query = new SecretUseQuery
                    {
                        SecretId = QueryValueReader.Read(req.Query, "secretId"), GrantId = QueryValueReader.Read(req.Query, "grantId"),
                        EmployeeId = QueryValueReader.Read(req.Query, "employeeId"), RunId = QueryValueReader.Read(req.Query, "runId")
                    };
                    query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                    return await _Grants.EnumerateUsesAsync(TenantOf(caller), query, req.Http.Token).ConfigureAwait(false);
                }),
                api => api.WithTag(_Tag).WithSummary("List secret uses").WithDescription("One page of deliveries, newest first: which grant gave which run its secret, on which host, when, and as which variable or file. Filters: secretId, grantId, employeeId, runId. Never a value.").WithPaging().WithResponse(200, OpenApiJson.For<EnumerationResult<SecretUse>>("One page")));

            app.Post("/api/v1/secret-uses/enumerate", req => authorized(req, async caller => await _Grants.EnumerateUsesAsync(TenantOf(caller), EnumerationRequestReader.Read<SecretUseQuery>(req, _Json), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Tag).WithSummary("Enumerate secret uses").WithDescription("One page of deliveries, as GET /api/v1/secret-uses with the filters in the body.").WithRequestBody(OpenApiJson.BodyFor<SecretUseQuery>("Filters and paging", false)).WithResponse(200, OpenApiJson.For<EnumerationResult<SecretUse>>("One page")));
        }

        #endregion

        #region Private-Methods

        private static ApiErrorResponse Error(ApiRequest req, int status, string message)
        {
            req.Http.Response.StatusCode = status;
            return new ApiErrorResponse { Error = RouteErrorMapper.ResultFor(status), Message = message };
        }

        private static object Result<T>(ApiRequest req, AuthorityResult<T> result, int success) where T : class
        {
            int status;
            switch (result.Status)
            {
                case EmployeeWriteStatusEnum.Ok:
                    req.Http.Response.StatusCode = success;
                    return result.Value!;
                case EmployeeWriteStatusEnum.NotFound: status = 404; break;
                case EmployeeWriteStatusEnum.Forbidden: status = 403; break;
                default: status = 400; break;
            }

            return result.Code != null ? ActRefusalResponse.For(req.Http, new ActRefusal(result.Code, result.Message), status) : Error(req, status, result.Message);
        }

        private static SecretGrantQuery ReadQuery(ApiRequest req)
        {
            SecretGrantQuery query = new SecretGrantQuery
            {
                SecretId = QueryValueReader.Read(req.Query, "secretId"), EmployeeId = QueryValueReader.Read(req.Query, "employeeId"),
                WorkflowProfileId = QueryValueReader.Read(req.Query, "workflowProfileId"), GrantedByEmployeeId = QueryValueReader.Read(req.Query, "grantedByEmployeeId"),
                IncludeRevoked = Boolean.TryParse(QueryValueReader.Read(req.Query, "includeRevoked"), out bool all) ? all : null
            };
            query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
            return query;
        }

        private SecretGrantRequest? Read(ApiRequest req)
        {
            string body = req.Http.Request.DataAsString;
            if (String.IsNullOrWhiteSpace(body)) return null;
            try
            {
                return JsonSerializer.Deserialize<SecretGrantRequest>(body, _Json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private string? TenantOf(AuthContext caller)
        {
            return caller.IsAdmin && !_Settings.HostedMode ? null : caller.TenantId;
        }

        #endregion
    }
}
