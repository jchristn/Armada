namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// Thrown when the redactor finds a secret in content Armada was asked to keep (an artifact, AG-6.9). Nothing is
    /// stored. REST answers 400 with <see cref="ErrorCode"/> and the rule in Data; MCP answers InvalidRequest with the code.
    /// </summary>
    public class SecretContentRefusedException : ArgumentException
    {
        #region Public-Members

        /// <summary>
        /// Stable machine-readable code.
        /// </summary>
        public const string ErrorCode = "SecretInContent";

        /// <summary>
        /// The redaction rule that matched (for example GitHubToken). Never the matched text.
        /// </summary>
        public string Rule { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="what">What was refused, in words (for example "The artifact").</param>
        /// <param name="rule">The rule that matched.</param>
        public SecretContentRefusedException(string what, string rule)
            : base((String.IsNullOrWhiteSpace(what) ? "The content" : what.Trim()) + " was refused: the redactor's rule " + rule
                + " matched a secret in it. Remove the secret and send it again; nothing was stored.")
        {
            Rule = rule ?? String.Empty;
        }

        #endregion
    }
}
