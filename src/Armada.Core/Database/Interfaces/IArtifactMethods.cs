namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for artifacts, their attachments and, on the Database storage target, their bytes (AG-6.9).
    /// </summary>
    public interface IArtifactMethods
    {
        /// <summary>
        /// Store an artifact row, its first attachments and, when <paramref name="data"/> is not null, its bytes, in one
        /// transaction.
        /// </summary>
        /// <param name="artifact">Artifact.</param>
        /// <param name="attachments">Attachments.</param>
        /// <param name="data">Bytes for the Database target, or null when they live elsewhere.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The artifact.</returns>
        Task<Artifact> CreateAsync(Artifact artifact, IReadOnlyList<ArtifactAttachment> attachments, byte[]? data, CancellationToken token = default);

        /// <summary>
        /// Read an artifact by id, in a tenant, or in any tenant when the tenant is null.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for any.</param>
        /// <param name="id">ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The artifact, or null.</returns>
        Task<Artifact?> ReadAsync(string? tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// The bytes kept on the Database target, or null.
        /// </summary>
        /// <param name="id">Artifact.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The bytes, or null.</returns>
        Task<byte[]?> ReadContentAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Attach an artifact. Attaching twice does nothing.
        /// </summary>
        /// <param name="attachment">Attachment.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task AttachAsync(ArtifactAttachment attachment, CancellationToken token = default);

        /// <summary>
        /// What an artifact is attached to.
        /// </summary>
        /// <param name="id">Artifact.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The attachments.</returns>
        Task<List<ArtifactAttachment>> ReadAttachmentsAsync(string id, CancellationToken token = default);

        /// <summary>
        /// The artifacts attached to one thing other than a mission, oldest first, without their content.
        /// </summary>
        /// <param name="kind">What it is.</param>
        /// <param name="targetId">Its id.</param>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Artifacts.</returns>
        Task<List<Artifact>> EnumerateAttachedAsync(ArtifactAttachmentKindEnum kind, string targetId, int limit, CancellationToken token = default);

        /// <summary>
        /// The artifacts attached to missions, oldest first.
        /// </summary>
        /// <param name="missionIds">Missions.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The artifacts.</returns>
        Task<List<Artifact>> EnumerateAttachedToMissionsAsync(IReadOnlyCollection<string> missionIds, CancellationToken token = default);

        /// <summary>
        /// Delete an artifact, its attachments and its database bytes.
        /// </summary>
        /// <param name="id">Artifact.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when a row was deleted.</returns>
        Task<bool> DeleteAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Bytes the artifacts of a lineage hold together.
        /// </summary>
        /// <param name="lineageId">Lineage.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Bytes.</returns>
        Task<long> SumBytesByLineageAsync(string lineageId, CancellationToken token = default);

        /// <summary>
        /// Bytes the artifacts of a tenant hold together.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Bytes.</returns>
        Task<long> SumBytesByTenantAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// Artifacts past their expiry, oldest first, at most <paramref name="limit"/>.
        /// </summary>
        /// <param name="utcNow">Now.</param>
        /// <param name="limit">Most rows.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The artifacts.</returns>
        Task<List<Artifact>> EnumerateExpiredAsync(DateTime utcNow, int limit, CancellationToken token = default);

        /// <summary>
        /// One page of artifacts. Filters: MissionId (attached to or produced by the mission), Employee (an employee id),
        /// created dates.
        /// </summary>
        /// <param name="query">Query.</param>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="lineageId">Only artifacts of this lineage, or null for every lineage.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<Artifact>> EnumerateAsync(EnumerationQuery query, string? tenantId, string? lineageId = null, CancellationToken token = default);
    }
}
