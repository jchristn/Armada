namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// Checks a vessel's repository URL before it is stored. Always: it must not start with '-' (git would read it as an
    /// option) and must not contain whitespace or control characters. In hosted mode (1.8.0) it must also be an https URL
    /// or an ssh URL (ssh://host/path or the scp form user@host:path); file URLs, local paths, http, git:// and ext:: are
    /// refused, and a host may not start with '-'. Thread-safe and stateless.
    /// </summary>
    public static class RepoUrlValidator
    {
        #region Public-Methods

        /// <summary>
        /// Why a repository URL is refused, or null when it is accepted. A null or empty URL is accepted (whether one is
        /// required is the caller's rule).
        /// </summary>
        /// <param name="repoUrl">Repository URL.</param>
        /// <param name="hosted">True to apply the hosted-mode rules as well.</param>
        /// <returns>The reason, or null.</returns>
        public static string? Problem(string? repoUrl, bool hosted)
        {
            if (String.IsNullOrEmpty(repoUrl)) return null;
            if (repoUrl.StartsWith("-", StringComparison.Ordinal))
                return "The repository URL must not start with '-'.";
            foreach (char c in repoUrl)
            {
                if (Char.IsWhiteSpace(c) || Char.IsControl(c))
                    return "The repository URL must not contain spaces, line breaks or other control characters.";
            }

            if (!hosted) return null;

            if (repoUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                || repoUrl.StartsWith("ssh://", StringComparison.OrdinalIgnoreCase))
            {
                if (!Uri.TryCreate(repoUrl, UriKind.Absolute, out Uri? uri) || String.IsNullOrEmpty(uri.Host))
                    return "The repository URL is not a valid URL.";
                if (uri.Host.StartsWith("-", StringComparison.Ordinal))
                    return "The repository URL's host must not start with '-'.";
                return null;
            }

            if (IsScpForm(repoUrl, out string? scpProblem)) return scpProblem;

            return "This Admiral is hosted: a repository URL must be an https URL or an ssh URL (ssh://host/path or user@host:path). "
                + "File URLs, local paths, http, git:// and other transports are not accepted.";
        }

        /// <summary>
        /// Refuse a repository URL that <see cref="Problem"/> rejects.
        /// </summary>
        /// <param name="repoUrl">Repository URL.</param>
        /// <param name="hosted">True to apply the hosted-mode rules as well.</param>
        /// <param name="paramName">Field name reported with the error.</param>
        /// <exception cref="ArgumentException">Thrown when the URL is refused.</exception>
        public static void Validate(string? repoUrl, bool hosted, string paramName = "repoUrl")
        {
            string? problem = Problem(repoUrl, hosted);
            if (problem != null) throw new ArgumentException(problem, paramName);
        }

        #endregion

        #region Private-Methods

        // The scp form git accepts for ssh: [user@]host:path, with no "://" and no slash before the colon. Hosted mode
        // requires the user part. Returns true when the text has that shape; problem is null when it is acceptable.
        private static bool IsScpForm(string repoUrl, out string? problem)
        {
            problem = null;
            if (repoUrl.Contains("://", StringComparison.Ordinal)) return false;
            int at = repoUrl.IndexOf('@');
            int colon = repoUrl.IndexOf(':');
            if (at <= 0 || colon <= at + 1) return false;
            int slash = repoUrl.IndexOf('/');
            if (slash >= 0 && slash < colon) return false;

            string user = repoUrl.Substring(0, at);
            string host = repoUrl.Substring(at + 1, colon - at - 1);
            string path = repoUrl.Substring(colon + 1);
            if (user.StartsWith("-", StringComparison.Ordinal) || host.StartsWith("-", StringComparison.Ordinal))
            {
                problem = "The repository URL's user and host must not start with '-'.";
                return true;
            }

            foreach (char c in host)
            {
                if (!(Char.IsLetterOrDigit(c) || c == '.' || c == '-'))
                {
                    problem = "The repository URL's host may contain only letters, digits, '.' and '-'.";
                    return true;
                }
            }

            if (path.Length == 0 || path.StartsWith("-", StringComparison.Ordinal))
            {
                problem = "The repository URL needs a repository path after the ':' that does not start with '-'.";
                return true;
            }

            return true;
        }

        #endregion
    }
}
