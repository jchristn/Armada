namespace Armada.Server.Mcp
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Untrusted;
    using Armada.Server.Mcp.Tools;

    /// <summary>
    /// Wraps the outside text in what Armada's MCP tools answer (AG-2.28): imported backlog items, check and merge test output,
    /// mission and captain logs, failure reasons and black box evidence. One decorator covers every tool that returns one of
    /// these types, so a new tool cannot forget it. REST answers are for people's clients and keep the plain text.
    /// </summary>
    public static class McpUntrustedOutput
    {
        #region Private-Members

        private static readonly JsonSerializerOptions _Readable = new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Decorate a registration delegate so each tool's result passes through <see cref="Guard"/>.
        /// </summary>
        /// <param name="register">Inner registration delegate.</param>
        /// <param name="onUntrusted">Told the tool and the labels of the blocks in an answer to a run, or null.</param>
        /// <returns>Wrapping delegate.</returns>
        /// <exception cref="ArgumentNullException">Thrown when register is null.</exception>
        public static RegisterToolDelegate Decorate(RegisterToolDelegate register, Func<string, List<string>, Task>? onUntrusted = null)
        {
            if (register == null) throw new ArgumentNullException(nameof(register));
            return (name, description, inputSchema, handler) =>
            {
                if (handler == null)
                {
                    register(name, description, inputSchema, handler!);
                    return;
                }

                Func<JsonElement?, Task<object>> guarded = async (JsonElement? args) =>
                {
                    object answer = Guard(await handler(args).ConfigureAwait(false));
                    if (onUntrusted == null || answer == null) return answer!;

                    // What a run reads decides later whether it may post outside without asking (AG-8.18).
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    if (String.IsNullOrEmpty(caller.MissionId) && String.IsNullOrEmpty(caller.ConversationId)) return answer;
                    List<string> sources = UntrustedInputRecorder.SourcesOf(answer as string ?? JsonSerializer.Serialize(answer, answer.GetType(), _Readable));
                    if (sources.Count > 0) await onUntrusted(name, sources).ConfigureAwait(false);
                    return answer;
                };
                register(name, description, inputSchema, guarded);
            };
        }

        /// <summary>
        /// The result with its outside text wrapped. The object a service returned is never changed: it can be one the server
        /// still uses.
        /// </summary>
        /// <param name="result">What the tool returned.</param>
        /// <returns>The same object when it holds no such type, else a copy.</returns>
        public static object Guard(object result)
        {
            switch (result)
            {
                case Objective objective: return GuardObjective(objective);
                case EnumerationResult<Objective> page: return GuardPage(page, GuardObjective);
                case CheckRun run: return GuardCheckRun(run);
                case EnumerationResult<CheckRun> page: return GuardPage(page, GuardCheckRun);
                case MergeEntry entry: return GuardMergeEntry(entry);
                case EnumerationResult<MergeEntry> page: return GuardPage(page, GuardMergeEntry);
                case Mission mission: return GuardMission(mission);
                case StageOutcome outcome: return GuardOutcome(outcome);
                case EnumerationResult<StageOutcome> page: return GuardPage(page, GuardOutcome);
                case BlackBoxObjectChunk chunk:
                    if (String.Equals(chunk.Encoding, "utf-8", StringComparison.OrdinalIgnoreCase))
                        chunk.Content = UntrustedContent.WrapPart(UntrustedSourceEnum.BlackBoxEvidence, chunk.Content, chunk.Name);
                    return chunk;
                case ArtifactText artifact:
                    if (!String.IsNullOrEmpty(artifact.Text)) artifact.Text = UntrustedContent.WrapPart(UntrustedSourceEnum.Artifact, artifact.Text, artifact.Artifact.Name);
                    return artifact;
                case BlackBoxDigest digest:
                    digest.Reason = Evidence(digest.Reason);
                    return digest;
                case BlackBoxSectionResult section:
                    section.Record = GuardRecord(section.Record);
                    return section;
                case BlackBoxRecord record: return GuardRecord(record);
                case TriggerFire fire: return GuardFire(fire);
                case EnumerationResult<TriggerFire> page: return GuardPage(page, GuardFire);
                case TriggerTestResult test:
                    test.Delivered = String.IsNullOrWhiteSpace(test.Delivered) ? test.Delivered : UntrustedContent.WrapInline(UntrustedSourceEnum.WebhookPayload, test.Delivered);
                    test.ObjectiveTitle = String.IsNullOrWhiteSpace(test.ObjectiveTitle) ? test.ObjectiveTitle : UntrustedContent.WrapInline(UntrustedSourceEnum.GitHubIssue, test.ObjectiveTitle, test.ObjectiveSourceId);
                    if (test.Fire != null) test.Fire = GuardFire(test.Fire);
                    return test;
                case Consult consult: return GuardConsult(consult);
                case ConsultAnswer answer: return new ConsultAnswer { Consult = GuardConsult(answer.Consult), Message = answer.Message };
                case EnumerationResult<Consult> page: return GuardPage(page, GuardConsult);
                case AgentMessage message: return GuardMessage(message);
                case EnumerationResult<AgentMessage> page: return GuardPage(page, GuardMessage);
                case EnumerationResult<MessageThread> page: return GuardPage(page, GuardThread);
                default: return result;
            }
        }

        #endregion

        #region Private-Methods

        private static EnumerationResult<T> GuardPage<T>(EnumerationResult<T> page, Func<T, T> guard)
        {
            page.Objects = page.Objects.Select(guard).ToList();
            return page;
        }

        // What a trigger received came from outside: a summary of an accepted or ignored delivery, and every payload.
        private static TriggerFire GuardFire(TriggerFire fire)
        {
            bool outside = fire.Outcome == TriggerFireOutcomeEnum.Accepted || fire.Outcome == TriggerFireOutcomeEnum.Ignored;
            if ((!outside || String.IsNullOrWhiteSpace(fire.Summary)) && String.IsNullOrWhiteSpace(fire.Payload)) return fire;
            TriggerFire copy = Copy(fire);
            if (outside && !String.IsNullOrWhiteSpace(fire.Summary)) copy.Summary = UntrustedContent.WrapInline(UntrustedSourceEnum.WebhookPayload, fire.Summary, fire.SourceId);
            if (!String.IsNullOrWhiteSpace(fire.Payload)) copy.Payload = UntrustedContent.Wrap(UntrustedSourceEnum.WebhookPayload, fire.Payload, fire.SourceId);
            return copy;
        }

        private static Consult GuardConsult(Consult consult)
        {
            Consult copy = Copy(consult);
            copy.QuestionText = UntrustedContent.Wrap(UntrustedSourceEnum.EmployeeMessage, consult.QuestionText, consult.AskerName ?? consult.AskerEmployeeId);
            if (!String.IsNullOrWhiteSpace(consult.AnswerText)) copy.AnswerText = UntrustedContent.Wrap(UntrustedSourceEnum.EmployeeMessage, consult.AnswerText, consult.EmployeeName ?? consult.EmployeeId);
            return copy;
        }

        private static AgentMessage GuardMessage(AgentMessage message)
        {
            string? from = message.SenderName ?? message.SenderEmployeeId ?? message.SenderUserId;
            AgentMessage copy = Copy(message);
            copy.BodyText = UntrustedContent.Wrap(UntrustedSourceEnum.EmployeeMessage, message.BodyText, from);
            if (!String.IsNullOrWhiteSpace(message.Subject)) copy.Subject = UntrustedContent.WrapInline(UntrustedSourceEnum.EmployeeMessage, message.Subject, from);
            return copy;
        }

        private static MessageThread GuardThread(MessageThread thread)
        {
            MessageThread copy = Copy(thread);
            copy.Subject = UntrustedContent.WrapInline(UntrustedSourceEnum.EmployeeMessage, thread.Subject, thread.CreatedByEmployeeId);
            return copy;
        }

        private static Objective GuardObjective(Objective objective)
        {
            if (!ImportedObjectiveText.IsImported(objective)) return objective;
            Objective copy = Copy(objective);
            UntrustedSourceEnum source = ImportedObjectiveText.SourceOf(objective);
            copy.Title = UntrustedContent.WrapInline(source, objective.Title, objective.SourceId);
            if (!String.IsNullOrWhiteSpace(objective.Description)) copy.Description = UntrustedContent.Wrap(source, objective.Description, objective.SourceId);
            return copy;
        }

        private static CheckRun GuardCheckRun(CheckRun run)
        {
            if (String.IsNullOrWhiteSpace(run.Output) && String.IsNullOrWhiteSpace(run.Summary)) return run;
            CheckRun copy = Copy(run);
            if (!String.IsNullOrWhiteSpace(run.Output)) copy.Output = UntrustedContent.Wrap(UntrustedSourceEnum.CommandOutput, run.Output);
            if (!String.IsNullOrWhiteSpace(run.Summary)) copy.Summary = UntrustedContent.Wrap(UntrustedSourceEnum.CommandOutput, run.Summary);
            return copy;
        }

        private static MergeEntry GuardMergeEntry(MergeEntry entry)
        {
            if (String.IsNullOrWhiteSpace(entry.TestOutput)) return entry;
            MergeEntry copy = Copy(entry);
            copy.TestOutput = UntrustedContent.Wrap(UntrustedSourceEnum.CommandOutput, entry.TestOutput);
            return copy;
        }

        // mission_status reads the row for this call, so the object is the tool's own.
        private static Mission GuardMission(Mission mission)
        {
            string reason = FailureReasonText.ForPrompt(mission.FailureReason);
            if (reason.Length == 0 || String.Equals(reason, mission.FailureReason, StringComparison.Ordinal)) return mission;
            Mission copy = Copy(mission);
            copy.FailureReason = reason;
            return copy;
        }

        private static StageOutcome GuardOutcome(StageOutcome outcome)
        {
            if (!String.IsNullOrEmpty(outcome.FailureReason)) outcome.FailureReason = FailureReasonText.ForPrompt(outcome.FailureReason);
            return outcome;
        }

        private static BlackBoxRecord GuardRecord(BlackBoxRecord record)
        {
            BlackBoxRecord copy = Copy(record);
            if (copy.Classification != null) copy.Classification.RawReason = Evidence(copy.Classification.RawReason);
            if (copy.Mechanism != null)
            {
                copy.Mechanism.ExceptionMessage = Evidence(copy.Mechanism.ExceptionMessage);
                copy.Mechanism.CommandOutputTail = Evidence(copy.Mechanism.CommandOutputTail);
                copy.Mechanism.GitStderrTail = Evidence(copy.Mechanism.GitStderrTail);
            }

            return copy;
        }

        private static string? Evidence(string? text)
        {
            return String.IsNullOrWhiteSpace(text) ? text : UntrustedContent.Wrap(UntrustedSourceEnum.BlackBoxEvidence, text);
        }

        private static T Copy<T>(T value)
        {
            return JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value))
                ?? throw new InvalidOperationException("Could not copy a " + typeof(T).Name + ".");
        }

        #endregion
    }
}
