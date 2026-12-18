namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using System.Text.RegularExpressions;

    /// <summary>
    /// The handle of an employee (AG-3.10): a short name made of lowercase letters, digits and hyphens, unique in its tenant
    /// and kept through a rename. Its Agent Card's address, the CLI and any tool named for the employee use it.
    /// </summary>
    public static class EmployeeHandles
    {
        #region Public-Members

        /// <summary>
        /// The longest handle.
        /// </summary>
        public const int MaxLength = 48;

        /// <summary>
        /// What a handle looks like, for messages.
        /// </summary>
        public const string Shape = "lowercase letters, digits and single hyphens, starting with a letter, at most 48 characters";

        #endregion

        #region Private-Members

        private static readonly Regex _Valid = new Regex("^[a-z](?:[a-z0-9]|-(?=[a-z0-9])){0,47}$", RegexOptions.CultureInvariant);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a text is a well formed handle.
        /// </summary>
        /// <param name="handle">Candidate.</param>
        /// <returns>True when it is one.</returns>
        public static bool IsValid(string? handle)
        {
            return !String.IsNullOrEmpty(handle) && _Valid.IsMatch(handle);
        }

        /// <summary>
        /// The handle a name suggests: lowercase, with every run of other characters made one hyphen.
        /// </summary>
        /// <param name="name">Employee name.</param>
        /// <returns>A well formed handle; "employee" when the name has no letter or digit.</returns>
        public static string FromName(string? name)
        {
            StringBuilder builder = new StringBuilder();
            bool hyphen = false;
            foreach (char c in (name ?? String.Empty).Normalize(NormalizationForm.FormD))
            {
                char lower = Char.ToLowerInvariant(c);
                if ((lower >= 'a' && lower <= 'z') || (lower >= '0' && lower <= '9'))
                {
                    if (hyphen && builder.Length > 0) builder.Append('-');
                    builder.Append(lower);
                    hyphen = false;
                }
                else if (Char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
                {
                    hyphen = true;
                }
            }

            string handle = builder.ToString();
            if (handle.Length > 0 && !(handle[0] >= 'a' && handle[0] <= 'z')) handle = "e-" + handle;
            if (handle.Length == 0) handle = "employee";
            if (handle.Length > MaxLength) handle = handle.Substring(0, MaxLength).TrimEnd('-');
            return handle;
        }

        /// <summary>
        /// The first handle from a base that is not taken: the base itself, then the base with -2, -3 and so on.
        /// </summary>
        /// <param name="baseHandle">Wanted handle.</param>
        /// <param name="taken">Handles in use in the tenant.</param>
        /// <returns>A free handle.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string FirstFree(string baseHandle, ISet<string> taken)
        {
            ArgumentNullException.ThrowIfNull(baseHandle);
            ArgumentNullException.ThrowIfNull(taken);
            if (!taken.Contains(baseHandle)) return baseHandle;
            for (int n = 2; ; n++)
            {
                string suffix = "-" + n;
                string stem = baseHandle.Length + suffix.Length > MaxLength ? baseHandle.Substring(0, MaxLength - suffix.Length).TrimEnd('-') : baseHandle;
                string candidate = stem + suffix;
                if (!taken.Contains(candidate)) return candidate;
            }
        }

        #endregion
    }
}
