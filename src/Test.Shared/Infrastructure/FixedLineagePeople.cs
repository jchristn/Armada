namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services.Authority;

    /// <summary>
    /// Names a set list of people behind every lineage.
    /// </summary>
    public sealed class FixedLineagePeople : ILineagePeople
    {
        /// <summary>
        /// The user ids.
        /// </summary>
        public List<string> UserIds { get; } = new List<string>();

        /// <inheritdoc />
        public Task<List<string>> ReadUserIdsAsync(string tenantId, string lineageId, CancellationToken token = default)
        {
            return Task.FromResult(new List<string>(UserIds));
        }
    }
}
