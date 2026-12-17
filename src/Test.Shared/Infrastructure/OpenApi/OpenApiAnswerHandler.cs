namespace Test.Shared.Infrastructure.OpenApi
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Server;

    /// <summary>
    /// Checks every REST answer an E2E client receives against the server's OpenAPI document and fails the request when
    /// they differ, so each route an E2E suite reaches proves its declared types without a test of its own.
    /// </summary>
    public sealed class OpenApiAnswerHandler : DelegatingHandler
    {
        #region Private-Members

        // The document depends on the code alone, so one checker serves every server of the process.
        private static readonly object _Lock = new object();
        private static OpenApiAnswerChecker? _Checker = null;

        private readonly Func<ArmadaServer?>? _Server;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate for a client that has an address but no server at hand: it uses the document an earlier client
        /// of the process read, and checks nothing while there is none.
        /// </summary>
        public OpenApiAnswerHandler() : base(new HttpClientHandler())
        {
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="server">Gives the running server, or null while there is none (nothing is checked then).</param>
        public OpenApiAnswerHandler(Func<ArmadaServer?> server) : base(new HttpClientHandler())
        {
            _Server = server ?? throw new ArgumentNullException(nameof(server));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The checker for a server's document.
        /// </summary>
        /// <param name="server">Running server.</param>
        /// <returns>The checker, built once for the process.</returns>
        public static OpenApiAnswerChecker CheckerFor(ArmadaServer server)
        {
            lock (_Lock)
            {
                return _Checker ??= new OpenApiAnswerChecker(server.OpenApiEndpoint.Document);
            }
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            HttpResponseMessage response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
            OpenApiAnswerChecker? checker = CurrentChecker();
            string path = request.RequestUri!.AbsolutePath;
            if (checker == null || !path.StartsWith("/api/v1/", StringComparison.Ordinal)) return response;
            // A request marked as a socket command is answered in the socket's JSON form, which the document does not describe.
            if (request.Headers.Contains(Armada.Server.WebSocket.WebSocketCommandOrigin.HeaderName)) return response;
            if (!RouteAuthorizationRegistry.TryResolvePath(request.Method.Method, path, out AuthorizationRequirement? _, out string? template) || template == null) return response;

            string? mediaType = response.Content.Headers.ContentType?.MediaType;
            string? body = null;
            if (mediaType != null && mediaType.EndsWith("json", StringComparison.Ordinal))
            {
                await response.Content.LoadIntoBufferAsync(cancellationToken).ConfigureAwait(false);
                body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            }

            List<string> problems = checker.Check(request.Method.Method, template, (int)response.StatusCode, mediaType, body);
            if (problems.Count > 0)
            {
                throw new AssertionException("The answer does not match the OpenAPI document (docs/REST_API.md, OpenAPI Discovery). Fix the type the route declares, or the answer:"
                    + Environment.NewLine + String.Join(Environment.NewLine, problems));
            }

            return response;
        }

        #endregion

        #region Private-Methods

        private OpenApiAnswerChecker? CurrentChecker()
        {
            ArmadaServer? server = _Server?.Invoke();
            if (server?.OpenApiEndpoint != null) return CheckerFor(server);
            lock (_Lock)
            {
                return _Checker;
            }
        }

        #endregion
    }
}
