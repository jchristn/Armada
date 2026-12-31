namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What one duty means: what the stage must produce, what it may see and how it recovers. Rows are kept in
    /// <see cref="Armada.Core.Services.DutyCatalog"/>.
    /// </summary>
    public sealed class DutyDefinition
    {
        /// <summary>
        /// The duty this row describes.
        /// </summary>
        public DutyEnum Duty { get; }

        /// <summary>
        /// Name of the built-in employee that holds the duty, or null when no built-in employee does. For display and
        /// seeding only.
        /// </summary>
        public string? BuiltInEmployeeName { get; init; } = null;

        /// <summary>
        /// The name the built-in employee had in 1.x and before the company structure, or null when it had none. Pipelines,
        /// missions and people may still name it, and the name keeps finding the employee.
        /// </summary>
        public string? PreviousBuiltInEmployeeName { get; init; } = null;

        /// <summary>
        /// Prompt template of the duty, or null when the template follows the employee's own name.
        /// </summary>
        public string? PromptTemplateName { get; init; } = null;

        /// <summary>
        /// Whether a mission that names the built-in employee, and no duty, has this one. Unset, the duty its name stands for.
        /// A pipeline stage, and the employee's earlier name, are not affected.
        /// </summary>
        public bool TakesMissionsByName { get; init; } = false;

        /// <summary>
        /// Whether an employee of the tenant's own with the duty comes before the built-in one, also for work a person
        /// dispatches, and work that finds neither is refused. Set for the duties that had no built-in employee through 2.1.
        /// </summary>
        public bool OwnEmployeeFirst { get; init; } = false;

        /// <summary>
        /// Whether the built-in employee got its name after 2.1, when a tenant may have had an employee of its own by it. The
        /// name alone then records no duty: the employee it finds says what the work is.
        /// </summary>
        public bool NameWasFree { get; init; } = false;

        /// <summary>
        /// Whether instructions written for another duty never reach a stage of this one, nor its own a stage of another. See
        /// <see cref="Armada.Core.Services.DutyPrompts"/>.
        /// </summary>
        public bool KeepsPromptApart { get; init; } = false;

        /// <summary>
        /// Whether a result written as text fails without the <see cref="RequiredSections"/>. One that comes through the submit
        /// tool is always checked.
        /// </summary>
        public bool ChecksSectionsInText { get; init; } = false;

        /// <summary>
        /// Prompt used when no template resolves.
        /// </summary>
        public string FallbackPrompt { get; init; } = "You are an Armada captain executing a mission. Follow these instructions carefully.";

        /// <summary>
        /// The output contract: what the stage submits, or null when the duty has no contract.
        /// </summary>
        public StageSubmissionKindEnum? OutputContract { get; init; } = null;

        /// <summary>
        /// Report sections the output must contain before its final line, in order, without the leading hashes.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public IReadOnlyList<string> RequiredSections { get; init; } = Array.Empty<string>();

        /// <summary>
        /// Armada MCP tools the stage is shown up front, in a stable order, its submit tool included.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public IReadOnlyList<string> ToolScope { get; init; } = Array.Empty<string>();

        /// <summary>
        /// The kind of stage a recovery decision sees.
        /// </summary>
        public RecoveryDutyKindEnum RecoveryKind { get; init; } = RecoveryDutyKindEnum.Work;

        /// <summary>
        /// Whether the duty verifies the work of others. Its captain may not be the author of the work, and the strength
        /// rule applies to it.
        /// </summary>
        public bool Verifies { get; init; } = false;

        /// <summary>
        /// Whether the work changes code or documents, so that a fleet action that asks for the duty and names no employee keeps
        /// the review stages of the vessel's default pipeline.
        /// </summary>
        public bool KeepsDefaultReview { get; init; } = false;

        /// <summary>
        /// Whether the stage can end blocked, sending a product defect back to the stage that built it.
        /// </summary>
        public bool CanReportBlocked { get; init; } = false;

        /// <summary>
        /// Whether the output must end with the completion line.
        /// </summary>
        public bool EndsWithCompletionLine { get; init; } = true;

        /// <summary>
        /// Whether commits on the dock branch prove the work even when the completion line is missing.
        /// </summary>
        public bool ProvenByRepository { get; init; } = false;

        /// <summary>
        /// Whether a captain that can read files is given the prior stage by reference instead of packed into its prompt.
        /// </summary>
        public bool ReadsPriorStageByReference { get; init; } = false;

        /// <summary>
        /// Workspace kinds the duty accepts. A duty that runs as a mission takes every kind (AG-6.7); one that runs as a
        /// turn takes None.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public IReadOnlyList<WorkspaceKindEnum> WorkspaceKinds { get; init; } = Enum.GetValues<WorkspaceKindEnum>().ToList().AsReadOnly();

        /// <summary>
        /// Whether the duty runs as a mission or as a turn.
        /// </summary>
        public DutyRunKindEnum RunsAs { get; init; } = DutyRunKindEnum.Mission;

        /// <summary>
        /// Whether the result is a plan or a verdict, which changes nothing in the repository.
        /// </summary>
        public bool ProducesPlanOrVerdict
        {
            get { return OutputContract == StageSubmissionKindEnum.Plan || OutputContract == StageSubmissionKindEnum.Verdict; }
        }

        /// <summary>
        /// Whether the duty reviews, plans, records, releases or operates rather than changing code. Such a stage is not
        /// stage-checked, and files it leaves untracked in its dock are scratch, not work.
        /// </summary>
        public bool ReviewsOrPlans
        {
            get { return RecoveryKind != RecoveryDutyKindEnum.Work; }
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="duty">The duty this row describes.</param>
        public DutyDefinition(DutyEnum duty)
        {
            Duty = duty;
        }
    }
}
