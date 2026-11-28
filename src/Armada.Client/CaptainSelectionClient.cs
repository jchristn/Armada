namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>Typed usage-selection history and read-only previews; settings use the shared settings contract.</summary>
    public sealed class CaptainSelectionClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal CaptainSelectionClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        /// <summary>Authorize or revoke recovery for a Pending mission with an audited administrator reason and revision.</summary>
        [DashboardExport("authorizeCaptainSelectionRecovery")]
        public Task<UsageSelectionRecovery?> AuthorizeRecoveryAsync(string missionId, UsageSelectionRecoveryRequest request, CancellationToken token = default)
            => _Transport.PostAsync<UsageSelectionRecovery>("/api/v1/missions/" + Uri.EscapeDataString(missionId) + "/captain-selection/recovery", request, null, token);

        /// <summary>Read current attempt separately from the mission's latest retained decision.</summary>
        [DashboardExport("getCaptainSelection")]
        public Task<CaptainSelectionSummary?> GetAsync(string missionId, CancellationToken token = default)
            => _Transport.GetAsync<CaptainSelectionSummary>("/api/v1/missions/" + Uri.EscapeDataString(missionId) + "/captain-selection", null, token);

        /// <summary>Read a scoped decision page, with filters evaluated before counts.</summary>
        [DashboardExport("getCaptainSelectionHistory")]
        public Task<EnumerationResult<CaptainSelectionDecisionView>?> GetHistoryAsync(string missionId, CaptainSelectionHistoryQuery? query = null, CancellationToken token = default)
        {
            query ??= new CaptainSelectionHistoryQuery();
            List<string> parts = new List<string> { "pageNumber=" + query.PageNumber.ToString(CultureInfo.InvariantCulture), "pageSize=" + query.PageSize.ToString(CultureInfo.InvariantCulture) };
            if (query.Trigger != null) parts.Add("trigger=" + Uri.EscapeDataString(query.Trigger));
            if (query.Outcome != null) parts.Add("outcome=" + Uri.EscapeDataString(query.Outcome));
            if (query.FromUtc.HasValue) parts.Add("from=" + Uri.EscapeDataString(query.FromUtc.Value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)));
            if (query.ToUtc.HasValue) parts.Add("to=" + Uri.EscapeDataString(query.ToUtc.Value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)));
            return _Transport.GetAsync<EnumerationResult<CaptainSelectionDecisionView>>("/api/v1/missions/" + Uri.EscapeDataString(missionId) + "/captain-selection/history?" + String.Join("&", parts), null, token);
        }

        /// <summary>Preview current routing/evidence without captures, history writes, claims or launches.</summary>
        [DashboardExport("previewCaptainSelection")]
        public Task<CaptainSelectionPreview?> PreviewAsync(string missionId, int pageNumber = 1, int pageSize = 25, CancellationToken token = default)
            => _Transport.PostAsync<CaptainSelectionPreview>("/api/v1/missions/" + Uri.EscapeDataString(missionId) + "/captain-selection/preview?" + SelectionPaging(pageNumber, pageSize, null), new object(), null, token);

        /// <summary>
        /// POST /api/v1/captain-selection/preview: who would run work for a captain target (and optional persona, vessel
        /// and tier) right now, and the runner-up, without a mission. Never writes, reserves or launches. Tenant and user
        /// come from the caller.
        /// </summary>
        /// <param name="request">Target, persona and scope, for example kind Runtime, runtime ClaudeCode, strategy
        /// MostRemainingAllowance for "lowest usage Claude Code".</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preview; MissionId is empty.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (400 for an invalid target, 404 for a captain or login outside the caller's scope), timeout, or transport failure.</exception>
        [DashboardExport("previewCaptainTargetSelection")]
        public Task<CaptainSelectionPreview?> PreviewAsync(CaptainTargetPreviewRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<CaptainSelectionPreview>("/api/v1/captain-selection/preview", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/captain-selection/persona-priorities/preview: "matches now" per persona captain priority. For each
        /// row of the persona's saved list, or of the unsaved <c>CaptainPriorities</c> sent while editing, the captains it
        /// matches, how many pass the router's eligibility rules and how many have a free slot. Never writes, reserves or
        /// launches. Tenant and user come from the caller.
        /// </summary>
        /// <param name="request">Persona, optional unsaved priorities and policies, vessel and tier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The per-row counts.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (400 for an invalid matcher, 404 for a vessel outside the caller's scope), timeout, or transport failure.</exception>
        [DashboardExport("previewPersonaPriorities")]
        public Task<PersonaPriorityPreview?> PreviewPersonaPrioritiesAsync(PersonaPriorityPreviewRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<PersonaPriorityPreview>("/api/v1/captain-selection/persona-priorities/preview", request, null, token);
        }

        /// <summary>Read retained immutable decision detail. Explicit cross-tenant scope requires a global administrator.</summary>
        [DashboardExport("getCaptainSelectionDecision")]
        public Task<CaptainSelectionDecisionDetail?> GetDecisionAsync(string decisionId, string? tenantId = null, int pageNumber = 1, int pageSize = 25, CancellationToken token = default)
            => _Transport.GetAsync<CaptainSelectionDecisionDetail>("/api/v1/captain-selection-decisions/" + Uri.EscapeDataString(decisionId) + "?" + SelectionPaging(pageNumber, pageSize, tenantId), null, token);

        /// <summary>Page visible candidate explanations, excluding internal account identities.</summary>
        [DashboardExport("getCaptainSelectionCandidates")]
        public Task<EnumerationResult<CaptainSelectionCandidateView>?> GetCandidatesAsync(string decisionId, string? tenantId = null, int pageNumber = 1, int pageSize = 25, CancellationToken token = default)
            => _Transport.GetAsync<EnumerationResult<CaptainSelectionCandidateView>>("/api/v1/captain-selection-decisions/" + Uri.EscapeDataString(decisionId) + "/candidates?" + SelectionPaging(pageNumber, pageSize, tenantId), null, token);

        private static string SelectionPaging(int pageNumber, int pageSize, string? tenantId)
            => "pageNumber=" + pageNumber.ToString(CultureInfo.InvariantCulture) + "&pageSize=" + pageSize.ToString(CultureInfo.InvariantCulture)
                + (tenantId == null ? "" : "&tenantId=" + Uri.EscapeDataString(tenantId));
    }
}
