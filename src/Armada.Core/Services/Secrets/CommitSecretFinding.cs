namespace Armada.Core.Services.Secrets
{
    /// <summary>
    /// The commit that brought the value of a secret in. It never holds the value.
    /// </summary>
    public sealed class CommitSecretFinding
    {
        /// <summary>The secret.</summary>
        public string SecretId { get; set; } = "";

        /// <summary>The commit.</summary>
        public string Commit { get; set; } = "";

        /// <summary>The file, or null when it stands in the message of the commit.</summary>
        public string? File { get; set; } = null;
    }
}
