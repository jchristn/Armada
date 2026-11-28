namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// In-process stand-in for the Weathertop API, so pricing tests never reach the internet. Serves a small fixed rate
    /// catalog (anthropic and openai) and one model history, records every request, and can be switched to fail.
    /// </summary>
    public sealed class StubWeathertopHandler : HttpMessageHandler
    {
        #region Public-Members

        /// <summary>
        /// Rates JSON served for GET /v1/rates.
        /// </summary>
        public const string RatesJson = "{\"as_of\":\"2026-11-28\",\"rates\":["
            + "{\"provider\":\"anthropic\",\"model\":\"claude-sonnet-4-5\",\"deprecated\":false,\"version\":{\"effective_from\":\"2026-11-01\",\"effective_to\":null,\"status\":\"current\",\"prices\":["
            + "{\"dimension\":\"input_tokens\",\"per\":1000000,\"price\":\"3\"},{\"dimension\":\"output_tokens\",\"per\":1000000,\"price\":\"15\"},{\"dimension\":\"cache_read_tokens\",\"per\":1000000,\"price\":\"0.30\"},{\"dimension\":\"cache_write_tokens\",\"per\":1000000,\"price\":\"3.75\"}]}},"
            + "{\"provider\":\"anthropic\",\"model\":\"claude-opus-5-5\",\"deprecated\":false,\"version\":{\"effective_from\":null,\"effective_to\":null,\"status\":\"current\",\"prices\":["
            + "{\"dimension\":\"input_tokens\",\"per\":1000000,\"price\":\"4\"},{\"dimension\":\"output_tokens\",\"per\":1000000,\"price\":\"20\"},{\"dimension\":\"cache_read_tokens\",\"per\":1000000,\"price\":\"0.20\"}]}},"
            + "{\"provider\":\"anthropic\",\"model\":\"claude-opus-4\",\"deprecated\":true,\"version\":{\"effective_from\":null,\"effective_to\":null,\"status\":\"current\",\"prices\":["
            + "{\"dimension\":\"input_tokens\",\"per\":1000000,\"price\":\"15\"},{\"dimension\":\"output_tokens\",\"per\":1000000,\"price\":\"75\"}]}},"
            + "{\"provider\":\"anthropic\",\"model\":\"claude-opus-9-9\",\"deprecated\":true,\"version\":{\"effective_from\":null,\"effective_to\":null,\"status\":\"current\",\"prices\":["
            + "{\"dimension\":\"input_tokens\",\"per\":1000000,\"price\":\"99\"},{\"dimension\":\"output_tokens\",\"per\":1000000,\"price\":\"99\"}]}},"
            + "{\"provider\":\"openai\",\"model\":\"gpt-5\",\"deprecated\":false,\"version\":{\"effective_from\":null,\"effective_to\":null,\"status\":\"current\",\"prices\":["
            + "{\"dimension\":\"input_tokens\",\"per\":1000000,\"price\":\"1.25\"},{\"dimension\":\"output_tokens\",\"per\":1000000,\"price\":\"10\"}]}},"
            + "{\"provider\":\"openai\",\"model\":\"gpt-5.5\",\"deprecated\":false,\"version\":{\"effective_from\":null,\"effective_to\":null,\"status\":\"current\",\"prices\":["
            + "{\"dimension\":\"input_tokens\",\"per\":1000000,\"price\":\"5\"},{\"dimension\":\"cache_read_tokens\",\"per\":1000000,\"price\":\"0.50\"}]}}"
            + "],\"meta\":{\"generated_at\":\"2026-11-28T10:00:00Z\"}}";

        /// <summary>
        /// History JSON served for claude-sonnet-4-5: before 2026-11-01 input was 6 and output 30.
        /// </summary>
        public const string SonnetHistoryJson = "{\"provider\":\"anthropic\",\"model\":\"claude-sonnet-4-5\",\"versions\":["
            + "{\"effective_from\":null,\"effective_to\":\"2026-11-01\",\"status\":\"superseded\",\"prices\":["
            + "{\"dimension\":\"input_tokens\",\"per\":1000000,\"price\":\"6\"},{\"dimension\":\"output_tokens\",\"per\":1000000,\"price\":\"30\"},{\"dimension\":\"cache_read_tokens\",\"per\":1000000,\"price\":\"0.60\"}]},"
            + "{\"effective_from\":\"2026-11-01\",\"effective_to\":null,\"status\":\"current\",\"prices\":["
            + "{\"dimension\":\"input_tokens\",\"per\":1000000,\"price\":\"3\"},{\"dimension\":\"output_tokens\",\"per\":1000000,\"price\":\"15\"},{\"dimension\":\"cache_read_tokens\",\"per\":1000000,\"price\":\"0.30\"}]}"
            + "]}";

        /// <summary>
        /// When true every request answers 503.
        /// </summary>
        public bool Fail { get; set; } = false;

        /// <summary>
        /// Requests received, as "METHOD absolute-url".
        /// </summary>
        public ConcurrentQueue<string> Requests { get; } = new ConcurrentQueue<string>();

        /// <summary>
        /// Number of requests received.
        /// </summary>
        public int RequestCount => Requests.Count;

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string url = request.RequestUri?.ToString() ?? String.Empty;
            Requests.Enqueue(request.Method.Method + " " + url);
            if (Fail || request.Method != HttpMethod.Get) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            string path = request.RequestUri?.AbsolutePath ?? String.Empty;
            string? body = null;
            if (path == "/v1/rates") body = RatesJson;
            else if (path == "/v1/providers/anthropic/models/claude-sonnet-4-5/history") body = SonnetHistoryJson;
            if (body == null) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            HttpResponseMessage response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
            return Task.FromResult(response);
        }

        #endregion
    }
}
