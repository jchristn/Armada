namespace Armada.Core.Database.Postgresql
{
    using System;
    using System.Diagnostics;
    using System.Threading;
    using System.Threading.Tasks;
    using Npgsql;

    /// <summary>
    /// Waits at startup for a PostgreSQL server that is still starting: on a cluster and in Compose the database and the
    /// service that uses it start together.
    /// </summary>
    public static class PostgresqlReadiness
    {
        /// <summary>
        /// How long a service waits for its database before it gives up.
        /// </summary>
        public static readonly TimeSpan DefaultLimit = TimeSpan.FromMinutes(2);

        private static readonly TimeSpan _Interval = TimeSpan.FromSeconds(1);

        /// <summary>
        /// Connect until it works. A refused connection or a server that is starting is tried again; a wrong password, an
        /// unknown database and every other answer that waiting does not change ends the wait at once.
        /// </summary>
        /// <param name="connectionString">Connection string.</param>
        /// <param name="limit">How long to try.</param>
        /// <param name="waiting">Called once, with the reason, when the first attempt fails. Null for none.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArgumentNullException">The connection string is empty.</exception>
        /// <exception cref="DatabaseUnreachableException">The database did not answer in time, or refused for good.</exception>
        public static async Task WaitAsync(string connectionString, TimeSpan limit, Action<string>? waiting = null, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(connectionString)) throw new ArgumentNullException(nameof(connectionString));

            Stopwatch elapsed = Stopwatch.StartNew();
            bool told = false;
            while (true)
            {
                try
                {
                    using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
                    {
                        await connection.OpenAsync(token).ConfigureAwait(false);
                        return;
                    }
                }
                catch (NpgsqlException e) when (e.IsTransient)
                {
                    // Before the limit is looked at: Windows takes about two seconds to report a refused connection, so the first
                    // attempt alone can use up a short limit.
                    if (!told) waiting?.Invoke(e.Message);
                    told = true;
                    if (elapsed.Elapsed >= limit) throw new DatabaseUnreachableException(e);
                }
                catch (NpgsqlException e)
                {
                    throw new DatabaseUnreachableException(e);
                }

                await Task.Delay(_Interval, token).ConfigureAwait(false);
            }
        }
    }
}
