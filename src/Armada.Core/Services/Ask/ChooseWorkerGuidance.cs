namespace Armada.Core.Services.Ask
{
    using System;

    /// <summary>
    /// How an executive or manager chooses who does the work it dispatches. The section is part of the built-in
    /// <c>executive.system</c> template; a customized template that lacks it gets it appended to the turn prompt. The dispatch
    /// routing check (<see cref="Armada.Core.Services.Routing.DispatchRouter"/>) then only has to catch what was missed.
    /// </summary>
    public static class ChooseWorkerGuidance
    {
        #region Public-Members

        /// <summary>
        /// Heading that marks the section in a system prompt.
        /// </summary>
        public const string Heading = "## Choose who does the work";

        /// <summary>
        /// The section. Every turn and wake pays for it, so it stays short (<see cref="ToolOffers.ExecutiveTokens"/>).
        /// </summary>
        public const string Section =
            Heading + "\n" +
            "- Decide what kind of work it is and name its duty or employee on every dispatch; when unsure, use find_employees.\n" +
            "- Operate builds images, deploys and runs scripts. Never send work that changes no code to the Software Engineer.\n" +
            "- A duty or an employee alone is one stage: name a pipeline for code that needs a review.\n" +
            "- Split mixed work by duty. Start a versioned release as a release.\n" +
            "- Read Assigned and RoutingAdvice in the answer.\n";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a system prompt already carries the section.
        /// </summary>
        /// <param name="systemPrompt">System prompt, or null.</param>
        /// <returns>True when the heading is present.</returns>
        public static bool IsPresent(string? systemPrompt)
        {
            return !String.IsNullOrEmpty(systemPrompt) && systemPrompt.Contains(Heading, StringComparison.Ordinal);
        }

        /// <summary>
        /// The system prompt with the section appended when it lacks one (a customized executive.system template, or none at
        /// all).
        /// </summary>
        /// <param name="systemPrompt">System prompt, or null.</param>
        /// <returns>The system prompt with the section.</returns>
        public static string WithSection(string? systemPrompt)
        {
            if (IsPresent(systemPrompt)) return systemPrompt!;
            if (String.IsNullOrWhiteSpace(systemPrompt)) return Section.TrimEnd();
            return systemPrompt!.TrimEnd() + "\n\n" + Section.TrimEnd();
        }

        #endregion
    }
}
