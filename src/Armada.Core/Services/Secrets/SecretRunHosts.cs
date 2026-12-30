namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Concurrent;

    /// <summary>
    /// Where the runs under way have their process, so a secret that one of them asks for goes to no other host than its grant
    /// allows. It is kept in memory: a turn does not outlive the Admiral, and a mission stores its Harbor itself. Thread safe.
    /// </summary>
    public sealed class SecretRunHosts
    {
        private readonly ConcurrentDictionary<string, SecretRunPlace> _Places = new ConcurrentDictionary<string, SecretRunPlace>(StringComparer.Ordinal);

        /// <summary>
        /// Say where a run is about to start.
        /// </summary>
        /// <param name="runId">The turn or the mission.</param>
        /// <param name="harborId">Its Harbor, or null for the Admiral's host.</param>
        /// <returns>Dispose it when the process ended. A newer placement of the same run stays.</returns>
        /// <exception cref="ArgumentNullException">Thrown when runId is null or empty.</exception>
        public IDisposable Place(string runId, string? harborId)
        {
            if (String.IsNullOrEmpty(runId)) throw new ArgumentNullException(nameof(runId));
            SecretRunPlace place = new SecretRunPlace(_Places, runId, String.IsNullOrEmpty(harborId) ? null : harborId);
            _Places[runId] = place;
            return place;
        }

        /// <summary>
        /// Where a run is.
        /// </summary>
        /// <param name="runId">The turn or the mission.</param>
        /// <param name="harborId">Its Harbor, or null for the Admiral's host.</param>
        /// <returns>False when nothing is known of the run.</returns>
        public bool TryRead(string runId, out string? harborId)
        {
            bool known = _Places.TryGetValue(runId ?? String.Empty, out SecretRunPlace? place);
            harborId = place?.HarborId;
            return known;
        }
    }
}
