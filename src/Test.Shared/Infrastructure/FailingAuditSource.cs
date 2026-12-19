namespace Test.Shared.Infrastructure
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// A part of the release audit that cannot be read.
    /// </summary>
    public sealed class FailingAuditSource : IReleaseAuditSource
    {
        /// <inheritdoc />
        public Task AddAsync(ReleaseAudit audit, Release release, CancellationToken token = default)
        {
            throw new InvalidOperationException("plain-canary-value");
        }
    }
}
