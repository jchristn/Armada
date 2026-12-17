namespace Test.Shared.Infrastructure
{
    using System;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The Admiral returns from dispatch once a mission is admitted (Assigned) and provisions the dock and launches the
    /// agent in the background. Tests that assert on running processes wait here until no admitted mission is still
    /// being launched.
    /// </summary>
    public static class E2eBackgroundLaunch
    {
        /// <summary>
        /// Wait until one mission reaches a status. Use it instead of <see cref="SettleAsync"/> when the mission may still
        /// be Pending at the moment of the check (a dispatch wake raised by a cancel or restart runs asynchronously, so
        /// "no mission is Assigned" can be true before this mission is admitted at all).
        /// </summary>
        /// <param name="client">Authenticated client.</param>
        /// <param name="missionId">Mission id.</param>
        /// <param name="status">Status to wait for.</param>
        /// <param name="token">Cancellation token.</param>
        /// <param name="timeoutSeconds">Longest wait; on timeout the last read is returned.</param>
        /// <returns>The last mission read.</returns>
        /// <exception cref="ArgumentNullException">client or missionId is null.</exception>
        public static async Task<Mission> WaitForStatusAsync(HttpClient client, string missionId, MissionStatusEnum status, CancellationToken token = default, int timeoutSeconds = 20)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            if (String.IsNullOrWhiteSpace(missionId)) throw new ArgumentNullException(nameof(missionId));
            DateTime deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);
            Mission? last = null;
            while (true)
            {
                using HttpResponseMessage response = await client.GetAsync("/api/v1/missions/" + missionId, token).ConfigureAwait(false);
                if (response.IsSuccessStatusCode)
                {
                    last = await JsonHelper.DeserializeAsync<Mission>(response).ConfigureAwait(false);
                    if (last.Status == status) return last;
                }

                if (DateTime.UtcNow >= deadline) break;
                await Task.Delay(100, token).ConfigureAwait(false);
            }

            return last ?? throw new InvalidOperationException("mission " + missionId + " could not be read");
        }

        /// <summary>Wait until no mission visible to <paramref name="client"/> is Assigned, or the timeout passes.</summary>
        /// <param name="client">Authenticated client.</param>
        /// <param name="token">Cancellation token.</param>
        /// <param name="timeoutSeconds">Most seconds to wait.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="client"/> is null.</exception>
        public static async Task SettleAsync(HttpClient client, CancellationToken token = default, int timeoutSeconds = 20)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            DateTime deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);
            while (DateTime.UtcNow < deadline)
            {
                using HttpResponseMessage response = await client.GetAsync("/api/v1/missions?status=Assigned&maxResults=1", token).ConfigureAwait(false);
                if (response.IsSuccessStatusCode && (await JsonHelper.DeserializeAsync<EnumerationResult<Mission>>(response).ConfigureAwait(false)).TotalRecords == 0) return;
                await Task.Delay(100, token).ConfigureAwait(false);
            }
        }
    }
}
