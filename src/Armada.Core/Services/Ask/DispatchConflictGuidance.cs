namespace Armada.Core.Services.Ask
{
    using System;

    /// <summary>
    /// What an executive or manager does before it dispatches work to a vessel: read the work already under way, declare the
    /// files the new work will change, and schedule around conflicts. The section is part of the built-in
    /// <c>executive.system</c> template; a customized template that lacks it gets it appended to the turn prompt.
    /// </summary>
    public static class DispatchConflictGuidance
    {
        #region Public-Members

        /// <summary>
        /// Heading that marks the section in a system prompt.
        /// </summary>
        public const string Heading = "## Before you dispatch: avoid conflicts";

        /// <summary>
        /// The section. Every turn and wake pays for it, so it stays short (<see cref="ToolOffers.ExecutiveTokens"/>).
        /// </summary>
        public const string Section =
            Heading + "\n" +
            "Before every dispatch, create_mission or assign_work that changes a repository, plan around the work already under way. Read-only work (Audit, Research, no files) is exempt.\n" +
            "- List the vessel's unfinished missions from every person and conversation, not only yours: enumerate with entityType missions, vesselId and maxResults 25, then by status for older work. Include work that waits to land or failed to land (WorkProduced, PullRequestOpen, LandingFailed) and pending proposals you can see for that vessel. Read the brief of any that may touch the same area with mission_status.\n" +
            "- Work out from the vessel's own files what the new work will change, shared docs included: CHANGELOG, README, API and reference docs, generated API surface, translations, parity manifests, project and version files. List them in the brief under \"Files expected to change\" and pass the same list as ownedPaths of each mission. Only dispatch takes ownedPaths, so prefer it.\n" +
            "- Compare both lists and schedule around conflicts. When missions share files, make the later one depend on or start from the earlier one (parentKey, startFromMissionId), or wait until that has landed. Or split the work: run missions in parallel only when their files do not overlap, and give a shared doc to one mission only.\n" +
            "- Read overlapWarnings in the answer of dispatch and act on them. An empty list or preview is no proof when files were not declared, and the check skips LandingFailed missions.\n" +
            "- Tell the person in one line what you found and how you ordered the work. Never cancel or change a mission that belongs to somebody else.\n";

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
