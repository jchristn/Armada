namespace Armada.Core.Services
{
    using System.Collections.Generic;
    using System.Text.RegularExpressions;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// One definition of "secret-shaped value" redaction, shared by the runtime-log formatter and the
    /// request-history capture so both surfaces scrub the same token shapes (Authorization bearer tokens,
    /// OpenAI, GitHub, Slack, GitLab, and AWS keys, and labelled api-key/secret/token/password assignments). The values that
    /// Armada handed to runs are removed first, by exact match (<see cref="DeliveredSecrets"/>); the shapes are the second layer.
    /// </summary>
    public static class SecretRedactor
    {
        #region Private-Members

        private static readonly KeyValuePair<Regex, string>[] _Redactions = new KeyValuePair<Regex, string>[]
        {
            new KeyValuePair<Regex, string>(new Regex(@"(?i)\bBearer\s+[A-Za-z0-9._\-]{8,}", RegexOptions.Compiled), "Bearer [REDACTED]"),
            new KeyValuePair<Regex, string>(new Regex(@"\bsk-[A-Za-z0-9]{16,}", RegexOptions.Compiled), "sk-[REDACTED]"),
            new KeyValuePair<Regex, string>(new Regex(@"\bgh[pousr]_[A-Za-z0-9]{20,}", RegexOptions.Compiled), "gh_[REDACTED]"),
            new KeyValuePair<Regex, string>(new Regex(@"\bgithub_pat_[A-Za-z0-9_]{82,}", RegexOptions.Compiled), "github_pat_[REDACTED]"),
            new KeyValuePair<Regex, string>(new Regex(@"\bxox[baprs]-[A-Za-z0-9-]{10,}\b", RegexOptions.Compiled), "xox-[REDACTED]"),
            new KeyValuePair<Regex, string>(new Regex(@"\bglpat-[A-Za-z0-9_\-]{20,}", RegexOptions.Compiled), "glpat-[REDACTED]"),
            new KeyValuePair<Regex, string>(new Regex(@"\bAKIA[0-9A-Z]{16}\b", RegexOptions.Compiled), "AKIA[REDACTED]"),
            new KeyValuePair<Regex, string>(new Regex(@"(?i)(api[_\-]?key|apikey|secret|token|password)(\s*[=:]\s*)([""']?)[^\s""']{6,}", RegexOptions.Compiled), "$1$2$3[REDACTED]"),
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Redact secret-shaped values in the text, reporting whether anything was changed.
        /// </summary>
        /// <param name="text">Input text.</param>
        /// <param name="redacted">Set true when at least one value was redacted.</param>
        /// <returns>The redacted text.</returns>
        public static string Redact(string text, out bool redacted)
        {
            redacted = false;
            if (string.IsNullOrEmpty(text)) return text;

            string current = DeliveredSecrets.Redact(text, out redacted);
            foreach (KeyValuePair<Regex, string> redaction in _Redactions)
            {
                string next = redaction.Key.Replace(current, redaction.Value);
                if (next != current) redacted = true;
                current = next;
            }
            return current;
        }

        /// <summary>
        /// Redact secret-shaped values in the text.
        /// </summary>
        /// <param name="text">Input text.</param>
        /// <returns>The redacted text.</returns>
        public static string Redact(string text)
        {
            return Redact(text, out _);
        }

        #endregion
    }
}
