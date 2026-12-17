namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;

    /// <summary>
    /// Answers every request with 200 and records the contract header each carried (empty when it had none).
    /// </summary>
    public sealed class HeaderRecordingHandler : HttpMessageHandler
    {
        /// <summary>
        /// Contract header of each request, in order.
        /// </summary>
        public List<string> Seen { get; } = new List<string>();

        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Seen.Add(request.Headers.TryGetValues(Constants.ContractHeader, out IEnumerable<string>? values) ? values.Single() : "");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
