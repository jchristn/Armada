namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// The last wakes of an employee's standing orders, read from the wakes table for its desk (AG-5.4).
    /// </summary>
    public sealed class DeskWakeReader : IDeskWakeReader
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public DeskWakeReader(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <inheritdoc />
        public async Task<List<DeskWakeOutcome>> ReadLastAsync(string tenantId, string employeeId, int limit, CancellationToken token = default)
        {
            EnumerationResult<Wake> page = await _Database.Wakes.EnumeratePageAsync(new EnumerationQuery { MaxResults = Math.Max(1, limit) }, ScopedEnumerationFilter.ForTenant(tenantId),
                new WakeCriteria { EmployeeId = employeeId, State = WakeStateEnum.Ended }, token).ConfigureAwait(false);
            // The desk is read in every conversation of the employee, so what one of them asked for stays out of it.
            return page.Objects.Select(w => new DeskWakeOutcome
            {
                WakeId = w.Id, StandingOrderId = w.StandingOrderId, Outcome = w.Outcome?.ToString() ?? "", Summary = w.ConversationId == null ? w.Summary ?? "" : "A wake it asked for in a conversation.", EndedUtc = w.EndedUtc ?? w.LastUpdateUtc
            }).ToList();
        }
    }
}
