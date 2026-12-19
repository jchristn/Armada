namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Escalations: questions employees cannot settle, answered by a manager or a person.
    /// </summary>
    public sealed class EscalationsClient
    {
        #region Private-Members

        private const string Root = "/api/v1/escalations";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal EscalationsClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Enumerate escalations, newest first.
        /// </summary>
        /// <param name="query">Paging and filters; null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        [DashboardExport("enumerateEscalations")]
        public Task<EnumerationResult<Escalation>?> EnumerateAsync(EscalationEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Escalation>>(Root + "/enumerate", query ?? new EscalationEnumerateRequest(), null, token);
        }

        /// <summary>
        /// Read one.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>It, or null.</returns>
        /// <exception cref="ArgumentException">Thrown when id is null or empty.</exception>
        [DashboardExport("getEscalation")]
        public Task<EscalationDetail?> GetAsync(string id, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.GetAsync<EscalationDetail>(Root + "/" + ArmadaQueryString.Escape(id), null, token);
        }

        /// <summary>
        /// Answer one with an option, with words or with both.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="request">Request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>It afterwards.</returns>
        /// <exception cref="ArgumentException">Thrown when id is null or empty.</exception>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        [DashboardExport("answerEscalation")]
        public Task<Escalation?> AnswerAsync(string id, EscalationAnswerRequest request, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<Escalation>(Root + "/" + ArmadaQueryString.Escape(id) + "/answer", request, null, token);
        }

        /// <summary>
        /// Pass one that a manager holds one level up.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="request">Request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>It afterwards.</returns>
        /// <exception cref="ArgumentException">Thrown when id is null or empty.</exception>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        [DashboardExport("passUpEscalation")]
        public Task<Escalation?> PassUpAsync(string id, EscalationPassUpRequest request, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<Escalation>(Root + "/" + ArmadaQueryString.Escape(id) + "/pass-up", request, null, token);
        }

        #endregion
    }
}
