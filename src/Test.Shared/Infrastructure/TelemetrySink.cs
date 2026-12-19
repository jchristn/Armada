namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.Diagnostics;
    using System.IO;
    using System.IO.Compression;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Settings;

    /// <summary>
    /// Receives what an Admiral exports as telemetry: the log lines it sends to Loki, its metrics page, and the spans it hands to
    /// its exporter, so that a test can search all of it.
    /// </summary>
    public sealed class TelemetrySink : IDisposable
    {
        /// <summary>
        /// Number of log batches received.
        /// </summary>
        public int Batches => _Logs.Count;

        /// <summary>
        /// Number of spans seen.
        /// </summary>
        public int Spans => _Spans.Count;

        private readonly ConcurrentQueue<string> _Logs = new ConcurrentQueue<string>();
        private readonly ConcurrentQueue<Activity> _Spans = new ConcurrentQueue<Activity>();
        private readonly HttpListener _Listener = new HttpListener();
        private readonly ActivityListener _Activities;
        private readonly int _MetricsPort;
        private readonly string _Address;

        /// <summary>
        /// Start to listen on a free loopback port.
        /// </summary>
        public TelemetrySink()
        {
            int[] ports = TestPorts.Reserve(2);
            _Address = "http://127.0.0.1:" + ports[0] + "/";
            _MetricsPort = ports[1];
            _Listener.Prefixes.Add(_Address);
            _Listener.Start();
            _ = Task.Run(ReceiveAsync);
            // The spans are kept, not copied: what the Admiral removes from one before it is exported is gone here as well.
            _Activities = new ActivityListener
            {
                ShouldListenTo = source => source.Name == ArmadaMetrics.MeterName || source.Name == "Watson",
                Sample = (ref ActivityCreationOptions<ActivityContext> options) => ActivitySamplingResult.AllData,
                ActivityStopped = _Spans.Enqueue
            };
            ActivitySource.AddActivityListener(_Activities);
        }

        /// <summary>
        /// Turn the telemetry of an Admiral on and point it here.
        /// </summary>
        /// <param name="settings">Settings of the Admiral, before it starts.</param>
        public void Use(TelemetrySettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            settings.Enabled = true;
            settings.LokiEndpoint = _Address;
            settings.PrometheusEnabled = true;
            settings.PrometheusPort = _MetricsPort;
        }

        /// <summary>
        /// The metrics page of the Admiral, while it runs.
        /// </summary>
        /// <returns>The page.</returns>
        public async Task<string> ScrapeAsync()
        {
            using HttpClient http = new HttpClient();
            return await http.GetStringAsync("http://localhost:" + _MetricsPort + "/metrics").ConfigureAwait(false);
        }

        /// <summary>
        /// Every log line and span so far, as text. Ask once the Admiral stopped, which sends the last batch.
        /// </summary>
        /// <returns>The text.</returns>
        public string Exported()
        {
            StringBuilder text = new StringBuilder();
            foreach (string batch in _Logs) text.AppendLine(batch);
            foreach (Activity span in _Spans)
            {
                text.Append(span.DisplayName).Append(' ').Append(span.StatusDescription);
                foreach (System.Collections.Generic.KeyValuePair<string, object?> tag in span.TagObjects) text.Append(' ').Append(tag.Key).Append('=').Append(tag.Value);
                foreach (ActivityEvent happened in span.Events) text.Append(' ').Append(happened.Name).Append(' ').AppendJoin(' ', happened.Tags.Select(t => t.Key + "=" + t.Value));
                foreach (System.Collections.Generic.KeyValuePair<string, string?> item in span.Baggage) text.Append(' ').Append(item.Key).Append('=').Append(item.Value);
                text.AppendLine();
            }

            return text.ToString();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _Activities.Dispose();
            _Listener.Close();
        }

        private async Task ReceiveAsync()
        {
            while (_Listener.IsListening)
            {
                try
                {
                    HttpListenerContext context = await _Listener.GetContextAsync().ConfigureAwait(false);
                    using MemoryStream body = new MemoryStream();
                    Stream input = context.Request.Headers["Content-Encoding"] == "gzip" ? new GZipStream(context.Request.InputStream, CompressionMode.Decompress) : context.Request.InputStream;
                    await input.CopyToAsync(body).ConfigureAwait(false);
                    _Logs.Enqueue(Encoding.UTF8.GetString(body.ToArray()));
                    context.Response.StatusCode = 204;
                    context.Response.Close();
                }
                catch (Exception ex) when (ex is HttpListenerException || ex is ObjectDisposedException)
                {
                    return;
                }
            }
        }
    }
}
