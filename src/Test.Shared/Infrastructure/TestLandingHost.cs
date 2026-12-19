namespace Test.Shared.Infrastructure
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Hosting;

    /// <summary>
    /// A settable <see cref="ILandingHost"/> for tests (R17-3.1). An unset delegate does nothing: no pull request is
    /// reconciled, the sweep changes nothing, and no landing runs.
    /// </summary>
    public sealed class TestLandingHost : ILandingHost
    {
        #region Public-Members

        /// <summary>Pull request reconciliation, or null for false.</summary>
        public Func<Mission, Task<bool>>? ReconcilePullRequest { get; set; } = null;

        /// <summary>Landing sweep, or null for 0.</summary>
        public Func<CancellationToken, Task<int>>? ReconcileLandings { get; set; } = null;

        /// <summary>Landing resume, or null for false.</summary>
        public Func<string, CancellationToken, Task<bool>>? ResumeLanding { get; set; } = null;

        /// <summary>Missions whose landing runs now.</summary>
        public HashSet<string> Running { get; } = new HashSet<string>(StringComparer.Ordinal);

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public Task<bool> ReconcilePullRequestAsync(Mission mission, CancellationToken token = default)
            => ReconcilePullRequest?.Invoke(mission) ?? Task.FromResult(false);

        /// <inheritdoc />
        public Task<int> ReconcileLandingsAsync(CancellationToken token = default)
            => ReconcileLandings?.Invoke(token) ?? Task.FromResult(0);

        /// <inheritdoc />
        public Task<bool> ResumeLandingAsync(string missionId, CancellationToken token = default)
            => ResumeLanding?.Invoke(missionId, token) ?? Task.FromResult(false);

        /// <inheritdoc />
        public bool IsLanding(string missionId) => Running.Contains(missionId);

        #endregion
    }
}
