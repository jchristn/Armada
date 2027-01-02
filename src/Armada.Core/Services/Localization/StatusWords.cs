namespace Armada.Core.Services.Localization
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// The name of each mission status for the CLI and the terminal UI, in English, which is also the key in the translation
    /// catalog. The dashboard, the phone and VS Code hold the same table as <c>STATUS_WORDS</c> in
    /// <c>statusDescriptions.ts</c>; the suite <c>Services.StatusWords</c> compares the two. Colors and icons are not here:
    /// each client has its own.
    /// </summary>
    public static class StatusWords
    {
        #region Public-Members

        /// <summary>
        /// Every mission status, as the API writes it, with its name.
        /// </summary>
        public static IReadOnlyDictionary<string, string> Names { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [nameof(MissionStatusEnum.Pending)] = "Pending",
            [nameof(MissionStatusEnum.Assigned)] = "Starting",
            [nameof(MissionStatusEnum.InProgress)] = "Working",
            [nameof(MissionStatusEnum.WorkProduced)] = "Work produced",
            [nameof(MissionStatusEnum.PullRequestOpen)] = "Pull request open",
            [nameof(MissionStatusEnum.Testing)] = "Testing",
            [nameof(MissionStatusEnum.Review)] = "Waiting for review",
            [nameof(MissionStatusEnum.Complete)] = "Complete",
            [nameof(MissionStatusEnum.Failed)] = "Failed",
            [nameof(MissionStatusEnum.LandingFailed)] = "Landing failed",
            [nameof(MissionStatusEnum.Cancelled)] = "Cancelled",
            [nameof(MissionStatusEnum.Blocked)] = "Blocked",
            [nameof(MissionStatusEnum.Verifying)] = "Verifying",
            [nameof(MissionStatusEnum.WaitingForApproval)] = "Waiting for approval",
            [nameof(MissionStatusEnum.AwaitingAnswer)] = "Waiting for an answer",
            [nameof(MissionStatusEnum.AwaitingAmendment)] = "Waiting for a new plan"
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// The name of a status. Other kinds of work share the words: a voyage that is InProgress reads "Working" too.
        /// </summary>
        /// <param name="status">Status as the API writes it, or null.</param>
        /// <returns>The name, or the status itself when it has no name of its own; empty for null.</returns>
        public static string Name(string? status)
        {
            if (String.IsNullOrEmpty(status)) return "";
            return Names.TryGetValue(status, out string? name) ? name : status;
        }

        #endregion
    }
}
