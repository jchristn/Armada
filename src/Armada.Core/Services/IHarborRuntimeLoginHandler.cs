namespace Armada.Core.Services
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;

    /// <summary>
    /// Carries out runtime login operations on this host: the Admiral host's local path and a Harbor's handler for the
    /// <c>runtimeLogin*</c> messages. Every failure becomes a reply with a typed error; implementations do not throw for
    /// host conditions. Implementations are thread safe.
    /// </summary>
    public interface IHarborRuntimeLoginHandler
    {
        /// <summary>
        /// Handle one request.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The matching reply.</returns>
        /// <exception cref="System.ArgumentNullException">request is null.</exception>
        /// <exception cref="System.OperationCanceledException">The token was cancelled.</exception>
        Task<HarborRuntimeLoginReply> HandleAsync(HarborRuntimeLoginRequest request, CancellationToken token = default);
    }
}
