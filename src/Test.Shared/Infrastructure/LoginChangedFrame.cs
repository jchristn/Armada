namespace Test.Shared.Infrastructure
{
    /// <summary>
    /// One WebSocket frame as a test reads it while waiting for <c>login.changed</c>: the event type and, for that
    /// event, its typed data.
    /// </summary>
    public sealed class LoginChangedFrame
    {
        /// <summary>Event type, or null for a reply without one.</summary>
        public string? Type { get; set; } = null;

        /// <summary>The event data.</summary>
        public LoginChangedData? Data { get; set; } = null;
    }
}
