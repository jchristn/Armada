namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// In-process HTTP handler for token and usage endpoint tests, so no request ever leaves the process. Every request is
    /// answered by <see cref="Respond"/> and recorded (method, URI, authorization header and body). Thread safe.
    /// </summary>
    public sealed class FakeOAuthHandler : HttpMessageHandler
    {
        /// <summary>Answers a request given its URI and body; the default answers 404.</summary>
        public Func<Uri, string, HttpResponseMessage> Respond { get; set; } = (uri, body) => new HttpResponseMessage(HttpStatusCode.NotFound);

        /// <summary>Requests received, as "METHOD uri" text, in order.</summary>
        public List<string> Requests
        {
            get { lock (_Lock) return new List<string>(_Requests); }
        }

        /// <summary>Bodies received, in order.</summary>
        public List<string> Bodies
        {
            get { lock (_Lock) return new List<string>(_Bodies); }
        }

        /// <summary>Bearer tokens presented, in order (empty string when none).</summary>
        public List<string> Bearers
        {
            get { lock (_Lock) return new List<string>(_Bearers); }
        }

        /// <summary>Number of requests to a URI whose path ends with the given suffix.</summary>
        /// <param name="pathSuffix">Path suffix.</param>
        /// <returns>The count.</returns>
        public int Count(string pathSuffix)
        {
            lock (_Lock) return _Requests.FindAll(r => r.EndsWith(pathSuffix, StringComparison.Ordinal)).Count;
        }

        private readonly object _Lock = new object();
        private readonly List<string> _Requests = new List<string>();
        private readonly List<string> _Bodies = new List<string>();
        private readonly List<string> _Bearers = new List<string>();

        /// <summary>Build a JSON answer.</summary>
        /// <param name="status">Status code.</param>
        /// <param name="json">Body.</param>
        /// <returns>The response.</returns>
        public static HttpResponseMessage Json(HttpStatusCode status, string json)
        {
            return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }

        /// <inheritdoc />
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string body = request.Content == null ? "" : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            lock (_Lock)
            {
                _Requests.Add(request.Method + " " + request.RequestUri);
                _Bodies.Add(body);
                _Bearers.Add(request.Headers.Authorization?.Parameter ?? "");
            }

            return Respond(request.RequestUri!, body);
        }
    }
}
