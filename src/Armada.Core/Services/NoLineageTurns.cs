namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// The turns of an Admiral that stores none.
    /// </summary>
    public sealed class NoLineageTurns : ILineageTurns
    {
        /// <inheritdoc />
        public Task<LineagePosition?> FindPositionAsync(string turnId, CancellationToken token = default)
        {
            return Task.FromResult<LineagePosition?>(null);
        }

        /// <inheritdoc />
        public Task<long> CountAsync(string? tenantId, string rootEmployeeId, DateTime sinceUtc, CancellationToken token = default)
        {
            return Task.FromResult(0L);
        }

        /// <inheritdoc />
        public Task<HashSet<string>> FindOpenAsync(List<string> lineageIds, CancellationToken token = default)
        {
            return Task.FromResult(new HashSet<string>());
        }
    }
}
