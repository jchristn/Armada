namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Starts reviewed work again after its findings were decided.
    /// </summary>
    public interface IReviewResumption
    {
        /// <summary>
        /// Go on with the work a decided finding is about, when its review failed and no other finding of it is in dispute. A
        /// finding that stands sends the work back to its builder. When none stands, the review runs again.
        /// </summary>
        /// <param name="findingId">The decided finding.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when work started again.</returns>
        Task<bool> ResumeAsync(string findingId, CancellationToken token = default);

        /// <summary>
        /// Whether the decision of a finding still waits, only in memory, for the end of a completion.
        /// </summary>
        /// <param name="findingId">The decided finding.</param>
        /// <returns>True when its work has yet to go on.</returns>
        bool IsDeferred(string findingId);
    }
}
