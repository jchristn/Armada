namespace Armada.Core.Services.Chat
{
    using System;

    /// <summary>
    /// What a chat service answered.
    /// </summary>
    internal sealed class ChatHttpAnswer
    {
        internal int Status { get; set; } = 0;

        internal string Body { get; set; } = String.Empty;

        internal TimeSpan? RetryAfter { get; set; } = null;

        // Slack names the scopes of the token with every answer.
        internal string? Scopes { get; set; } = null;

        internal bool IsSuccess => Status >= 200 && Status < 300;
    }
}
