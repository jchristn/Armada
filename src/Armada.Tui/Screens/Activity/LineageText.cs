namespace Armada.Tui.Screens.Activity
{
    using System;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;

    /// <summary>
    /// The words of a lineage: all work that came from one request. English, for translation. Thread-safe (stateless).
    /// </summary>
    public static class LineageText
    {
        #region Public-Methods

        /// <summary>
        /// What started it.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>Label.</returns>
        public static string Root(LineageRootKindEnum kind)
        {
            switch (kind)
            {
                case LineageRootKindEnum.Person: return "A person";
                case LineageRootKindEnum.Objective: return "An objective";
                case LineageRootKindEnum.Schedule: return "A schedule";
                case LineageRootKindEnum.Trigger: return "A trigger";
                case LineageRootKindEnum.Release: return "A release";
                default: return "Another organization";
            }
        }

        /// <summary>
        /// The name of a lineage: what was asked, or what started it when no mission came of it.
        /// </summary>
        /// <param name="words">Translations.</param>
        /// <param name="lineage">Lineage.</param>
        /// <returns>The name, translated.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Title(LocalizationService words, Lineage lineage)
        {
            if (words == null) throw new ArgumentNullException(nameof(words));
            if (lineage == null) throw new ArgumentNullException(nameof(lineage));
            return String.IsNullOrEmpty(lineage.Title) ? words.T(Root(lineage.RootKind)) : lineage.Title;
        }

        #endregion
    }
}
