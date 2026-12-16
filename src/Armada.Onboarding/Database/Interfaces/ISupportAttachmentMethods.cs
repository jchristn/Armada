namespace Armada.Onboarding.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Support case attachments (bytes in the database).
    /// </summary>
    public interface ISupportAttachmentMethods
    {
        /// <summary>
        /// Insert an attachment.
        /// </summary>
        /// <param name="attachment">Attachment with Data.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The attachment.</returns>
        Task<SupportAttachment> CreateAsync(SupportAttachment attachment, CancellationToken token = default);

        /// <summary>
        /// Read one with its bytes.
        /// </summary>
        /// <param name="caseId">Case id.</param>
        /// <param name="id">Attachment id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Attachment or null.</returns>
        Task<SupportAttachment?> ReadAsync(string caseId, string id, CancellationToken token = default);

        /// <summary>
        /// A case's attachments without bytes.
        /// </summary>
        /// <param name="caseId">Case id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Attachments.</returns>
        Task<List<SupportAttachment>> ListByCaseAsync(string caseId, CancellationToken token = default);
    }
}
