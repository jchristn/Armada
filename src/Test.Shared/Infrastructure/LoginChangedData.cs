namespace Test.Shared.Infrastructure
{
    /// <summary>
    /// The data of a <c>login.changed</c> WebSocket event as tests read it.
    /// </summary>
    public sealed class LoginChangedData
    {
        /// <summary>Login id.</summary>
        public string? LoginId { get; set; } = null;

        /// <summary>Login name.</summary>
        public string? Name { get; set; } = null;

        /// <summary>Runtime name.</summary>
        public string? Runtime { get; set; } = null;

        /// <summary>Change kind name.</summary>
        public string? Kind { get; set; } = null;

        /// <summary>Status name.</summary>
        public string? Status { get; set; } = null;

        /// <summary>Captain a bind or unbind concerns, or null.</summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>A directory field, which the event must never carry.</summary>
        public string? ConfigDirectory { get; set; } = null;
    }
}
