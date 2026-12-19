namespace Armada.Core.Services.Secrets
{
    using System.Collections.Generic;

    /// <summary>
    /// How often the pieces of one secret were added to and removed from one file of a commit, or added in its message.
    /// </summary>
    internal sealed class CommitSecretText
    {
        internal CommitSecretText(string secretId, string? path, Dictionary<string, int> added, Dictionary<string, int> removed)
        {
            SecretId = secretId;
            Path = path;
            Added = added;
            Removed = removed;
        }

        internal string SecretId { get; }

        internal string? Path { get; }

        internal Dictionary<string, int> Added { get; }

        internal Dictionary<string, int> Removed { get; }
    }
}
