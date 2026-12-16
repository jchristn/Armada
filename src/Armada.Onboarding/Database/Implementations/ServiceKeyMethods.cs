namespace Armada.Onboarding.Database.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Database.Interfaces;

    /// <summary>
    /// Service keys on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class ServiceKeyMethods : IServiceKeyMethods
    {
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public ServiceKeyMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public async Task<string> GetOrCreateAsync(string name, string candidate, DateTime now, CancellationToken token = default)
        {
            Dictionary<string, object?> p = new Dictionary<string, object?> { { "name", name }, { "value", candidate }, { "now", now } };
            await _Runner.ExecuteAsync("INSERT INTO service_keys (name, value, created_utc) VALUES (@name, @value, @now) ON CONFLICT (name) DO NOTHING", p, token).ConfigureAwait(false);
            List<string> values = await _Runner.QueryAsync("SELECT value FROM service_keys WHERE name = @name", p, r => Row.Text(r, "value"), token).ConfigureAwait(false);
            return values.Count > 0 ? values[0] : candidate;
        }
    }
}
