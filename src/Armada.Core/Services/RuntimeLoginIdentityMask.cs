namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Applies the <c>RuntimeLogins.IdentityDisplay</c> rule (ML-0.4) to account emails on every API surface:
    /// <see cref="RuntimeLoginIdentityDisplayEnum.Full"/> shows the email as observed and
    /// <see cref="RuntimeLoginIdentityDisplayEnum.Masked"/> keeps the first character of the local part and the domain
    /// (<c>personal@example.com</c> becomes <c>p***@example.com</c>). Thread safe.
    /// </summary>
    public static class RuntimeLoginIdentityMask
    {
        /// <summary>
        /// Mask an email address. Values without an at sign keep only their first character.
        /// </summary>
        /// <param name="email">Email, or null.</param>
        /// <returns>The masked value, or null when the input is null or empty.</returns>
        public static string? Mask(string? email)
        {
            if (String.IsNullOrWhiteSpace(email)) return null;
            string trimmed = email.Trim();
            int at = trimmed.IndexOf('@');
            if (at <= 0) return trimmed.Substring(0, 1) + "***";
            return trimmed.Substring(0, 1) + "***" + trimmed.Substring(at);
        }

        /// <summary>
        /// Render an email under a display setting.
        /// </summary>
        /// <param name="email">Email, or null.</param>
        /// <param name="display">Display setting.</param>
        /// <returns>The email to show, or null.</returns>
        public static string? Display(string? email, RuntimeLoginIdentityDisplayEnum display)
        {
            if (String.IsNullOrWhiteSpace(email)) return null;
            return display == RuntimeLoginIdentityDisplayEnum.Masked ? Mask(email) : email;
        }

        /// <summary>
        /// Apply the display setting to a login in place, for a response. Never call this on a login that is about to be
        /// stored.
        /// </summary>
        /// <param name="login">Login to render.</param>
        /// <param name="display">Display setting.</param>
        /// <returns>The same login, for chaining.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="login"/> is null.</exception>
        public static RuntimeLogin Apply(RuntimeLogin login, RuntimeLoginIdentityDisplayEnum display)
        {
            ArgumentNullException.ThrowIfNull(login);
            login.AccountEmail = Display(login.AccountEmail, display);
            return login;
        }
    }
}
