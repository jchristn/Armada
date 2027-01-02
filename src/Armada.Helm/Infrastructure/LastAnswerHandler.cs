namespace Armada.Helm.Infrastructure
{
    using System;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Keeps the reason phrase and the body of the last answer of the Admiral. The typed client does not report both, and the
    /// error texts of the commands are made from them. For one request at a time, as a command sends them.
    /// </summary>
    public sealed class LastAnswerHandler : DelegatingHandler
    {
        #region Public-Members

        /// <summary>
        /// Body of the last answer. Null when the last request got no answer.
        /// </summary>
        public string? Body { get; private set; } = null;

        /// <summary>
        /// Reason phrase of the last answer. Null when it had none, or when the last request got no answer.
        /// </summary>
        public string? ReasonPhrase { get; private set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="inner">Handler that sends the requests.</param>
        /// <exception cref="ArgumentNullException">inner is null.</exception>
        public LastAnswerHandler(HttpMessageHandler inner)
            : base(inner ?? throw new ArgumentNullException(nameof(inner)))
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Forget the last answer, as before the first request.
        /// </summary>
        public void Forget()
        {
            Body = null;
            ReasonPhrase = null;
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Forget();
            HttpResponseMessage response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
            // Reading the body as text buffers it, so the client can read it again.
            string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            ReasonPhrase = response.ReasonPhrase;
            Body = body;
            return response;
        }

        #endregion
    }
}
