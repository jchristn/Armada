namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Shows a runtime login's account email per the <c>RuntimeLogins.IdentityDisplay</c> setting (ML-0.4): Full keeps
    /// it; Masked keeps the first character of the local part and the domain (<c>p***@example.com</c>). Thread safe.
    /// </summary>
    public static class RuntimeLoginIdentity
    {
        #region Public-Methods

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
