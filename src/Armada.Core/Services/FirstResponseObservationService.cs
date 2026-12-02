namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Computes the observed p50 and p95 time to first response for a captain or a model endpoint (R17-4.7) from its
    /// most recent stage attempts. Read only.
    /// </summary>
    public sealed class FirstResponseObservationService
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Server settings (the window size).</param>
        /// <exception cref="ArgumentNullException">Thrown when any argument is null.</exception>
        public FirstResponseObservationService(DatabaseDriver database, ArmadaSettings settings)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Observe a captain.
        /// </summary>
        /// <param name="captainId">Captain identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The observation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when captainId is null or empty.</exception>
        public async Task<FirstResponseObservation> ObserveCaptainAsync(string captainId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(captainId)) throw new ArgumentNullException(nameof(captainId));
            List<long> samples = await _Database.StageOutcomes.ReadRecentFirstResponsesAsync(captainId, null, _Settings.FirstResponseObservationWindow, token).ConfigureAwait(false);
            return Summarize(captainId, "captain", _Settings.FirstResponseObservationWindow, samples);
        }

        /// <summary>
        /// Observe a model endpoint.
        /// </summary>
        /// <param name="endpointId">Model endpoint identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The observation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when endpointId is null or empty.</exception>
        public async Task<FirstResponseObservation> ObserveEndpointAsync(string endpointId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(endpointId)) throw new ArgumentNullException(nameof(endpointId));
            List<long> samples = await _Database.StageOutcomes.ReadRecentFirstResponsesAsync(null, endpointId, _Settings.FirstResponseObservationWindow, token).ConfigureAwait(false);
            return Summarize(endpointId, "endpoint", _Settings.FirstResponseObservationWindow, samples);
        }

        /// <summary>
        /// Summarize samples with nearest-rank percentiles.
        /// </summary>
        /// <param name="subjectId">Captain or endpoint identifier.</param>
        /// <param name="subjectKind">"captain" or "endpoint".</param>
        /// <param name="window">The window size.</param>
        /// <param name="samples">Samples in milliseconds.</param>
        /// <returns>The observation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when samples is null.</exception>
        public static FirstResponseObservation Summarize(string subjectId, string subjectKind, int window, IReadOnlyCollection<long> samples)
        {
            ArgumentNullException.ThrowIfNull(samples);
            FirstResponseObservation observation = new FirstResponseObservation { SubjectId = subjectId ?? "", SubjectKind = subjectKind ?? "captain", Window = window, Samples = samples.Count };
            if (samples.Count == 0) return observation;
            List<long> sorted = samples.OrderBy(s => s).ToList();
            observation.P50Ms = NearestRank(sorted, 50);
            observation.P95Ms = NearestRank(sorted, 95);
            observation.MaxMs = sorted[sorted.Count - 1];
            return observation;
        }

        #endregion

        #region Private-Methods

        private static long NearestRank(List<long> sorted, int percentile)
        {
            int rank = (int)Math.Ceiling(percentile / 100.0 * sorted.Count);
            return sorted[Math.Clamp(rank, 1, sorted.Count) - 1];
        }

        #endregion
    }
}
