namespace Armada.Onboarding.Database.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Database.Interfaces;

    /// <summary>
    /// Processed payment events on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class PaymentEventMethods : IPaymentEventMethods
    {
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public PaymentEventMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public async Task<bool> TryRecordAsync(string eventId, string kind, DateTime now, CancellationToken token = default)
        {
            Dictionary<string, object?> p = new Dictionary<string, object?> { { "id", eventId }, { "kind", kind }, { "now", now } };
            int rows = await _Runner.ExecuteAsync("INSERT INTO payment_events (event_id, kind, received_utc) VALUES (@id, @kind, @now) ON CONFLICT (event_id) DO NOTHING", p, token).ConfigureAwait(false);
            return rows == 1;
        }

        /// <inheritdoc />
        public Task DeleteAsync(string eventId, CancellationToken token = default)
        {
            return _Runner.ExecuteAsync("DELETE FROM payment_events WHERE event_id = @id", new Dictionary<string, object?> { { "id", eventId } }, token);
        }
    }
}
