namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.IO;
    using System.Net;
    using System.Threading.Tasks;

    /// <summary>
    /// An in-process HTTP listener on a free loopback port that records what notification deliveries send it and answers
    /// with a status the test sets.
    /// </summary>
    public sealed class NotificationListener : IDisposable
    {
        private readonly HttpListener _Listener;

        /// <summary>
        /// Port.
        /// </summary>
        public int Port { get; }

        /// <summary>
        /// Address to post to.
        /// </summary>
        public string Url => "http://127.0.0.1:" + Port + "/hook";

        /// <summary>
        /// Status code answered next.
        /// </summary>
        public int Status { get; set; } = 200;

        /// <summary>
        /// Requests received, in order.
        /// </summary>
        public ConcurrentQueue<NotificationRequest> Requests { get; } = new ConcurrentQueue<NotificationRequest>();

        /// <summary>
        /// Start listening.
        /// </summary>
        public NotificationListener()
        {
            _Listener = TestPorts.StartHttpListener(port => new[] { "http://127.0.0.1:" + port + "/" }, out int bound);
            Port = bound;
            _ = LoopAsync();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            try { _Listener.Stop(); } catch (ObjectDisposedException) { }
            // After Stop, the managed listener's Close binds the port again to remove its prefix, and throws AddressAlreadyInUse
            // when another process took the port meanwhile (see FakeChatEndpoint).
            try { _Listener.Close(); } catch (HttpListenerException) { } catch (ObjectDisposedException) { }
        }

        private async Task LoopAsync()
        {
            while (true)
            {
                HttpListenerContext context;
                try
                {
                    context = await _Listener.GetContextAsync().ConfigureAwait(false);
                }
                catch (Exception)
                {
                    return;
                }

                using (StreamReader reader = new StreamReader(context.Request.InputStream))
                {
                    NotificationRequest request = new NotificationRequest
                    {
                        Body = await reader.ReadToEndAsync().ConfigureAwait(false),
                        Signature = context.Request.Headers["X-Armada-Signature"],
                        EventName = context.Request.Headers["X-Armada-Event"],
                        DeliveryId = context.Request.Headers["X-Armada-Delivery"],
                        Authorization = context.Request.Headers["Authorization"]
                    };
                    Requests.Enqueue(request);
                }

                context.Response.StatusCode = Status;
                context.Response.Close();
            }
        }
    }
}
