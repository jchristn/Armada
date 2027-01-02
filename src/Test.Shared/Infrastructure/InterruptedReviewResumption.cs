namespace Test.Shared.Infrastructure
{
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// A review resumption that is always cut off.
    /// </summary>
    internal sealed class InterruptedReviewResumption : IReviewResumption
    {
        /// <inheritdoc />
        public Task<bool> ResumeAsync(string findingId, CancellationToken token = default)
        {
            throw new IOException("cut off");
        }

        /// <inheritdoc />
        public bool IsDeferred(string findingId)
        {
            return false;
        }
    }
}
