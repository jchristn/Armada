namespace Armada.Core.Services.Remote
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Answers the consults of remote employees by sending the question to the agent as a task (AG-7.4), and leaves every other
    /// consult to the Admiral's own turns. The answer is the agent's plain text: <see cref="ConsultService"/> and the tools wrap
    /// it as untrusted content wherever an employee reads it.
    /// </summary>
    public sealed class RemoteConsultTurns : IConsultTurns
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly IConsultTurns _Local;
        private readonly RemoteWorkSender _Sender;
        private readonly RemoteConsultCheck _Check;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="local">Runs the consults of employees that are not remote.</param>
        /// <param name="sender">Sends the question to the agent.</param>
        /// <param name="check">Decides who may send work outside.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public RemoteConsultTurns(DatabaseDriver database, IConsultTurns local, RemoteWorkSender sender, RemoteConsultCheck check)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Local = local ?? throw new ArgumentNullException(nameof(local));
            _Sender = sender ?? throw new ArgumentNullException(nameof(sender));
            _Check = check ?? throw new ArgumentNullException(nameof(check));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        /// <exception cref="OrganizationRefusedException">The agent takes no work now, or the asker may not send work outside.</exception>
        public async Task<string?> FindRefusalAsync(Consult consult, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(consult);
            Employee? answerer = await ReadAnswererAsync(consult, token).ConfigureAwait(false);
            if (answerer == null || answerer.RuntimeKind != EmployeeRuntimeKindEnum.Remote) return await _Local.FindRefusalAsync(consult, token).ConfigureAwait(false);
            RemoteAgent? agent = await _Database.RemoteAgents.ReadAsync(answerer.Id, token).ConfigureAwait(false);
            if (agent == null || agent.State != RemoteAgentStateEnum.Available)
                throw new OrganizationRefusedException("RemoteUnavailable", answerer.Name + " is a remote employee whose agent takes no work now (" + (agent?.State.ToString() ?? "no agent") + ").");
            if (!await _Check.EmployeeMayAsync(consult.TenantId ?? Constants.DefaultTenantId, consult.AskerEmployeeId, answerer.Id, consult.LineageId, token).ConfigureAwait(false))
                throw new OrganizationRefusedException("AuthorityRequired", "Consulting " + answerer.Name + ", a remote employee, needs ConsultOutside for it. Request it with request_authority.");
            return null;
        }

        /// <inheritdoc />
        public async Task<ConsultTurnResult> RunAsync(Consult consult, Func<Turn?, Task> onTurn, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(consult);
            ArgumentNullException.ThrowIfNull(onTurn);
            Employee? answerer = await ReadAnswererAsync(consult, token).ConfigureAwait(false);
            if (answerer == null || answerer.RuntimeKind != EmployeeRuntimeKindEnum.Remote) return await _Local.RunAsync(consult, onTurn, token).ConfigureAwait(false);
            RemoteAgent? agent = await _Database.RemoteAgents.ReadAsync(answerer.Id, token).ConfigureAwait(false);
            AgentTask? task = consult.TaskId == null ? null : await _Database.AgentTasks.ReadAsync(consult.TaskId, token).ConfigureAwait(false);
            if (agent == null || task == null) return new ConsultTurnResult { ErrorText = answerer.Name + " has no agent to ask." };
            string question = consult.References.Count == 0 ? consult.QuestionText : consult.QuestionText + "\n\nIt points to:\n" + String.Join("\n", consult.References);
            RemoteRunResult result = await _Sender.SendAsync(answerer, agent, task, question, accepted => onTurn(null), token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            if (result.State == AgentTaskStateEnum.Completed) return new ConsultTurnResult { AnswerText = String.IsNullOrWhiteSpace(result.RawText) ? result.DataJson : result.RawText };
            return new ConsultTurnResult { ErrorText = result.Error ?? "The agent ended the question " + result.State + " without an answer." };
        }

        #endregion

        #region Private-Methods

        private async Task<Employee?> ReadAnswererAsync(Consult consult, CancellationToken token)
        {
            return String.IsNullOrEmpty(consult.EmployeeId) ? null : await _Database.Employees.ReadAsync(consult.EmployeeId, token).ConfigureAwait(false);
        }

        #endregion
    }
}
