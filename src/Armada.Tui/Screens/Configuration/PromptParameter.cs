namespace Armada.Tui.Screens.Configuration
{
    using System.Collections.Generic;

    /// <summary>
    /// A placeholder offered by the prompt template parameter palette (dashboard <c>PARAMETER_GROUPS</c> in
    /// <c>PromptTemplateDetail.tsx</c>).
    /// </summary>
    public class PromptParameter
    {
        #region Public-Members

        /// <summary>
        /// English group label ("Mission Context", "Vessel Context", "Captain Context", "Pipeline Context", "System").
        /// </summary>
        public string Group { get; }

        /// <summary>
        /// Placeholder text inserted into the template, for example <c>{MissionId}</c>.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// English description.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Every parameter in palette order.
        /// </summary>
        public static IReadOnlyList<PromptParameter> All { get; } = new List<PromptParameter>
        {
            new PromptParameter("Mission Context", "{MissionId}", "Mission identifier"),
            new PromptParameter("Mission Context", "{MissionTitle}", "Mission title"),
            new PromptParameter("Mission Context", "{MissionDescription}", "Full mission description"),
            new PromptParameter("Mission Context", "{MissionCommitInstruction}", "Commit instruction selected for the mission mode"),
            new PromptParameter("Mission Context", "{MissionPushInstruction}", "Push instruction selected for the landing mode"),
            new PromptParameter("Mission Context", "{MissionEmployee}", "Employee assigned to this mission"),
            new PromptParameter("Mission Context", "{Duty}", "Duty of this mission (for example Build or Judge)"),
            new PromptParameter("Mission Context", "{VoyageId}", "Parent voyage identifier"),
            new PromptParameter("Mission Context", "{BranchName}", "Git branch for this mission"),
            new PromptParameter("Mission Context", "{WorkspaceKind}", "Where this mission works: Dock, Scratch or None"),
            new PromptParameter("Vessel Context", "{VesselId}", "Vessel identifier"),
            new PromptParameter("Vessel Context", "{VesselName}", "Vessel display name"),
            new PromptParameter("Vessel Context", "{DefaultBranch}", "Default branch (e.g. main)"),
            new PromptParameter("Vessel Context", "{ProjectContext}", "User-supplied project description"),
            new PromptParameter("Vessel Context", "{StyleGuide}", "User-supplied style guide"),
            new PromptParameter("Vessel Context", "{ModelContext}", "Agent-accumulated context"),
            new PromptParameter("Vessel Context", "{FleetId}", "Parent fleet identifier"),
            new PromptParameter("Captain Context", "{CaptainId}", "Captain identifier"),
            new PromptParameter("Captain Context", "{CaptainName}", "Captain display name"),
            new PromptParameter("Captain Context", "{CaptainInstructions}", "User-supplied captain instructions"),
            new PromptParameter("Pipeline Context", "{EmployeePrompt}", "Resolved employee prompt text"),
            new PromptParameter("Pipeline Context", "{Diff}", "Diff from the prior pipeline stage"),
            new PromptParameter("Pipeline Context", "{PreviousStageOutput}", "Agent output from the prior pipeline stage"),
            new PromptParameter("Pipeline Context", "{SelectedPlaybooksMarkdown}", "Rendered content of the selected playbooks"),
            new PromptParameter("Pipeline Context", "{WorkerEnvelope}", "Worker eligibility envelope for the mission (empty when none)"),
            new PromptParameter("Pipeline Context", "{EmployeeDirectory}", "Colleagues of the mission's employee: manager, direct reports and pipeline peers (empty when none)"),
            new PromptParameter("Pipeline Context", "{EmployeeNotes}", "Pinned notes of the mission's employee, its team and its organization, sized by prompt variant (empty when none)"),
            new PromptParameter("Pipeline Context", "{ExistingClaudeMd}", "Contents of repo's existing CLAUDE.md"),
            new PromptParameter("Concurrency and Ownership", "{MaxParallelMissionsPerVoyage}", "Vessel's per-voyage mission limit (\"none\" when unlimited)"),
            new PromptParameter("Concurrency and Ownership", "{OwnedPaths}", "Files and directories this mission may change"),
            new PromptParameter("Concurrency and Ownership", "{ConcurrentSiblingPaths}", "Paths owned by missions that can run at the same time"),
            new PromptParameter("Concurrency and Ownership", "{ParentSummary}", "What the parent mission finished (empty without a parent)"),
            new PromptParameter("System", "{Timestamp}", "Current UTC timestamp")
        };

        /// <summary>
        /// Template categories offered by the dashboard (filter pills and the create form).
        /// </summary>
        public static IReadOnlyList<string> Categories { get; } = new List<string> { "mission", "employee", "structure", "commit", "landing", "agent", "import" };

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="group">English group label.</param>
        /// <param name="name">Placeholder.</param>
        /// <param name="description">English description.</param>
        public PromptParameter(string group, string name, string description)
        {
            Group = group ?? "";
            Name = name ?? "";
            Description = description ?? "";
        }

        #endregion
    }
}
