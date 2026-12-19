namespace Armada.Server.Hosting
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Hosting;

    /// <summary>
    /// The Admiral server's <see cref="ILandingHost"/> (R17-3.1): pull request reconciliation from the mission landing
    /// handler, the landing reconciler sweep, and landing retry from the landing service. Each is resolved on each call;
    /// one that does not exist yet does nothing. Thread safety: every member is safe to call from any thread.
    /// </summary>
    internal sealed class ServerLandingHost : ILandingHost
    {
        #region Private-Members

        private readonly Func<MissionLandingHandler?> _Landing;
        private readonly Func<LandingReconciler?> _Reconciler;
        private readonly Func<LandingService?> _Service;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="landing">Resolves the mission landing handler.</param>
        /// <param name="reconciler">Resolves the landing reconciler.</param>
        /// <param name="service">Resolves the landing service.</param>
        /// <exception cref="ArgumentNullException">Thrown when a resolver is null.</exception>
        internal ServerLandingHost(Func<MissionLandingHandler?> landing, Func<LandingReconciler?> reconciler, Func<LandingService?> service)
        {
            _Landing = landing ?? throw new ArgumentNullException(nameof(landing));
            _Reconciler = reconciler ?? throw new ArgumentNullException(nameof(reconciler));
            _Service = service ?? throw new ArgumentNullException(nameof(service));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public Task<bool> ReconcilePullRequestAsync(Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            MissionLandingHandler? landing = _Landing();
            return landing == null ? Task.FromResult(false) : landing.HandleReconcilePullRequestAsync(mission);
        }

        /// <inheritdoc />
        public Task<int> ReconcileLandingsAsync(CancellationToken token = default)
        {
            LandingReconciler? reconciler = _Reconciler();
            return reconciler == null ? Task.FromResult(0) : reconciler.SweepAsync(token);
        }

        /// <inheritdoc />
        public Task<bool> ResumeLandingAsync(string missionId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));
            LandingService? service = _Service();
            return service == null ? Task.FromResult(false) : service.RetryLandingAsync(missionId, null, token);
        }

        /// <inheritdoc />
        public bool IsLanding(string missionId)
        {
            return _Landing()?.IsLanding(missionId) ?? false;
        }

        #endregion
    }
}
