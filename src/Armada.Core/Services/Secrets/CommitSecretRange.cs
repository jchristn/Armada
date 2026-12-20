namespace Armada.Core.Services.Secrets
{
    using System.Collections.Generic;

    /// <summary>
    /// The commits a push or merge would carry, and how long they may be looked through.
    /// </summary>
    public sealed class CommitSecretRange
    {
        /// <summary>Directory of the repository or of a worktree of it.</summary>
        public string Repository { get; set; } = "";

        /// <summary>The newest commit that would be pushed, as a full hash.</summary>
        public string Head { get; set; } = "";

        /// <summary>Commits that are at the target already, with everything below them.</summary>
        public List<string> There { get; set; } = new List<string>();

        /// <summary>Commits of this work that were found to hold a value before. Replacing the key does not clear them.</summary>
        public List<CommitSecretFinding> Known { get; set; } = new List<CommitSecretFinding>();

        /// <summary>Most seconds.</summary>
        public int Seconds { get; set; } = 0;

        /// <summary>Most characters of changes.</summary>
        public long MaxCharacters { get; set; } = CommitSecretSearch.DefaultMaxCharacters;
    }
}
