namespace Armada.Core.Services.Inbound
{
    using System;

    /// <summary>
    /// A request body read under a limit: the bytes, or the word that it was over the limit, in which case reading stopped.
    /// </summary>
    public sealed class BoundedBody
    {
        /// <summary>
        /// The body, or empty when it was over the limit.
        /// </summary>
        public byte[] Body { get; }

        /// <summary>
        /// Whether the body was over the limit. Reading stopped at the limit, so the rest was never read.
        /// </summary>
        public bool TooLarge { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="body">Body.</param>
        /// <param name="tooLarge">Whether the body was over the limit.</param>
        public BoundedBody(byte[]? body, bool tooLarge)
        {
            Body = tooLarge ? Array.Empty<byte>() : body ?? Array.Empty<byte>();
            TooLarge = tooLarge;
        }
    }
}
