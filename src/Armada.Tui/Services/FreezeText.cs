namespace Armada.Tui.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What a freeze covers, in words. Thread-safe (stateless).
    /// </summary>
    public static class FreezeText
    {
        #region Public-Methods

        /// <summary>
        /// What a freeze holds, in one short phrase.
        /// </summary>
        /// <param name="loc">Localizer, or null for English.</param>
        /// <param name="scope">Scope.</param>
        /// <param name="name">Name or id of the employee or lineage, or null.</param>
        /// <returns>Phrase.</returns>
        public static string Scope(ITextLocalizer? loc, FreezeScopeEnum scope, string? name)
        {
            switch (scope)
            {
                case FreezeScopeEnum.Employee: return Say(loc, "One employee") + Suffix(name);
                case FreezeScopeEnum.Subtree: return Say(loc, "An employee and everyone below it") + Suffix(name);
                case FreezeScopeEnum.Lineage: return Say(loc, "One lineage") + Suffix(name);
                case FreezeScopeEnum.Server: return Say(loc, "The whole server");
                default: return Say(loc, "All work");
            }
        }

        /// <summary>
        /// The status line: nothing, all work, or how many freezes hold something.
        /// </summary>
        /// <param name="loc">Localizer, or null for English.</param>
        /// <param name="active">Active freezes.</param>
        /// <param name="total">How many are active, which can be more than were read.</param>
        /// <returns>Text in brackets, or empty.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="active"/> is null.</exception>
        public static string Status(ITextLocalizer? loc, IReadOnlyList<Freeze> active, long total)
        {
            ArgumentNullException.ThrowIfNull(active);
            if (active.Count == 0) return "";
            bool everything = active.Any(f => f.Scope == FreezeScopeEnum.Tenant || f.Scope == FreezeScopeEnum.Server);
            return "[" + Say(loc, "Frozen") + ": " + (everything ? Say(loc, "All work") : Math.Max(total, active.Count).ToString(CultureInfo.InvariantCulture)) + "]";
        }

        /// <summary>
        /// Whether a freeze is known to hold an employee: it covers all work, or names that employee.
        /// </summary>
        /// <param name="freeze">Freeze.</param>
        /// <param name="employeeId">Employee id, or null.</param>
        /// <returns>True when it does.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="freeze"/> is null.</exception>
        public static bool Covers(Freeze freeze, string? employeeId)
        {
            ArgumentNullException.ThrowIfNull(freeze);
            if (freeze.Scope == FreezeScopeEnum.Tenant || freeze.Scope == FreezeScopeEnum.Server) return true;
            return freeze.Scope != FreezeScopeEnum.Lineage && employeeId != null && String.Equals(freeze.ScopeId, employeeId, StringComparison.Ordinal);
        }

        #endregion

        #region Private-Methods

        private static string Say(ITextLocalizer? loc, string text)
        {
            return loc != null ? loc.T(text) : text;
        }

        private static string Suffix(string? name)
        {
            return String.IsNullOrEmpty(name) ? "" : ": " + name;
        }

        #endregion
    }
}
