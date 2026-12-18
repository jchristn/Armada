namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Loses the connection on requests and records the idempotency key of each. Until <see cref="Reset"/> it loses only the
    /// first one and answers the rest.
    /// </summary>
    public sealed class LostConnectionHandler : HttpMessageHandler
    {
        private HttpRequestError _Error = HttpRequestError.ResponseEnded;
        private bool _Always = false;

        /// <summary>The key of each request, or null where it had none.</summary>
        public List<string?> Keys { get; } = new List<string?>();

        /// <summary>
        /// Forget the requests and fail every later one.
        /// </summary>
        /// <param name="error">How they fail.</param>
        public void Reset(HttpRequestError error)
        {
            Keys.Clear();
            _Error = error;
            _Always = true;
        }

        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Keys.Add(request.Headers.TryGetValues("Idempotency-Key", out IEnumerable<string>? values) ? values.First() : null);
            if (_Always || Keys.Count == 1) throw new HttpRequestException(_Error, "connection lost");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Created) { Content = new StringContent("{\"Id\":\"flt_1\",\"Name\":\"Web\"}", Encoding.UTF8, "application/json") });
        }
    }
}
