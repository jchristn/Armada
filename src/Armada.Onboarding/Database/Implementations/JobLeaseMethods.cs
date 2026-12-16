namespace Armada.Onboarding.Database.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Database.Interfaces;

    /// <summary>
    /// Job leases on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class JobLeaseMethods : IJobLeaseMethods
    {
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public JobLeaseMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public async Task<bool> TryAcquireAsync(string name, string holder, DateTime now, DateTime expiresUtc, CancellationToken token = default)
        {
            Dictionary<string, object?> p = new Dictionary<string, object?> { { "name", name }, { "holder", holder }, { "now", now }, { "expires", expiresUtc } };
            int inserted = await _Runner.ExecuteAsync("INSERT INTO job_leases (name, holder, expires_utc) VALUES (@name, @holder, @expires) ON CONFLICT (name) DO NOTHING", p, token).ConfigureAwait(false);
            if (inserted == 1) return true;
            int updated = await _Runner.ExecuteAsync("UPDATE job_leases SET holder = @holder, expires_utc = @expires WHERE name = @name AND (holder = @holder OR expires_utc <= @now)", p, token).ConfigureAwait(false);
            return updated == 1;
        }
    }
}
