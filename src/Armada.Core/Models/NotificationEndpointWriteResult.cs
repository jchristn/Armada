namespace Armada.Core.Models
{
    /// <summary>
    /// A notification endpoint as made or changed, with its signing secret when this call made one. The secret is not shown again.
    /// </summary>
    public class NotificationEndpointWriteResult
    {
        /// <summary>
        /// The endpoint.
        /// </summary>
        public NotificationEndpoint Endpoint { get; set; } = new NotificationEndpoint();

        /// <summary>
        /// The signing secret, only when this call made it; null otherwise.
        /// </summary>
        public string? SigningSecret { get; set; } = null;
    }
}
