namespace Armada.Core.Services.Triggers
{
    using System;

    /// <summary>
    /// One delivery posted to a trigger's endpoint: the body and the headers a trigger reads.
    /// </summary>
    public sealed class TriggerInbound
    {
        /// <summary>
        /// The exact bytes posted.
        /// </summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        /// <summary>
        /// The length the sender declared, or null; a body declared larger than the limit is refused unread.
        /// </summary>
        public long? DeclaredLength { get; set; } = null;

        /// <summary>
        /// X-Armada-Signature.
        /// </summary>
        public string? ArmadaSignature { get; set; } = null;

        /// <summary>
        /// X-Hub-Signature-256.
        /// </summary>
        public string? GitHubSignature { get; set; } = null;

        /// <summary>
        /// X-GitHub-Event.
        /// </summary>
        public string? GitHubEvent { get; set; } = null;

        /// <summary>
        /// X-GitHub-Delivery.
        /// </summary>
        public string? GitHubDelivery { get; set; } = null;

        /// <summary>
        /// traceparent, read only once the signature is verified.
        /// </summary>
        public string? TraceParent { get; set; } = null;
    }
}
