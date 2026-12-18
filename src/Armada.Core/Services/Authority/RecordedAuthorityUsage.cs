namespace Armada.Core.Services.Authority
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;

    /// <summary>
    /// Counts the stored, unfinished work that an employee asked for. A voyage is one piece of work, and so is a mission
    /// outside a voyage. Thread safe.
    /// </summary>
    public sealed class RecordedAuthorityUsage : IAuthorityUsage
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when the database is null.</exception>
        public RecordedAuthorityUsage(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <inheritdoc />
        public async Task<int> CountRunningAsync(string tenantId, string employeeId, CancellationToken token = default)
        {
            return (int)Math.Min(Int32.MaxValue, await _Database.DispatchTerms.CountRunningAsync(tenantId, employeeId, token).ConfigureAwait(false));
        }
    }
}
