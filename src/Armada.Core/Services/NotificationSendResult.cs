namespace Armada.Core.Services
{
    /// <summary>
    /// What one request to a notification endpoint did.
    /// </summary>
    public sealed class NotificationSendResult
    {
        /// <summary>
        /// Whether the endpoint answered with a 2xx status.
        /// </summary>
        public bool Delivered { get; set; } = false;

        /// <summary>
        /// The status it answered with, or null when none came.
        /// </summary>
        public int? StatusCode { get; set; } = null;

        /// <summary>
        /// Why it failed, or null.
        /// </summary>
        public string? Error { get; set; } = null;

        /// <summary>
        /// Whether another attempt may succeed: a timeout, a connection failure, a 408, a 429 or a 5xx.
        /// </summary>
        public bool Retryable { get; set; } = false;
    }
}
