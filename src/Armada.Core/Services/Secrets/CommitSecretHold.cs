namespace Armada.Core.Services.Secrets
{
    using Armada.Core.Services.Localization;

    /// <summary>
    /// Why nothing was pushed or merged: a commit holds the value of a secret, or the commits could not be looked through. It is the
    /// payload of the event <see cref="EventType"/> and never holds a value.
    /// </summary>
    public sealed class CommitSecretHold
    {
        /// <summary>
        /// The event that records it.
        /// </summary>
        public const string EventType = "commit.secret_hold";

        /// <summary>The secret, or null when the time or the size ran out.</summary>
        public string? SecretId { get; set; } = null;

        /// <summary>Its name.</summary>
        public string? SecretName { get; set; } = null;

        /// <summary>The commit that holds the value, or null when it could not be looked for.</summary>
        public string? Commit { get; set; } = null;

        /// <summary>The file, or null when the value stands in the message of the commit.</summary>
        public string? File { get; set; } = null;

        /// <summary>
        /// What a person reads: what is wrong and what to do.
        /// </summary>
        /// <returns>The message.</returns>
        public ServerMessage ToMessage()
        {
            string commit = Commit == null || Commit.Length < 12 ? Commit ?? "" : Commit.Substring(0, 12);
            if (Commit != null && File != null) return new ServerMessage(ServerMessages.CommitHoldsSecret, "secret", SecretName, "file", File, "commit", commit);
            if (Commit != null) return new ServerMessage(ServerMessages.CommitMessageHoldsSecret, "secret", SecretName, "commit", commit);
            if (SecretName != null) return new ServerMessage(ServerMessages.CommitSecretUnreadable, "secret", SecretName);
            return new ServerMessage(ServerMessages.CommitsTooLarge);
        }
    }
}
