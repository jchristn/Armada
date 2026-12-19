namespace Armada.Core.Harbor
{
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// What a Harbor found in commits: a secret by its identifier, a commit and a file, or why it could not look.
    /// </summary>
    public class HarborCommitCheckResult : HarborMessage
    {
        /// <summary>Identifier of the request this answers.</summary>
        public string RequestId { get; set; } = "";

        /// <summary>What was found. Null when the Harbor could not look.</summary>
        public CommitSecretSearchResult? Result { get; set; } = null;

        /// <summary>Why the Harbor could not look, or null.</summary>
        public string? Error { get; set; } = null;
    }
}
