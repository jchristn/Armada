namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Carries out the answer to an escalation that Armada raised itself.
    /// </summary>
    public interface IEscalationOutcomes
    {
        /// <summary>
        /// An escalation was answered. One that is not about the implementer's records is ignored.
        /// </summary>
        /// <param name="escalation">The answered escalation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task AnsweredAsync(Escalation escalation, CancellationToken token = default);
    }
}
