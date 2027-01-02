namespace Armada.Core.Protocol
{
    using System;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Antigravity's model groups. One account has a five-hour and a weekly limit for the Gemini models and another pair for
    /// the Claude and GPT models, so a limit says nothing about a captain whose model is in the other group. The group of a
    /// window is kept in <see cref="UsageWindow.Scope"/> as <see cref="ScopePrefix"/> and the group key. Windows of every
    /// other runtime have no such scope, and nothing here changes how they apply. Pure and thread safe.
    /// </summary>
    public static class AntigravityModelGroups
    {
        #region Public-Members

        /// <summary>Start of the scope of a window that belongs to a model group.</summary>
        public const string ScopePrefix = "model-group:";

        /// <summary>Key of the Gemini group, as in the limit ids <c>gemini-weekly</c> and <c>gemini-5h</c>.</summary>
        public const string Gemini = "gemini";

        /// <summary>Key of the Claude and GPT group, as in the limit ids <c>3p-weekly</c> and <c>3p-5h</c>.</summary>
        public const string ClaudeAndGpt = "3p";

        #endregion

        #region Public-Methods

        /// <summary>
        /// The group key of a window, or null for a window that belongs to no model group.
        /// </summary>
        /// <param name="window">Window.</param>
        /// <returns>The key, or null.</returns>
        /// <exception cref="ArgumentNullException">window is null.</exception>
        public static string? Of(UsageWindow window)
        {
            ArgumentNullException.ThrowIfNull(window);
            string? scope = window.Scope;
            if (scope == null || !scope.StartsWith(ScopePrefix, StringComparison.Ordinal) || scope.Length == ScopePrefix.Length) return null;
            return scope.Substring(ScopePrefix.Length);
        }

        /// <summary>
        /// The group a model draws on, or null when no model is known or its family is in neither group.
        /// </summary>
        /// <param name="model">Model name, or null.</param>
        /// <returns>The key, or null.</returns>
        public static string? OfModel(string? model)
        {
            switch (ModelFamily.FromModel(model))
            {
                case "gemini": return Gemini;
                case "claude":
                case "gpt": return ClaudeAndGpt;
                default: return null;
            }
        }

        /// <summary>
        /// Whether a window limits a captain that runs <paramref name="model"/>. A window without a group always does. A
        /// group window does when the model is in the group, and also when the model's group is not known: every group then
        /// counts, so the captain is judged by the tightest one.
        /// </summary>
        /// <param name="window">Window.</param>
        /// <param name="model">The captain's model, or null.</param>
        /// <returns>True when the window applies.</returns>
        /// <exception cref="ArgumentNullException">window is null.</exception>
        public static bool Applies(UsageWindow window, string? model)
        {
            string? group = Of(window);
            if (group == null) return true;
            string? wanted = OfModel(model);
            return wanted == null || String.Equals(group, wanted, StringComparison.Ordinal);
        }

        /// <summary>
        /// The name people see for a group, as <c>agy usage</c> names it.
        /// </summary>
        /// <param name="group">Group key.</param>
        /// <returns>The name, or the key itself for a group this version does not know.</returns>
        /// <exception cref="ArgumentNullException">group is null.</exception>
        public static string DisplayName(string group)
        {
            ArgumentNullException.ThrowIfNull(group);
            switch (group)
            {
                case Gemini: return "Gemini Models";
                case ClaudeAndGpt: return "Claude and GPT models";
                default: return group;
            }
        }

        #endregion
    }
}
