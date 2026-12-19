namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.OpenApi;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// What the desk, report, notification and delivery preference routes share: authorization, the mapping of a service's
    /// exceptions to answers, and the error responses of the document.
    /// </summary>
    internal static class RouteCalls
    {
        /// <summary>
        /// Authorize a call and run it, answering a mapped exception with its status (an InvalidOperationException is 409).
        /// </summary>
        /// <param name="req">Request.</param>
        /// <param name="authenticate">Authentication delegate.</param>
        /// <param name="authz">Authorization service.</param>
        /// <param name="body">The call.</param>
        /// <returns>The answer.</returns>
        internal static async Task<object> HandleAsync(ApiRequest req, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz, Func<AuthContext, Task<object>> body)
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

        /// <summary>
        /// Read a JSON body, or null when there is none.
        /// </summary>
        /// <typeparam name="T">Body type.</typeparam>
        /// <param name="req">Request.</param>
        /// <param name="json">Serializer options.</param>
        /// <returns>The body, or null.</returns>
        /// <exception cref="ArgumentException">Thrown when the body is not JSON of the type.</exception>
        internal static T? ReadBody<T>(ApiRequest req, JsonSerializerOptions json) where T : class
        {
            string? text = req.Http.Request.DataAsString;
            if (String.IsNullOrWhiteSpace(text)) return null;
            try
            {
                return JsonSerializer.Deserialize<T>(text, json);
            }
            catch (JsonException)
            {
                throw new ArgumentException("The body is not valid JSON for this route.");
            }
        }

        /// <summary>
        /// The error responses of a route.
        /// </summary>
        /// <param name="api">Route metadata.</param>
        /// <returns>The metadata.</returns>
        internal static OpenApiRouteMetadata Errors(OpenApiRouteMetadata api)
        {
            return api
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound());
        }
    }
}
