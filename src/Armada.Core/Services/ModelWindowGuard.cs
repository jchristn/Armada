namespace Armada.Core.Services
{
    using System;
    using System.Globalization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Decides whether a model's context window can hold what a launch sends before the model has said a word. A harness that
    /// is started without room drops the start of its prompt or fails with an error of the provider, and neither says why.
    /// </summary>
    public static class ModelWindowGuard
    {
        #region Public-Members

        /// <summary>
        /// Tokens a launch leaves for the answer and the first tool results.
        /// </summary>
        public const long AnswerTokens = 2000;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Why a launch cannot fit, with what to change.
        /// </summary>
        /// <param name="captain">Captain.</param>
        /// <param name="windowTokens">Context window of its model, or null when it is unknown, which refuses nothing.</param>
        /// <param name="promptTokens">Estimated tokens of everything it is told.</param>
        /// <param name="toolTokens">Estimated tokens of the tools it is sent.</param>
        /// <returns>The refusal, or null when it fits.</returns>
        /// <exception cref="ArgumentNullException">Thrown when captain is null.</exception>
        public static string? Refusal(Captain captain, long? windowTokens, long promptTokens, long toolTokens)
        {
            ArgumentNullException.ThrowIfNull(captain);
            if (!windowTokens.HasValue || windowTokens.Value <= 0) return null;
            long needed = promptTokens + toolTokens + AnswerTokens;
            if (needed <= windowTokens.Value) return null;
            string where = captain.Runtime == AgentRuntimeEnum.Mux ? "the contextWindow of its Mux endpoint and of the model server behind it" : "the context window of its model endpoint and of the model server behind it";
            return "The model of captain " + captain.Name + " has a context window of " + Text(windowTokens.Value) + " tokens, and this work needs about " + Text(needed)
                + " (prompt " + Text(promptTokens) + ", tools " + Text(toolTokens) + ", answer " + Text(AnswerTokens) + "), so it was not started. "
                + "Raise " + where + " to " + Text(needed) + " or more, or give the work to a captain whose model has a larger window.";
        }

        #endregion

        #region Private-Methods

        private static string Text(long tokens)
        {
            return tokens.ToString("N0", CultureInfo.InvariantCulture);
        }

        #endregion
    }
}
