namespace Armada.Onboarding.Services
{
    using System;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Validation of what people type: email, password, names.
    /// </summary>
    public static class InputRules
    {
        /// <summary>
        /// Minimum password length (as the Admiral).
        /// </summary>
        public const int MinimumPasswordLength = 8;

        private static readonly Regex _Email = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        /// <summary>
        /// Normalize and check an email.
        /// </summary>
        /// <param name="email">Email.</param>
        /// <returns>Lowercased, trimmed email.</returns>
        /// <exception cref="OnboardingException">400 when it is not an email address.</exception>
        public static string Email(string? email)
        {
            string value = (email ?? "").Trim().ToLowerInvariant();
            if (value.Length == 0 || value.Length > 254 || !_Email.IsMatch(value)) throw OnboardingException.BadRequest("Enter a valid email address.");
            return value;
        }

        /// <summary>
        /// Check a new password: at least 8 characters and not the Admiral's default password.
        /// </summary>
        /// <param name="password">Password.</param>
        /// <param name="field">Field name for the message.</param>
        /// <returns>The password.</returns>
        /// <exception cref="OnboardingException">400 when it is too weak.</exception>
        public static string NewPassword(string? password, string field = "Password")
        {
            if (password == null || password.Length < MinimumPasswordLength) throw OnboardingException.BadRequest(field + " must be at least " + MinimumPasswordLength + " characters.");
            if (password.Length > 256) throw OnboardingException.BadRequest(field + " must be at most 256 characters.");
            if (String.Equals(password, "password", StringComparison.Ordinal)) throw OnboardingException.BadRequest(field + " must not be the default password.");
            return password;
        }

        /// <summary>
        /// Check required text and trim it.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <param name="field">Field name.</param>
        /// <param name="maxLength">Maximum length.</param>
        /// <returns>Trimmed value.</returns>
        /// <exception cref="OnboardingException">400 when empty or too long.</exception>
        public static string Required(string? value, string field, int maxLength)
        {
            string trimmed = (value ?? "").Trim();
            if (trimmed.Length == 0) throw OnboardingException.BadRequest(field + " is required.");
            if (trimmed.Length > maxLength) throw OnboardingException.BadRequest(field + " must be at most " + maxLength + " characters.");
            return trimmed;
        }

        /// <summary>
        /// Trim optional text and check its length.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <param name="field">Field name.</param>
        /// <param name="maxLength">Maximum length.</param>
        /// <returns>Trimmed value or null.</returns>
        /// <exception cref="OnboardingException">400 when too long.</exception>
        public static string? Optional(string? value, string field, int maxLength)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            string trimmed = value.Trim();
            if (trimmed.Length > maxLength) throw OnboardingException.BadRequest(field + " must be at most " + maxLength + " characters.");
            return trimmed;
        }
    }
}
