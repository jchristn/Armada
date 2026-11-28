namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;

    /// <summary>
    /// Identity rules shared by sign-in and verification: whether a login name is an email (a browser hint at sign-in, and
    /// compared with the probed account after Verify, ML-3.13), and the warnings for a mismatch and for two logins on one
    /// host signed in to the same account (ML-3.6). Emails compare without regard to case. Thread safe (stateless).
    /// </summary>
    public static class RuntimeLoginIdentity
    {
        #region Private-Members

        private static readonly Regex _Email = new Regex("^[^@\\s]+@[^@\\s]+\\.[^@\\s]+$", RegexOptions.CultureInvariant);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a value looks like an email address.
        /// </summary>
        /// <param name="value">The value, or null.</param>
        /// <returns>True when email-shaped.</returns>
        public static bool IsEmailShaped(string? value)
        {
            return !String.IsNullOrWhiteSpace(value) && _Email.IsMatch(value.Trim());
        }

        /// <summary>
        /// Whether two account emails name the same account.
        /// </summary>
        /// <param name="first">First email, or null.</param>
        /// <param name="second">Second email, or null.</param>
        /// <returns>True when both are present and equal ignoring case.</returns>
        public static bool SameAccount(string? first, string? second)
        {
            if (String.IsNullOrWhiteSpace(first) || String.IsNullOrWhiteSpace(second)) return false;
            return String.Equals(first.Trim(), second.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The warning for a login whose email-shaped name differs from the probed account, or null when the name is not an
        /// email, no account was probed, or they match.
        /// </summary>
        /// <param name="loginName">The login's name.</param>
        /// <param name="probedEmail">The probed account email, or null.</param>
        /// <returns>The warning, or null.</returns>
        public static string? MismatchWarning(string? loginName, string? probedEmail)
        {
            if (!IsEmailShaped(loginName) || String.IsNullOrWhiteSpace(probedEmail)) return null;
            if (SameAccount(loginName, probedEmail)) return null;
            return "Signed in as " + probedEmail!.Trim() + ", but this login is named " + loginName!.Trim() + ". Sign in again with the intended account, or rename the login.";
        }

        /// <summary>
        /// The warning for logins on one host that share an account.
        /// </summary>
        /// <param name="otherLoginNames">Names of the other logins on the same account.</param>
        /// <returns>The warning.</returns>
        /// <exception cref="ArgumentNullException">otherLoginNames is null.</exception>
        public static string DuplicateWarning(IEnumerable<string> otherLoginNames)
        {
            if (otherLoginNames == null) throw new ArgumentNullException(nameof(otherLoginNames));
            return "Same account as " + String.Join(", ", otherLoginNames) + " on this host: quotas are shared.";
        }

        /// <summary>
        /// Join a detail and warnings into one status detail, skipping empty parts.
        /// </summary>
        /// <param name="parts">Detail and warnings.</param>
        /// <returns>The joined text, or null when every part is empty.</returns>
        public static string? Join(params string?[] parts)
        {
            StringBuilder text = new StringBuilder();
            if (parts == null) return null;
            foreach (string? part in parts)
            {
                if (String.IsNullOrWhiteSpace(part)) continue;
                if (text.Length > 0) text.Append(' ');
                text.Append(part.Trim());
            }

            return text.Length == 0 ? null : text.ToString();
        }

        /// <summary>
        /// The email as surfaces show it.
        /// </summary>
        /// <param name="email">The observed email, or null.</param>
        /// <param name="display">The display setting.</param>
        /// <returns>The email, its masked form, or null when there is none.</returns>
        public static string? Display(string? email, RuntimeLoginIdentityDisplayEnum display)
        {
            if (String.IsNullOrWhiteSpace(email)) return null;
            string trimmed = email.Trim();
            if (display == RuntimeLoginIdentityDisplayEnum.Full) return trimmed;
            int at = trimmed.IndexOf('@');
            if (at <= 0) return trimmed.Substring(0, 1) + "***";
            return trimmed.Substring(0, 1) + "***" + trimmed.Substring(at);
        }

        #endregion
    }
}
