namespace Armada.Server.OpenApi
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Threading.Tasks;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;
    using WatsonWebserver.Core.Routing;

    /// <summary>
    /// Serves GET /openapi.json and the Swagger page that reads it. The document is built on the first request, when every
    /// route is registered, and kept for the life of the server, because the routes do not change after the start.
    /// </summary>
    public sealed class OpenApiEndpoint
    {
        #region Public-Members

        /// <summary>
        /// The composer, with the component schemas behind the document.
        /// </summary>
        public OpenApiDocumentComposer Composer { get; }

        /// <summary>
        /// The document as served. Thread safe.
        /// </summary>
        public string Document
        {
            get { return _Document.Value; }
        }

        #endregion

        #region Private-Members

        private readonly Lazy<string> _Document;

        #endregion

        #region Constructors-and-Factories

        private OpenApiEndpoint(WebserverRoutes routes, OpenApiSettings settings)
        {
            Composer = new OpenApiDocumentComposer(routes, settings);
            _Document = new Lazy<string>(() => Composer.Compose().ToJsonString());
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the document and the Swagger page on a web server.
        /// </summary>
        /// <param name="app">Web server.</param>
        /// <param name="configure">Sets the title, the tags and the security schemes.</param>
        /// <returns>The endpoint.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static OpenApiEndpoint Register(Webserver app, Action<OpenApiSettings> configure)
        {
            ArgumentNullException.ThrowIfNull(app);
            ArgumentNullException.ThrowIfNull(configure);

            OpenApiSettings settings = new OpenApiSettings { Version = OpenApiVersionEnum.V3_1 };
            configure(settings);

            OpenApiEndpoint endpoint = new OpenApiEndpoint(app.Routes, settings);
            app.Routes.PreAuthentication.Static.Add(HttpMethod.GET, settings.DocumentPath, endpoint.SendAsync, openApiMetadata: OpenApiRouteMetadata
                .Create("Get this OpenAPI document", "Status")
                .WithResponse(200, OpenApiJson.For<JsonObject>("The OpenAPI document")));
            app.Routes.PreAuthentication.Static.Add(HttpMethod.GET, settings.SwaggerUiPath, SwaggerUiHandler.Create(settings.DocumentPath, settings.Info.Title, settings.SwaggerUiVersion), openApiMetadata: OpenApiRouteMetadata
                .Create("Read the API in Swagger UI", "Status")
                .WithResponse(200, OpenApiResponses.Content("HTML page", "text/html")));
            return endpoint;
        }

        #endregion

        #region Private-Methods

        private async Task SendAsync(HttpContextBase context)
        {
            string document = Document;
            context.Response.StatusCode = 200;
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.Headers.Add("Cache-Control", "no-cache, no-store, must-revalidate");
            context.Response.Headers.Add("Pragma", "no-cache");
            context.Response.Headers.Add("Expires", "0");
            context.Response.Headers.Add("Access-Control-Allow-Origin", "*");
            await context.Response.Send(document, context.Token).ConfigureAwait(false);
        }

        #endregion
    }
}
