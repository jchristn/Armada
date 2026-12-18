namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Models;

    /// <summary>
    /// Agent Card API calls (<c>/api/v1/employees/{id}/agent-card</c>): the A2A card generated for an employee, what is written
    /// over it, and its lint.
    /// </summary>
    public sealed class AgentCardsClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal AgentCardsClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// GET /api/v1/employees/{id}/agent-card: the card, its overrides and its lint.
        /// </summary>
        /// <param name="employeeId">Employee ID (emp_ prefix) or handle.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The card.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="employeeId"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getAgentCard")]
        public Task<AgentCardDetail?> GetAsync(string employeeId, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            return _Transport.GetAsync<AgentCardDetail>(Path(employeeId), null, token);
        }

        /// <summary>
        /// PUT /api/v1/employees/{id}/agent-card: replace the overrides; an empty set restores the generated card.
        /// </summary>
        /// <param name="employeeId">Employee ID (emp_ prefix) or handle.</param>
        /// <param name="overrides">Overrides.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The card after the change.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="employeeId"/> is null or empty.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="overrides"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateAgentCard")]
        public Task<AgentCardDetail?> UpdateAsync(string employeeId, AgentCardOverrides overrides, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            ArgumentNullException.ThrowIfNull(overrides);
            return _Transport.PutAsync<AgentCardDetail>(Path(employeeId), overrides, null, token);
        }

        /// <summary>
        /// GET /api/v1/employees/{id}/agent-card/lint: what the card lacks.
        /// </summary>
        /// <param name="employeeId">Employee ID (emp_ prefix) or handle.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The findings.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="employeeId"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("lintAgentCard")]
        public Task<AgentCardLint?> LintAsync(string employeeId, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            return _Transport.GetAsync<AgentCardLint>(Path(employeeId) + "/lint", null, token);
        }

        #endregion

        #region Private-Methods

        private static string Path(string employeeId)
        {
            return "/api/v1/employees/" + ArmadaQueryString.Escape(employeeId) + "/agent-card";
        }

        #endregion
    }
}
