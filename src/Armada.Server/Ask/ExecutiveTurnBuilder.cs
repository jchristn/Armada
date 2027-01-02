namespace Armada.Server.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Localization;
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Writes what an executive reads in a turn: the <c>executive.system</c> text, its own instructions, the organization
    /// section, the conversation focus, the summary and the history.
    /// </summary>
    public sealed class ExecutiveTurnBuilder
    {
        #region Public-Members

        /// <summary>
        /// Instructions appended to the system prompt of every conversation turn.
        /// </summary>
        public const string ConversationInstructions =
            "You are answering in a conversation in Armada. Use Armada's MCP tools (server \"armada\") to look things up and to start work. "
            + "When the user asks for changes or other work on a repository, strongly prefer missions (dispatch or create_mission) over doing the work yourself. "
            + "Read-only tools run at once. So does a tool that changes state when your authority covers it, so just call it; otherwise it becomes a proposal that the user approves or denies. "
            + "When a result says \"Proposed as aap_...\", do not retry; say briefly what you proposed and that it waits for approval. "
            + "Whenever you offer the person choices, need a yes or no or a decision before you go on, or they ask for multiple choice, call ask_user: do not write the options as text, mark the one you recommend, then end your turn. Put all the questions you need into one call: the person sees them one at a time. "
            + "Without ask_user, ask one question as text, with its options as a numbered list, then end your turn. Ask the next one after the answer. "
            + "Work started here is tracked, and an approval, a denial or an answer to ask_user starts your turn: never poll or schedule a wake for these. "
            + "To use a vault secret, call get_secret (through call_read_tool if unlisted). Never repeat the value; if refused, say what to change. "
            + "You do nothing between turns. Never promise to look later without calling schedule_wake, which wakes you here once, then. Keep answers short and concrete.";

        /// <summary>
        /// Instructions of a report turn, after the results of the finished work.
        /// </summary>
        public const string ReportInstructions =
            "Tell the user the outcome in two to four sentences: lead with the result (for example how many tests passed, what failed and why, or where the change landed). "
            + "Suggest one next step only if something failed. Do not start new work or propose actions; use a read-only tool only if you need one more detail.";

        /// <summary>
        /// Instructions of a report turn of an employee that manages: the result is a step of its own work, so it goes on.
        /// </summary>
        public const string ReportInstructionsManager =
            "You gave this work out, so go on with what it was for, as your instructions say. If other parts of the same work still run, say so in one sentence and stop: you are told when they end. "
            + "If all of it is in, take the next step now, such as asking the employee about a point with consult_employee, drafting a reply, filing a report or giving out what comes next. "
            + "Do not give out the same work again, and do not file or say again what you already did. If nothing is left to do, tell the outcome in two to four sentences, the result first.";

        /// <summary>
        /// Memory settings, which size the pinned notes section. Never null; setting null restores the defaults.
        /// </summary>
        public MemorySettings Memory
        {
            get => _Memory;
            set => _Memory = value ?? new MemorySettings();
        }

        /// <summary>
        /// The desks the organization section is written from (AG-5.4), or null to build each desk for the turn.
        /// </summary>
        public DeskService? Desks { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly string _Header = "[ExecutiveTurnBuilder] ";
        private MemorySettings _Memory = new MemorySettings();
        private readonly DatabaseDriver _Database;
        private readonly IPromptTemplateService? _Templates;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="templates">Prompt templates (executive.system); may be null.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when database or logging is null.</exception>
        public ExecutiveTurnBuilder(DatabaseDriver database, IPromptTemplateService? templates, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Templates = templates;
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Write the prompt of a turn.
        /// </summary>
        /// <param name="turn">The turn; its revision says which instructions apply.</param>
        /// <param name="conversation">Conversation.</param>
        /// <param name="captain">Captain that answers.</param>
        /// <param name="history">Messages to show, oldest first.</param>
        /// <param name="note">What Armada tells the executive after the history, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The prompt.</returns>
        /// <exception cref="ArgumentNullException">Thrown when turn, conversation or history is null.</exception>
        public async Task<string> BuildAsync(Turn turn, Conversation conversation, Captain captain, List<ConversationMessage> history, string? note, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(turn);
            ArgumentNullException.ThrowIfNull(conversation);
            ArgumentNullException.ThrowIfNull(history);
            Employee? executive = String.IsNullOrEmpty(turn.EmployeeId) ? null : await _Database.Employees.ReadAsync(turn.EmployeeId, token).ConfigureAwait(false);
            EmployeeRevision? revision = String.IsNullOrEmpty(turn.RevisionId) ? null : await _Database.EmployeeRevisions.ReadAsync(turn.TenantId, turn.RevisionId, token).ConfigureAwait(false);
            string templateName = revision?.Definition.PromptTemplateName ?? executive?.PromptTemplateName ?? EmployeeSeedService.ExecutiveTemplateName;
            string? own = revision?.Definition.PromptTemplateContent;
            if (String.IsNullOrWhiteSpace(own)) own = await TemplateAsync(templateName, token).ConfigureAwait(false);

            // The built-in executive's template is the system text itself; any other is what the executive adds to it.
            bool isSystem = String.Equals(templateName, EmployeeSeedService.ExecutiveTemplateName, StringComparison.OrdinalIgnoreCase);
            string? system = isSystem ? own : await TemplateAsync(EmployeeSeedService.ExecutiveTemplateName, token).ConfigureAwait(false);
            // A wake brings the pinned notes in its own text, so they are not said twice.
            bool notesInNote = note != null && note.Contains(EmployeeNotesSection.PromptHeading, StringComparison.Ordinal);
            string notes = notesInNote ? "" : await NotesAsync(executive, token).ConfigureAwait(false);
            string prompt = BuildPrompt(conversation, captain, history, note, system, await BuildFocusAsync(conversation).ConfigureAwait(false),
                await PersonLocale.PromptLineForAsync(_Database, turn.UserId, token).ConfigureAwait(false),
                isSystem ? null : own, await OrganizationAsync(executive, token).ConfigureAwait(false) + notes, await SpeakersAsync(history, token).ConfigureAwait(false));
            await UntrustedInputRecorder.RecordConversationAsync(_Database, _Logging, turn.TenantId, conversation.Id, "prompt", UntrustedInputRecorder.SourcesOf(prompt), token).ConfigureAwait(false);
            return prompt;
        }

        /// <summary>
        /// The prompt of a turn that continues the harness session of the last one (AG-5.13): only the messages the session has
        /// not seen and Armada's note. The instructions, the organization, the pinned notes and the history are in the session.
        /// </summary>
        /// <param name="unseen">Messages the session has not seen, oldest first.</param>
        /// <param name="note">What Armada tells the executive, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The prompt.</returns>
        /// <exception cref="ArgumentNullException">Thrown when unseen is null.</exception>
        public async Task<string> BuildResumeAsync(List<ConversationMessage> unseen, string? note, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(unseen);
            return BuildResumePrompt(unseen, note, await SpeakersAsync(unseen, token).ConfigureAwait(false));
        }

        /// <summary>
        /// Opens every prompt of a continued session: the tool results of earlier turns are still in front of the model, and
        /// without this it answers from them after the records have changed.
        /// </summary>
        internal const string ResumeCaution = "Time has passed since your last reply, and others change Armada's records. Tool results from your earlier turns may be out of date: "
            + "before you state the status, number, priority or content of anything in Armada, read it again now.";

        /// <summary>
        /// Write the prompt of a turn that continues a harness session: the messages the session has not seen and Armada's note.
        /// </summary>
        /// <param name="unseen">Messages the session has not seen, oldest first.</param>
        /// <param name="note">What Armada tells the executive, or null.</param>
        /// <param name="speakers">Names of the people who speak, by user id, when there is more than one; else null.</param>
        /// <returns>The prompt.</returns>
        /// <exception cref="ArgumentNullException">Thrown when unseen is null.</exception>
        public static string BuildResumePrompt(List<ConversationMessage> unseen, string? note, IReadOnlyDictionary<string, string>? speakers = null)
        {
            ArgumentNullException.ThrowIfNull(unseen);
            StringBuilder builder = new StringBuilder();
            builder.AppendLine(ResumeCaution).AppendLine();
            builder.AppendLine("The conversation continues. New since your last reply:");
            foreach (ConversationMessage message in unseen)
            {
                if (String.IsNullOrWhiteSpace(message.ContentText)) continue;
                builder.AppendLine(Speaker(message, speakers) + ": " + Clip(message.ContentText.Trim(), 8000));
            }

            if (!String.IsNullOrWhiteSpace(note)) builder.AppendLine().AppendLine("Armada: " + note!.Trim());
            return builder.ToString().TrimEnd();
        }

        /// <summary>
        /// The note given to the captain in a report turn: the results of the finished work and
        /// <see cref="ReportInstructions"/>, or <see cref="ReportInstructionsManager"/>.
        /// </summary>
        /// <param name="snapshot">Final snapshot of the work.</param>
        /// <param name="result">Result of the work, or null.</param>
        /// <param name="employee">The employee whose work it is, or null.</param>
        /// <returns>The note.</returns>
        /// <exception cref="ArgumentNullException">Thrown when snapshot is null.</exception>
        public static string BuildReportNote(TrackedWorkSnapshot snapshot, AskWorkResult? result, Employee? employee = null)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("Work this conversation started has finished. Results:");
            builder.AppendLine(AskWorkOutcomeFormatter.FormatReportContext(snapshot, result));
            builder.AppendLine();
            builder.Append(GoesOn(employee) ? ReportInstructionsManager : ReportInstructions);
            return builder.ToString();
        }

        /// <summary>
        /// Whether the employee takes the next step itself when work it gave out ends: it manages, and it is not the built-in
        /// executive, which answers a person.
        /// </summary>
        /// <param name="employee">The employee, or null.</param>
        /// <returns>True when finished work is a step of its own.</returns>
        public static bool GoesOn(Employee? employee)
        {
            return employee != null && !employee.IsBuiltIn && employee.Duties.Contains(DutyEnum.Manage);
        }

        /// <summary>
        /// Build the prompt for a conversation turn: system prompt, conversation instructions, summary, recent history, and the new
        /// input (the latest user message or a server note).
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="captain">Captain.</param>
        /// <param name="history">Recent messages, oldest first (the last user message last when present).</param>
        /// <param name="note">Server note appended after the history (follow-up turns), or null.</param>
        /// <param name="systemPrompt">The executive.system text, or null.</param>
        /// <returns>The prompt.</returns>
        public static string BuildPrompt(Conversation conversation, Captain captain, List<ConversationMessage> history, string? note, string? systemPrompt)
        {
            return BuildPrompt(conversation, captain, history, note, systemPrompt, null);
        }

        /// <summary>
        /// Build the prompt for a conversation turn, including the conversation focus: the work this conversation started
        /// and the vessels involved, so follow-up questions such as "what's running?" can be scoped to them. The black
        /// box section (<see cref="AskBlackBoxGuidance.Section"/>), the dispatch conflict section
        /// (<see cref="DispatchConflictGuidance.Section"/>) and the section on who does the work (<see cref="ChooseWorkerGuidance.Section"/>) are appended to a system prompt that lacks them.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="captain">Captain.</param>
        /// <param name="history">Recent messages, oldest first (the last user message last when present).</param>
        /// <param name="note">Server note appended after the history (follow-up turns), or null.</param>
        /// <param name="systemPrompt">The executive.system text, or null.</param>
        /// <param name="focus">Conversation focus block (see <see cref="BuildFocusText"/>), or null when the conversation has started no work.</param>
        /// <param name="language">The line that names the language of the conversation's owner (<see cref="PersonLocale.PromptLine"/>), or null.</param>
        /// <param name="instructions">The executive's own instructions, or null.</param>
        /// <param name="organization">The organization section (<see cref="OrganizationSection"/>), or null.</param>
        /// <param name="speakers">Names of the people who speak, by user id, when there is more than one; else null.</param>
        /// <returns>The prompt.</returns>
        public static string BuildPrompt(Conversation conversation, Captain captain, List<ConversationMessage> history, string? note, string? systemPrompt, string? focus, string? language = null,
            string? instructions = null, string? organization = null, IReadOnlyDictionary<string, string>? speakers = null)
        {
            StringBuilder builder = new StringBuilder();
            // A customized executive.system template that predates the black box, the dispatch conflict or the worker guidance still gets it (appended once).
            builder.AppendLine(UntrustedContent.WithAskSection(ChooseWorkerGuidance.WithSection(DispatchConflictGuidance.WithSection(AskBlackBoxGuidance.WithSection(systemPrompt?.Trim()))))).AppendLine();
            if (!String.IsNullOrWhiteSpace(instructions)) builder.AppendLine(instructions.Trim()).AppendLine();
            if (captain != null && !String.IsNullOrWhiteSpace(captain.SystemInstructions)) builder.AppendLine(captain.SystemInstructions.Trim()).AppendLine();
            builder.AppendLine(ConversationInstructions).AppendLine();
            if (!String.IsNullOrWhiteSpace(language)) builder.AppendLine(language).AppendLine();

            if (!String.IsNullOrWhiteSpace(organization)) builder.AppendLine(organization.Trim()).AppendLine();
            if (!String.IsNullOrWhiteSpace(focus)) builder.AppendLine(focus!.Trim()).AppendLine();

            if (!String.IsNullOrWhiteSpace(conversation.SummaryText))
            {
                builder.AppendLine("Summary of the conversation so far:");
                builder.AppendLine(conversation.SummaryText!.Trim()).AppendLine();
            }

            if (history.Count > 0)
            {
                builder.AppendLine("Conversation:");
                foreach (ConversationMessage message in history)
                {
                    if (String.IsNullOrWhiteSpace(message.ContentText)) continue;
                    builder.AppendLine(Speaker(message, speakers) + ": " + Clip(message.ContentText.Trim(), 8000));
                }

                builder.AppendLine();
            }

            if (!String.IsNullOrWhiteSpace(note)) builder.AppendLine("Armada: " + note!.Trim());
            return builder.ToString().TrimEnd();
        }

        /// <summary>
        /// Render the conversation focus block from the work a conversation started (most recent first) and the
        /// vessels that work touched. Returns null when there is nothing to report.
        /// </summary>
        /// <param name="work">Tracked work, most recent first.</param>
        /// <param name="workVessels">Vessel display text per tracked work id (for example "TUIKit (vsl_...)"), may be empty.</param>
        /// <param name="vessels">Distinct vessels involved, most recent first, as display text.</param>
        /// <returns>The focus block, or null.</returns>
        public static string? BuildFocusText(List<TrackedWork> work, Dictionary<string, string> workVessels, List<string> vessels)
        {
            if (work == null || work.Count < 1) return null;
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("Conversation focus (work started in this conversation, most recent first):");
            foreach (TrackedWork item in work.Take(10))
            {
                string line = "- " + item.EntityType + " \"" + Clip(item.Title, 120) + "\" (" + item.EntityId + ")";
                if (workVessels != null && workVessels.TryGetValue(item.Id, out string? on) && !String.IsNullOrEmpty(on)) line += " on " + on;
                line += ": " + (String.IsNullOrEmpty(item.Status) ? item.State.ToString() : item.Status) + (item.State == TrackedWorkStateEnum.Active ? " (active)" : "");
                builder.AppendLine(line);
            }

            if (vessels != null && vessels.Count > 0)
                builder.AppendLine("Vessels this conversation is working with: " + String.Join(", ", vessels.Take(10)) + ".");
            builder.Append("Scope follow-up questions to this focus unless the user asks about the whole fleet (see Conversation scope).");
            return builder.ToString();
        }

        #endregion

        #region Private-Methods

        private async Task<string?> BuildFocusAsync(Conversation conversation)
        {
            try
            {
                List<TrackedWork> work = await _Database.TrackedWork.EnumerateByConversationAsync(conversation.TenantId!, conversation.Id).ConfigureAwait(false);
                if (work.Count < 1) return null;
                work = work.OrderByDescending(w => w.CreatedUtc).ToList();

                Dictionary<string, string> vesselNames = new Dictionary<string, string>(StringComparer.Ordinal);
                Dictionary<string, string> workVessels = new Dictionary<string, string>(StringComparer.Ordinal);
                List<string> ordered = new List<string>();

                foreach (TrackedWork item in work.Take(10))
                {
                    List<string> ids = new List<string>();
                    if (item.EntityType == TrackedEntityTypeEnum.Voyage)
                    {
                        List<Mission> missions = await _Database.Missions.EnumerateByVoyageAsync(conversation.TenantId!, item.EntityId).ConfigureAwait(false);
                        ids.AddRange(missions.Where(m => !String.IsNullOrEmpty(m.VesselId)).Select(m => m.VesselId!));
                    }
                    else if (item.EntityType == TrackedEntityTypeEnum.Mission)
                    {
                        Mission? mission = await _Database.Missions.ReadAsync(conversation.TenantId!, item.EntityId).ConfigureAwait(false);
                        if (mission != null && !String.IsNullOrEmpty(mission.VesselId)) ids.Add(mission.VesselId!);
                    }
                    else if (item.EntityType == TrackedEntityTypeEnum.FleetActionRun)
                    {
                        List<FleetActionRunTarget> targets = await _Database.FleetActionRunTargets.ReadAllByRunAsync(item.EntityId).ConfigureAwait(false);
                        ids.AddRange(targets.Where(t => String.Equals(t.TenantId, conversation.TenantId, StringComparison.Ordinal)).Select(t => t.VesselId));
                    }

                    List<string> labels = new List<string>();
                    foreach (string id in ids.Distinct(StringComparer.Ordinal).Take(10))
                    {
                        if (!vesselNames.TryGetValue(id, out string? label))
                        {
                            Vessel? vessel = await _Database.Vessels.ReadAsync(conversation.TenantId!, id).ConfigureAwait(false);
                            label = vessel != null ? vessel.Name + " (" + id + ")" : id;
                            vesselNames[id] = label;
                            ordered.Add(label);
                        }

                        labels.Add(label);
                    }

                    if (labels.Count > 0) workVessels[item.Id] = String.Join(", ", labels.Take(3)) + (labels.Count > 3 ? " and " + (labels.Count - 3) + " more" : "");
                }

                return BuildFocusText(work, workVessels, ordered);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Debug(_Header + "could not build conversation focus for conversation " + conversation.Id + ": " + ex.Message);
                return null;
            }
        }

        private async Task<string?> TemplateAsync(string name, CancellationToken token)
        {
            if (_Templates == null) return null;
            try
            {
                return (await _Templates.ResolveAsync(name, token).ConfigureAwait(false))?.Content;
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not read the prompt template " + name + ": " + ex.Message);
                return null;
            }
        }

        private async Task<string?> OrganizationAsync(Employee? executive, CancellationToken token)
        {
            if (executive == null) return null;
            try
            {
                return Desks != null
                    ? await OrganizationSection.BuildAsync(Desks, executive, token).ConfigureAwait(false)
                    : await OrganizationSection.BuildAsync(_Database, executive, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not write the organization section of " + executive.Id + ": " + ex.Message);
                return null;
            }
        }

        private async Task<string> NotesAsync(Employee? executive, CancellationToken token)
        {
            if (executive == null) return "";
            try
            {
                EmployeeMemoryService memory = new EmployeeMemoryService(_Database, _Memory, _Logging);
                return await EmployeeNotesSection.BuildAsync(memory, _Memory, executive.TenantId, executive.Id, PromptVariantEnum.Current, MemoryTelemetry.OriginTurn, token: token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not write the pinned notes of " + executive.Id + ": " + ex.Message);
                return "";
            }
        }

        private async Task<Dictionary<string, string>?> SpeakersAsync(List<ConversationMessage> history, CancellationToken token)
        {
            List<string> ids = history.Where(m => m.Role == ConversationMessageRoleEnum.User && !String.IsNullOrEmpty(m.UserId)).Select(m => m.UserId!).Distinct(StringComparer.Ordinal).ToList();
            if (ids.Count < 2) return null;
            Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string id in ids) names[id] = PersonName.Of(await _Database.Users.ReadByIdAsync(id, token).ConfigureAwait(false), id);
            return names;
        }

        private static string Speaker(ConversationMessage message, IReadOnlyDictionary<string, string>? speakers)
        {
            if (message.Role == ConversationMessageRoleEnum.Assistant) return "Assistant";
            if (message.Role != ConversationMessageRoleEnum.User) return "Armada";
            return speakers != null && message.UserId != null && speakers.TryGetValue(message.UserId, out string? name) ? "User " + name : "User";
        }

        private static string Clip(string? text, int max)
        {
            if (String.IsNullOrEmpty(text)) return String.Empty;
            return text.Length <= max ? text : text.Substring(0, max) + "...";
        }

        #endregion
    }
}
