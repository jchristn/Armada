namespace Armada.Server.Ask
{
    using System;
    using System.Collections.Concurrent;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Runs the turn that answers a consult (AG-7.4). The turn has no conversation. It is launched with the command policy
    /// Refuse and in the harness's own read-only mode, whatever the answerer's policy says, and the tools it may call are
    /// confined by <see cref="Armada.Server.Mcp.Tools.McpRunScope"/>. Thread safe.
    /// </summary>
    public sealed class ConsultTurns : IConsultTurns
    {
        #region Private-Members

        private const string _Header = "[ConsultTurns] ";
        private const int _MaxOwnWork = 2;
        private const int _MaxOwnWorkChars = 8000;
        private const string _Instructions =
            "Another employee of your organization asks you a question. Answer it in your reply: your final text is what it gets. "
            + "You only read here. You cannot edit files, run commands that change anything, dispatch work or send messages, and nobody can approve a prompt. "
            + "Use Armada's MCP tools (server \"armada\") to look things up; consult_employee asks somebody else when only they can know. "
            + "Be short and concrete, say what you checked, and say plainly when you do not know. You have a few minutes.";
        private readonly DatabaseDriver _Database;
        private readonly IAskCaptainTurnRunner _Runner;
        private readonly ITurnDispatcher _Dispatcher;
        private readonly RunTokenService? _Tokens;
        private readonly IPromptTemplateService? _Templates;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly TurnService _Turns;
        private readonly ConcurrentDictionary<string, CancellationTokenSource> _Running = new ConcurrentDictionary<string, CancellationTokenSource>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="runner">Runs a captain turn.</param>
        /// <param name="dispatcher">Gives a turn its captain.</param>
        /// <param name="tokens">Run tokens, or null to run without one (tests).</param>
        /// <param name="templates">Prompt templates, or null.</param>
        /// <param name="lineages">Lineages, where the turn is counted, or null.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">Thrown when database, runner, dispatcher, settings or logging is null.</exception>
        public ConsultTurns(DatabaseDriver database, IAskCaptainTurnRunner runner, ITurnDispatcher dispatcher, RunTokenService? tokens, IPromptTemplateService? templates, LineageContext? lineages, ArmadaSettings settings, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
            _Dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
            _Tokens = tokens;
            _Templates = templates;
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Turns = new TurnService(database, logging) { Lineages = lineages };
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<string?> FindRefusalAsync(Consult consult, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(consult);
            if ((await ExecutiveCaptainRouter.ReadCandidatesAsync(_Database, _Settings, TurnFor(consult), token).ConfigureAwait(false)).Count > 0) return null;
            Employee? answerer = String.IsNullOrEmpty(consult.EmployeeId) ? null : await _Database.Employees.ReadAsync(consult.EmployeeId, token).ConfigureAwait(false);
            string limit = ExecutiveCaptainRouter.IsLimitedByServerSetting(answerer, _Settings) ? " (the server setting \"" + ExecutiveCaptainRouter.ServerSettingName + "\" limits the choice)" : "";
            return "a consult runs read-only, and no " + String.Join(" or ", ExecutiveCaptainRouter.ReadOnlyRuntimes) + " captain" + (_Settings.HostedMode ? " on a Harbor" : "") + " may run it" + limit + ". Send it a message instead.";
        }

        /// <inheritdoc />
        public async Task<ConsultTurnResult> RunAsync(Consult consult, Func<Turn?, Task> onTurn, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(consult);
            ArgumentNullException.ThrowIfNull(onTurn);
            Turn turn = TurnFor(consult);
            await _Turns.CreateAsync(turn, token).ConfigureAwait(false);
            using CancellationTokenSource stop = CancellationTokenSource.CreateLinkedTokenSource(token);
            _Running[turn.Id] = stop;
            TurnStateEnum end = TurnStateEnum.Failed;
            string? error = null;
            try
            {
                await onTurn(turn).ConfigureAwait(false);
                TurnAdmission admission = await _Dispatcher.WaitForAdmissionAsync(turn, stop.Token).ConfigureAwait(false);
                if (!admission.Admitted) throw new InvalidOperationException(admission.Refusal);
                turn.State = TurnStateEnum.Running;
                await onTurn(turn).ConfigureAwait(false);
                using IDisposable logScope = RunLogScope.Push(RunWork.Of(turn));

                Captain captain = await _Database.Captains.ReadAsync(turn.CaptainId!, stop.Token).ConfigureAwait(false) ?? throw new InvalidOperationException("The captain of the consult no longer exists.");
                CaptainEligibility.RequireActive(captain);
                int minutes = _Settings.Guards.ConsultTime.Enabled ? _Settings.Guards.ConsultTime.Limit : 60;
                CaptainChatTurnOptions options = new CaptainChatTurnOptions
                {
                    Captain = CaptainRuntimeOptions.WithEffectiveAutoApprove(captain, false),
                    CliPermissionPolicy = CliPermissionPolicyEnum.Refuse,
                    ReadOnly = true,
                    Prompt = await BuildPromptAsync(consult, turn, captain, stop.Token).ConfigureAwait(false),
                    TenantId = turn.TenantId,
                    UserId = turn.UserId,
                    EmployeeId = turn.EmployeeId,
                    HarborJobKind = Armada.Core.Harbor.HarborJobKindEnum.Consult,
                    Display = HarborLaunchDisplayBuilder.ForAskTurn(String.Empty, consult.QuestionText, captain),
                    TimeoutMs = (int)Math.Min(minutes * 60000L, 7200000L)
                };
                // Without the token the captain could reach Armada as someone else, so a failure ends the turn.
                if (_Tokens != null) options.McpSessionToken = (await _Tokens.MintForTurnAsync(turn, TimeSpan.FromMinutes(minutes + 5), stop.Token).ConfigureAwait(false)).Value;

                CaptainChatTurnResult result = await _Runner.RunTurnAsync(options, stop.Token).ConfigureAwait(false);
                ConsultTurnResult answer = new ConsultTurnResult { LoginId = captain.LoginId };
                if (result.Response.Success && !String.IsNullOrWhiteSpace(result.Response.Reply))
                {
                    answer.AnswerText = result.Response.Reply;
                    end = TurnStateEnum.Finished;
                }
                else
                {
                    error = result.Response.Error ?? "The captain did not answer.";
                    answer.ErrorText = error;
                }

                return answer;
            }
            catch (OperationCanceledException)
            {
                end = TurnStateEnum.Cancelled;
                error = token.IsCancellationRequested ? "The consult ran out of time or was cancelled." : "Stopped.";
                throw;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                throw;
            }
            finally
            {
                _Running.TryRemove(turn.Id, out _);
                await EndAsync(turn, end, error).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Stop a turn that answers a consult.
        /// </summary>
        /// <param name="turnId">Turn id.</param>
        /// <returns>False when no such turn runs here.</returns>
        public bool Stop(string turnId)
        {
            if (String.IsNullOrEmpty(turnId) || !_Running.TryGetValue(turnId, out CancellationTokenSource? stop)) return false;
            try { stop.Cancel(); }
            catch (ObjectDisposedException) { return false; }
            return true;
        }

        #endregion

        #region Private-Methods

        private static Turn TurnFor(Consult consult)
        {
            return new Turn
            {
                TenantId = consult.TenantId ?? Constants.DefaultTenantId,
                UserId = consult.AskerUserId ?? Constants.DefaultUserId,
                EmployeeId = consult.EmployeeId,
                RevisionId = consult.RevisionId,
                Kind = TurnKindEnum.Consult,
                LineageId = consult.LineageId,
                Hop = consult.Hop
            };
        }

        private async Task<string> BuildPromptAsync(Consult consult, Turn turn, Captain captain, CancellationToken token)
        {
            Employee answerer = await _Database.Employees.ReadAsync(consult.EmployeeId!, token).ConfigureAwait(false) ?? throw new InvalidOperationException("The employee that was asked no longer exists.");
            Employee? asker = await _Database.Employees.ReadAsync(consult.AskerEmployeeId, token).ConfigureAwait(false);
            EmployeeRevision? revision = String.IsNullOrEmpty(turn.RevisionId) ? null : await _Database.EmployeeRevisions.ReadAsync(turn.TenantId, turn.RevisionId, token).ConfigureAwait(false);
            string? own = revision?.Definition.PromptTemplateContent;
            string? template = revision?.Definition.PromptTemplateName ?? answerer.PromptTemplateName;
            if (String.IsNullOrWhiteSpace(own) && _Templates != null && !String.IsNullOrEmpty(template)) own = (await _Templates.ResolveAsync(template, token).ConfigureAwait(false))?.Content;

            StringBuilder builder = new StringBuilder();
            builder.AppendLine("You are " + answerer.Name + (String.IsNullOrWhiteSpace(answerer.Title) ? "" : ", " + answerer.Title.Trim()) + ".").AppendLine();
            if (!String.IsNullOrWhiteSpace(own)) builder.AppendLine(own.Trim()).AppendLine();
            if (!String.IsNullOrWhiteSpace(captain.SystemInstructions)) builder.AppendLine(captain.SystemInstructions.Trim()).AppendLine();
            builder.AppendLine((await OrganizationSection.BuildAsync(_Database, answerer, token).ConfigureAwait(false)).Trim()).AppendLine();
            string work = await WorkSectionAsync(consult, answerer, token).ConfigureAwait(false);
            if (work.Length > 0) builder.AppendLine("## What you submitted for this work").AppendLine(work).AppendLine();
            builder.AppendLine("## This turn").AppendLine(_Instructions).AppendLine(UntrustedContent.Guidance).AppendLine();
            string from = asker?.Name ?? consult.AskerEmployeeId;
            builder.AppendLine("## Question (consult " + consult.Id + ")");
            builder.AppendLine(UntrustedContent.Wrap(UntrustedSourceEnum.EmployeeMessage, consult.QuestionText, from));
            if (consult.References.Count > 0) builder.AppendLine("It points to:").AppendLine(UntrustedContent.Wrap(UntrustedSourceEnum.EmployeeMessage, String.Join("\n", consult.References), from));
            return builder.ToString().TrimEnd();
        }

        // A question about a report is asked of the one who wrote it, and a new run remembers nothing of it.
        private async Task<string> WorkSectionAsync(Consult consult, Employee answerer, CancellationToken token)
        {
            if (String.IsNullOrEmpty(consult.LineageId) || String.IsNullOrEmpty(answerer.TenantId)) return String.Empty;
            EnumerationResult<Mission> latest = await _Database.Missions.EnumerateAsync(answerer.TenantId, new EnumerationQuery { Employee = answerer.Id, MaxResults = 20 }, token).ConfigureAwait(false);
            StringBuilder section = new StringBuilder();
            foreach (Mission mission in latest.Objects.Where(m => m.LineageId == consult.LineageId && !String.IsNullOrWhiteSpace(m.AgentOutput)).Take(_MaxOwnWork))
            {
                string text = StageSubmissionText.EffectiveOutput(mission)!.Trim();
                if (text.Length > _MaxOwnWorkChars) text = text.Substring(0, _MaxOwnWorkChars) + "...";
                section.AppendLine("Mission \"" + mission.Title + "\" (" + mission.Id + "):").AppendLine(UntrustedContent.Wrap(UntrustedSourceEnum.ResearchResult, text, mission.Id));
            }

            return section.ToString().TrimEnd();
        }

        // The captain's slot is held until the row says the turn is over, so a write that fails is tried again.
        private async Task EndAsync(Turn turn, TurnStateEnum state, string? reason)
        {
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                try
                {
                    await _Turns.EndAsync(turn.Id, state, reason).ConfigureAwait(false);
                    break;
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "could not store the end of turn " + turn.Id + " (attempt " + attempt + "): " + ex.Message);
                    if (attempt < 3) await Task.Delay(500 * attempt).ConfigureAwait(false);
                    else _Turns.EndLater(turn.Id, state, reason, _Dispatcher.SlotFreed);
                }
            }

            _Dispatcher.SlotFreed();
        }

        #endregion
    }
}
