namespace Armada.Core.Services.Untrusted
{
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// Every place where outside text enters a prompt or an agent's tool result (AG-2.28). <c>Services.UntrustedContent</c>
    /// sends hostile text through each one and fails when it arrives unwrapped, when a file uses
    /// <see cref="UntrustedContent"/> without being listed, and when a new prompt builder is neither listed nor excused.
    /// </summary>
    public static class UntrustedEntryPoints
    {
        #region Public-Members

        /// <summary>
        /// The entry points.
        /// </summary>
        public static IReadOnlyList<UntrustedEntryPoint> All { get; } = new List<UntrustedEntryPoint>
        {
            new UntrustedEntryPoint("mission.instructions", "Armada.Core/Services/MissionInstructionWriter.cs", UntrustedSourceEnum.GitHubIssue, "The title and body of an imported issue or pull request, quoted in a mission's title or description."),
            new UntrustedEntryPoint("mission.launch_prompt", "Armada.Core/Services/MissionPromptBuilder.cs", UntrustedSourceEnum.GitHubIssue, "The title of an imported issue or pull request, used as the mission's title."),
            new UntrustedEntryPoint("mission.resume_note", "Armada.Core/Services/AdmiralProcessExitHandler.cs", UntrustedSourceEnum.CommandOutput, "The output of the failed check that stopped the last attempt."),
            new UntrustedEntryPoint("mission.tier_up_note", "Armada.Core/Services/TierUpMemoryRenderer.cs", UntrustedSourceEnum.CaptainLog, "The end of the last attempt's output and the output of its failed check."),
            new UntrustedEntryPoint("mission.rescue_brief", "Armada.Core/Services/MissionRecoveryCoordinator.cs", UntrustedSourceEnum.CommandOutput, "The output of the failed check in the original mission's failure reason."),
            new UntrustedEntryPoint("conversation.vessel", "Armada.Server/Ask/ReadingDockPrompt.cs", UntrustedSourceEnum.GitHubIssue, "What a conversation on a vessel quotes from the imported backlog items it is about."),
            new UntrustedEntryPoint("fleet.categorization", "Armada.Core/Services/FleetCategorizationService.cs", UntrustedSourceEnum.RepositoryFile, "The start of each repository's README."),
            new UntrustedEntryPoint("blackbox.summary", "Armada.Core/BlackBox/ModelEndpointBlackBoxSummaryWriter.cs", UntrustedSourceEnum.BlackBoxEvidence, "The raw failure reason and exception message."),
            new UntrustedEntryPoint("blackbox.brief", "Armada.Core/BlackBox/BlackBoxBriefRenderer.cs", UntrustedSourceEnum.BlackBoxEvidence, "The raw failure reason, exception message, command output and git errors."),
            new UntrustedEntryPoint("ask.work_report", "Armada.Core/Services/Ask/AskWorkOutcomeFormatter.cs", UntrustedSourceEnum.CommandOutput, "The output of a failed check in a mission's failure reason, and the report of a Research or Triage mission that ended."),
            new UntrustedEntryPoint("mcp.results", "Armada.Server/Mcp/McpUntrustedOutput.cs", UntrustedSourceEnum.GitHubIssue, "Imported backlog items, check and merge test output, failure reasons and black box evidence that a tool answers with."),
            new UntrustedEntryPoint("mcp.mission_log", "Armada.Server/Mcp/Tools/McpMissionTools.cs", UntrustedSourceEnum.CaptainLog, "A mission's session log."),
            new UntrustedEntryPoint("mcp.artifact", "Armada.Server/Mcp/McpUntrustedOutput.cs", UntrustedSourceEnum.Artifact, "The text of an artifact a run or a person stored."),
            new UntrustedEntryPoint("mission.artifacts", "Armada.Core/Services/ArtifactBrief.cs", UntrustedSourceEnum.Artifact, "The names of the artifacts handed to a mission, which the run or person that stored each one chose."),
            new UntrustedEntryPoint("memory.pinned_notes", "Armada.Core/Services/EmployeeNotesSection.cs", UntrustedSourceEnum.MemoryNote, "A pinned note that came from untrusted content, in the pinned notes section of an employee's prompt."),
            new UntrustedEntryPoint("trigger.digest", "Armada.Core/Services/Triggers/TriggerDigest.cs", UntrustedSourceEnum.WebhookPayload, "What webhook, GitHub and event deliveries to a trigger say: the summary, title, link, labels and body an employee is woken with or a pipeline is dispatched with."),
            new UntrustedEntryPoint("wake.prompt", "Armada.Core/Services/WakePrompt.cs", UntrustedSourceEnum.CommandOutput, "What arrived for an employee since its last wake, and the note of the person who woke it."),
            new UntrustedEntryPoint("wake.chat_messages", "Armada.Core/Services/Chat/ChatWakePrompt.cs", UntrustedSourceEnum.ChatMessage, "What people wrote in a chat channel that the employee listens to, linked or not, with the names of their accounts."),
            new UntrustedEntryPoint("wake.trigger_note", "Armada.Core/Services/WakeScheduler.cs", UntrustedSourceEnum.WebhookPayload, "The note of a wake that a trigger asked for."),
            new UntrustedEntryPoint("mcp.captain_log", "Armada.Server/Mcp/Tools/McpCaptainTools.cs", UntrustedSourceEnum.CaptainLog, "A captain's current log."),
            new UntrustedEntryPoint("mission.handoff", "Armada.Core/Services/HandoffRenderer.cs", UntrustedSourceEnum.ResearchResult, "The result of an earlier Research or Triage stage, which repeats what it read outside."),
            new UntrustedEntryPoint("a2a.request_files", "Armada.Server/A2A/A2AFileParts.cs", UntrustedSourceEnum.Artifact, "The names of the files and the links that came with an A2A request."),
            new UntrustedEntryPoint("message.inbox", "Armada.Core/Services/AgentMessageService.cs", UntrustedSourceEnum.EmployeeMessage, "The subject and body of a message another employee or a person sent."),
            new UntrustedEntryPoint("consult.ticket", "Armada.Core/Services/ConsultService.cs", UntrustedSourceEnum.EmployeeMessage, "The late answer to a consult."),
            new UntrustedEntryPoint("mcp.contacts", "Armada.Server/Mcp/McpUntrustedOutput.cs", UntrustedSourceEnum.EmployeeMessage, "Questions, answers, subjects and bodies of consults and messages that a tool answers with."),
            new UntrustedEntryPoint("consult.question", "Armada.Server/Ask/ConsultTurns.cs", UntrustedSourceEnum.EmployeeMessage, "The question and references of a consult, in the prompt of the employee that answers."),
            new UntrustedEntryPoint("remote.result", "Armada.Core/Services/Remote/RemoteResultText.cs", UntrustedSourceEnum.RemoteEmployee, "What a remote employee's agent answers: the text and data of a task's result, which become a stage's output or a task's result.")
        };

        #endregion
    }
}
