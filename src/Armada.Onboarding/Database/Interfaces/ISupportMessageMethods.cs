namespace Armada.Onboarding.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Support case messages.
    /// </summary>
    public interface ISupportMessageMethods
    {
        /// <summary>
        /// Insert a message.
        /// </summary>
        /// <param name="message">Message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The message.</returns>
        Task<SupportMessage> CreateAsync(SupportMessage message, CancellationToken token = default);

        /// <summary>
        /// A case's messages, oldest first.
        /// </summary>
        /// <param name="caseId">Case id.</param>
        /// <param name="includeInternal">Include internal notes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Messages.</returns>
        Task<List<SupportMessage>> ListByCaseAsync(string caseId, bool includeInternal, CancellationToken token = default);
    }
}
