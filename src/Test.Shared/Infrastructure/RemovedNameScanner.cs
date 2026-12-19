namespace Test.Shared.Infrastructure
{
    using System;
    using System.Linq;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Finds the names 2.0 removed in a line of product code: the persona surface, the persona fields of a captain, escalation
    /// where it meant the captain ladder (AG-1.15), and paging by page number (AG-1.19). Escalation rules keep their name.
    /// </summary>
    public static class RemovedNameScanner
    {
        private static readonly Regex _Word = new Regex(@"\w*(?i:persona)\w*", RegexOptions.Compiled);

        private static readonly Regex _Escalation = new Regex(
            @"\b(Escalation(Count|Ladder|Memory\w*|Choice)|EscalatedFrom\w+|ReworkEscalated|MaxEscalations|maxEscalations|EscalationsInARow|escalationsInARow|RerouteThenEscalate|MissionEscalat\w+|CaptainEscalation\w*"
            + @"|[Ee]scalateAfterResumes|[Ee]scalateOnOpenEndpointBreaker|escalationLadder|escalationCount|escalatedFrom\w+)\b|mission\.escalated|stage_escalated_for_time|--escalate-after-resumes",
            RegexOptions.Compiled);

        private static readonly Regex _PageNumber = new Regex(@"\b([Pp]ageNumber|[Tt]otalPages)\b|""[Pp]ageSize""|[?&]pageSize=|--page(-size)?\b", RegexOptions.Compiled);

        /// <summary>
        /// Where a page number is not Armada's paging: the pages a screen shows, the portal's own lists, and GitHub's pages.
        /// </summary>
        private static readonly string[] _PageNumberOwners = new[]
        {
            "Armada.Tui/",
            "Armada.Onboarding/",
            "Armada.Client/PageWindow.cs",
            "Armada.Client/ArmadaPaging.cs",
            "Armada.Core/Models/GitHubActionsSync",
            "Armada.Core/Services/GitHubIntegrationService.cs",
            "Armada.Server/Routes/CheckRunRoutes.cs"
        };

        /// <summary>
        /// Files that hold an old name because they read 1.x data, name what is gone, or run a shipped migration.
        /// </summary>
        private static readonly string[] _Readers = new[]
        {
            "Armada.Core/ApiSurface/RetiredSurface.cs",
            "Armada.Core/ApiSurface/ToolSuccessor.cs",
            "Armada.Core/Settings/SettingsNameMove.cs",
            "Armada.Server/Routes/RemovedRequestNames.cs",
            "Armada.Core/Services/UpgradeCheckService.cs",
            "Armada.Core/Services/Localization/UpgradeMessages.cs",
            "Armada.Core/Services/UpgradeCheckMoves.cs",
            "Armada.Core/Services/CaptainBlockedContract.cs",
            "Armada.Core/Services/PromptTemplatePlaceholders.cs",
            "Armada.Core/Models/UpgradeReport.cs",
            "Armada.Core/Models/UpgradeReportDetail.cs",
            "Armada.Core/Models/UpgradeMovedEmployee.cs",
            "Armada.Core/Enums/UpgradeFindingKindEnum.cs",
            "Armada.Tui/Routing/RetiredAddresses.cs"
        };

        /// <summary>
        /// The label of the stage metrics, which changes to duty with the dashboards that read it (AG-1.33).
        /// </summary>
        private static readonly string[] _MetricFiles = new[]
        {
            "Armada.Core/ArmadaMetrics.cs", "Armada.Core/Services/StageOutcomeMetrics.cs", "Armada.Core/Services/MissionWaitTracker.cs"
        };

        /// <summary>
        /// The removed name in a line, if any.
        /// </summary>
        /// <param name="file">Path below src.</param>
        /// <param name="code">Line of code without its comment.</param>
        /// <returns>The name, or null.</returns>
        /// <exception cref="ArgumentNullException">The file or the line is null.</exception>
        public static string? Find(string file, string code)
        {
            ArgumentNullException.ThrowIfNull(file);
            ArgumentNullException.ThrowIfNull(code);
            if (file.StartsWith("Armada.Core/Database/", StringComparison.Ordinal) || _Readers.Contains(file) || _MetricFiles.Contains(file)) return null;
            foreach (Match word in _Word.Matches(code))
            {
                string name = word.Value;
                if (name == "LegacyPersonaDuties" || name.Contains("ersonal", StringComparison.Ordinal) || name.Contains("mpersonat", StringComparison.Ordinal)) continue;
                return name;
            }
            Match escalation = _Escalation.Match(code);
            if (escalation.Success) return escalation.Value;
            if (_PageNumberOwners.Any(owner => file.StartsWith(owner, StringComparison.Ordinal))) return null;
            Match page = _PageNumber.Match(code);
            return page.Success ? page.Value : null;
        }
    }
}
