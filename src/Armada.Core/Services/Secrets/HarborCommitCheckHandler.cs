namespace Armada.Core.Services.Secrets
{
    using System;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Looks through commits on a Harbor for the values that only this Harbor can read. Thread safe.
    /// </summary>
    public sealed class HarborCommitCheckHandler
    {
        private readonly CommitSecretSearch _Search;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="secrets">The secrets this Harbor reads.</param>
        /// <exception cref="ArgumentNullException">secrets is null.</exception>
        public HarborCommitCheckHandler(ISecretProvider secrets)
        {
            _Search = new CommitSecretSearch(secrets ?? throw new ArgumentNullException(nameof(secrets)));
        }

        /// <summary>
        /// Look through the commits.
        /// </summary>
        /// <param name="request">The commits and the secrets.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer, without any value.</returns>
        /// <exception cref="ArgumentNullException">request is null.</exception>
        public async Task<HarborCommitCheckResult> HandleAsync(HarborCommitCheckRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            try
            {
                return new HarborCommitCheckResult { RequestId = request.RequestId, Result = await _Search.RunAsync(request.TenantId, request.Range, request.Secrets, token).ConfigureAwait(false) };
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException || ex is IOException || ex is UnauthorizedAccessException)
            {
                return new HarborCommitCheckResult { RequestId = request.RequestId, Error = SecretRedactor.Redact(DeliveredSecrets.Redact(ex.Message)) };
            }
        }
    }
}
