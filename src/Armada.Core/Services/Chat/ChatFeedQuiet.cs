namespace Armada.Core.Services.Chat
{
    using System;
    using System.Threading;

    /// <summary>
    /// Marks the calling flow as one whose messages are in a channel already.
    /// </summary>
    internal sealed class ChatFeedQuiet : IDisposable
    {
        private readonly AsyncLocal<string?> _Flow;
        private readonly string? _Before;

        internal ChatFeedQuiet(AsyncLocal<string?> flow, string linkId)
        {
            _Flow = flow;
            _Before = flow.Value;
            flow.Value = linkId;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _Flow.Value = _Before;
        }
    }
}
