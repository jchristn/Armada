namespace Armada.Core.Services.Interfaces
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Settings;

    /// <summary>
    /// A retention rule a later item adds to <see cref="RetentionService"/> for a table of its own (AG-5.15): trigger fires,
    /// notification deliveries, reports. The setting it reads is already in <see cref="RetentionSettings"/>.
    /// </summary>
    public interface IRetentionRule
    {
        /// <summary>
        /// What it prunes, for the log.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Archive or delete what its setting says has aged out.
        /// </summary>
        /// <param name="settings">The retention settings, read on every pass.</param>
        /// <param name="nowUtc">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rows archived or deleted.</returns>
        Task<int> PruneAsync(RetentionSettings settings, DateTime nowUtc, CancellationToken token = default);
    }
}
