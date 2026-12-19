namespace Armada.Core.Services.Secrets
{
    using System.Collections.Generic;

    /// <summary>
    /// What came of looking through commits on one computer. It never holds a value.
    /// </summary>
    public sealed class CommitSecretSearchResult
    {
        /// <summary>The first commit that holds a value, or null.</summary>
        public CommitSecretFinding? Finding { get; set; } = null;

        /// <summary>Whether the time or the size ran out before every commit was read.</summary>
        public bool Stopped { get; set; } = false;

        /// <summary>Characters that were read.</summary>
        public long Characters { get; set; } = 0;

        /// <summary>The secrets that were looked for here, or of which nothing is left to look for.</summary>
        public List<string> Covered { get; set; } = new List<string>();

        /// <summary>A secret whose value is kept here and could not be read, or null.</summary>
        public string? Unreadable { get; set; } = null;
    }
}
