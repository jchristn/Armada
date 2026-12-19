namespace Armada.Core.Services.Chat
{
    using System;

    /// <summary>
    /// A name that was read, or that the provider did not tell.
    /// </summary>
    internal sealed class ChatName
    {
        internal string? Name { get; init; } = null;

        internal DateTime ReadUtc { get; init; } = DateTime.UtcNow;
    }
}
