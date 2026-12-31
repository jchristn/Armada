namespace Test.Shared.Suites.Services
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What one duty must do, written down from the built-in employee it replaces as 1.8.0 behaved. Long texts are pinned by
    /// their SHA-256.
    /// </summary>
    public sealed class DutyExpectation
    {
        /// <summary>The duty.</summary>
        public DutyEnum Duty { get; init; } = DutyEnum.General;

        /// <summary>The 1.8.0 employee, or a custom name for General.</summary>
        public string EmployeeName { get; init; } = String.Empty;

        /// <summary>SHA-256 of the output contract.</summary>
        public string ContractSha256 { get; init; } = String.Empty;

        /// <summary>Required sections, joined by a bar.</summary>
        public string Sections { get; init; } = String.Empty;

        /// <summary>SHA-256 of the role summary.</summary>
        public string RoleSummarySha256 { get; init; } = String.Empty;

        /// <summary>SHA-256 of the prompt used when no template resolves.</summary>
        public string FallbackPromptSha256 { get; init; } = String.Empty;

        /// <summary>SHA-256 of the Worker envelope section for an envelope of three files.</summary>
        public string EnvelopeSha256 { get; init; } = "3ee6dca734f43d6499a07a8997546033410d96452cea40339faeec46a4f5d2f0";

        /// <summary>Tools shown beside the four common ones, joined by a comma.</summary>
        public string OwnTools { get; init; } = String.Empty;

        /// <summary>What the stage submits, or null.</summary>
        public StageSubmissionKindEnum? Submits { get; init; } = null;

        /// <summary>The recovery kind.</summary>
        public RecoveryDutyKindEnum Recovery { get; init; } = RecoveryDutyKindEnum.Work;

        /// <summary>The conventional prompt template.</summary>
        public string Template { get; init; } = String.Empty;

        /// <summary>
        /// The template the employee's name alone gives, or null when it is <see cref="Template"/>. The convention splits words
        /// at capitals, so "DevOps" gives "dev_ops"; the row's template counts for every stage of the duty.
        /// </summary>
        public string? TemplateOfName { get; init; } = null;

        /// <summary>Whether it verifies the work of others.</summary>
        public bool Verifies { get; init; } = false;

        /// <summary>Whether it reviews, plans or records instead of changing code.</summary>
        public bool ReviewsOrPlans { get; init; } = false;

        /// <summary>Whether it can report blocked.</summary>
        public bool CanReportBlocked { get; init; } = false;

        /// <summary>Whether it ends with the completion line.</summary>
        public bool EndsWithCompletionLine { get; init; } = true;

        /// <summary>Whether commits prove its work.</summary>
        public bool ProvenByRepository { get; init; } = false;

        /// <summary>Whether it reads the prior stage by reference.</summary>
        public bool ReadsByReference { get; init; } = false;

        /// <summary>Whether a model profile's file limit applies to it.</summary>
        public bool HasFileLimit { get; init; } = true;

        /// <summary>
        /// The workspaces its missions may run in, in the order of preference.
        /// </summary>
        public string Workspaces { get; init; } = "Dock,Scratch,None";

        /// <summary>
        /// Whether the duty runs as turns of the employee's own (Manage, Converse) rather than as missions.
        /// </summary>
        public bool RunsAsTurn { get; set; } = false;

        /// <summary>
        /// The other duty the employee's name implies, or null when it implies this one.
        /// </summary>
        public DutyEnum? ImpliedByName { get; init; } = null;
    }
}
