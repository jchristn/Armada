namespace Armada.Server.A2A
{
    using System;
    using System.Diagnostics;
    using System.Globalization;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using SyslogLogging;
    using Voltaic.A2A;

    /// <summary>
    /// What Armada adds to Voltaic's push delivery (AG-4.11): a signature on every request, the trace context, and a row in
    /// the delivery log for every attempt. Voltaic retries and checks the address policy.
    /// </summary>
    internal sealed class A2APushSender
    {
        /// <summary>
        /// The header of the signature: <c>t=</c> the Unix time, <c>v1=</c> the hex HMAC-SHA256 of <c>{t}.{body}</c> keyed with
        /// the configuration's token.
        /// </summary>
        internal const string SignatureHeader = "X-Armada-Signature";

        /// <summary>
        /// The header that carries the delivery id, the same on each retry of one notification.
        /// </summary>
        internal const string DeliveryHeader = "X-Armada-Delivery";

        private const string _Header = "[A2APushSender] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;

        internal A2APushSender(DatabaseDriver database, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        internal Task SignAsync(A2APushNotificationRequest request, CancellationToken token)
        {
            request.Headers.TryAddWithoutValidation(DeliveryHeader, request.DeliveryId);
            Activity? activity = Activity.Current;
            if (activity != null && activity.IdFormat == ActivityIdFormat.W3C) request.Headers.TryAddWithoutValidation("traceparent", activity.Id);
            string? key = request.Configuration.PushNotificationConfig.Token;
            if (!String.IsNullOrEmpty(key))
                request.Headers.TryAddWithoutValidation(SignatureHeader, Signature(key, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), request.Body.Span));
            return Task.CompletedTask;
        }

        internal static string Signature(string key, long unixSeconds, ReadOnlySpan<byte> body)
        {
            string time = unixSeconds.ToString(CultureInfo.InvariantCulture);
            byte[] prefix = Encoding.UTF8.GetBytes(time + ".");
            byte[] signed = new byte[prefix.Length + body.Length];
            prefix.CopyTo(signed, 0);
            body.CopyTo(signed.AsSpan(prefix.Length));
            byte[] mac = HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), signed);
            return "t=" + time + ",v1=" + Convert.ToHexString(mac).ToLowerInvariant();
        }

        internal void OnAttempted(object? sender, A2APushNotificationAttemptedEventArgs args)
        {
            if (args == null) return;
            A2ATelemetry.Push(args.Succeeded ? "succeeded" : args.WillRetry ? "retrying" : "abandoned");
            A2AAgentIds.TryParse(args.AgentId, out string tenantId, out string _);
            A2APushDelivery delivery = new A2APushDelivery
            {
                TenantId = tenantId.Length == 0 ? null : tenantId,
                AgentId = args.AgentId,
                ProtocolTaskId = args.TaskId,
                ConfigId = args.ConfigurationId,
                DeliveryId = args.DeliveryId,
                Attempt = args.Attempt,
                Succeeded = args.Succeeded,
                StatusCode = args.StatusCode,
                Error = args.Error == null ? null : args.Error.Length > 500 ? args.Error.Substring(0, 500) : args.Error,
                WillRetry = args.WillRetry,
                DurationMs = (int)Math.Min(Int32.MaxValue, args.Duration.TotalMilliseconds)
            };
            _ = Task.Run(async () =>
            {
                try { await _Database.A2A.AddDeliveryAsync(delivery, CancellationToken.None).ConfigureAwait(false); }
                catch (Exception ex) { _Logging.Warn(_Header + "the delivery log of " + args.DeliveryId + " failed: " + ex.Message); }
            });
        }
    }
}
