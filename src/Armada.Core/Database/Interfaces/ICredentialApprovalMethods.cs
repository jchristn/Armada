namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Kinds of approval lent to credentials. Only ApprovalLendingService writes them.
    /// </summary>
    public interface ICredentialApprovalMethods
    {
        /// <summary>
        /// Every kind lent to a credential, expired ones included.
        /// </summary>
        /// <param name="credentialId">Credential id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The kinds.</returns>
        Task<List<LentApproval>> EnumerateAsync(string credentialId, CancellationToken token = default);

        /// <summary>
        /// Replace what is lent to a credential.
        /// </summary>
        /// <param name="tenantId">Tenant of the credential.</param>
        /// <param name="credentialId">Credential id.</param>
        /// <param name="approvals">The kinds, with who lent them and when. Empty takes every kind back.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task ReplaceAsync(string tenantId, string credentialId, List<LentApproval> approvals, CancellationToken token = default);

        /// <summary>
        /// Record a use.
        /// </summary>
        /// <param name="credentialId">Credential id.</param>
        /// <param name="kind">Kind used.</param>
        /// <param name="usedUtc">When (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task MarkUsedAsync(string credentialId, LendableApprovalEnum kind, DateTime usedUtc, CancellationToken token = default);
    }
}
