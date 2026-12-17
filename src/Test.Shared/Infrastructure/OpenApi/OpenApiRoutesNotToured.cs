namespace Test.Shared.Infrastructure.OpenApi
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// Routes that <see cref="OpenApiRouteTour"/> does not reach with a success answer, with the reason. Those an E2E
    /// suite calls are checked there instead, because the clients of the E2E fixtures check every answer too.
    /// </summary>
    public static class OpenApiRoutesNotToured
    {
        /// <summary>
        /// Routes by reason, without /api/v1/.
        /// </summary>
        public static IReadOnlyDictionary<string, string[]> ByReason { get; } = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "It stops, replaces or empties the server.", new string[]
            {
                "POST restore",
                "POST server/rebuild",
                "POST server/reset",
                "POST server/restart",
                "POST server/rollback",
                "POST server/stop"
            } },
            { "It calls GitHub.", new string[]
            {
                "POST check-runs/sync/github-actions",
                "GET missions/{id}/github/pull-request",
                "POST missions/{id}/github/pull-request/checks/enumerate",
                "POST missions/{id}/github/pull-request/comments/enumerate",
                "POST missions/{id}/github/pull-request/reviews/enumerate",
                "POST objectives/import/github",
                "POST releases/{id}/github/pull-requests/enumerate"
            } },
            { "It runs git, a command or a terminal on this machine, or scans it.", new string[]
            {
                "POST check-runs",
                "POST check-runs/{id}/retry",
                "POST deployments/{id}/approve",
                "POST deployments/{id}/rollback",
                "POST deployments/{id}/verify",
                "POST fleet-action-runs/{id}/cancel",
                "GET fleet-action-runs/{id}/targets/{targetId}",
                "POST fleet-actions/run",
                "POST runtime-logins/{id}/open-terminal",
                "POST vessels/import",
                "POST workspace/vessels/{vesselId}/open-terminal"
            } },
            { "It calls a model endpoint, a price list or an account of a vendor.", new string[]
            {
                "POST captains/{id}/usage/capture",
                "POST model-endpoints/health-check",
                "POST model-endpoints/{id}/evaluate",
                "POST model-endpoints/{id}/validate",
                "POST runtime-logins/adopt",
                "PUT runtime-logins/{id}/api-key",
                "POST runtime-logins/{id}/drain",
                "POST runtime-logins/{id}/import",
                "POST runtime-logins/{id}/verify",
                "GET runtimes/mux/endpoints/{name}",
                "POST usage/pricing/refresh"
            } },
            { "It needs a captain at work, and the answer depends on how far it is.", new string[]
            {
                "POST ask/threads/{id}/actions",
                "POST ask/threads/{id}/cancel",
                "POST ask/threads/{id}/messages",
                "POST ask/threads/{id}/messages/{messageId}/tool-calls/enumerate",
                "POST ask/threads/{id}/proposals/{pid}/approve",
                "POST ask/threads/{id}/proposals/{pid}/reject",
                "POST ask/threads/{id}/summarize",
                "GET ask/threads/{id}/work/{workId}",
                "POST ask/threads/{id}/work/{workId}/missions/enumerate",
                "POST ask/threads/{id}/work/{workId}/targets/enumerate",
                "POST backlog/{id}/refinement-sessions",
                "POST captains/{id}/chat",
                "POST captains/{id}/evaluate",
                "GET cli-permissions/requests/{id}",
                "POST cli-permissions/requests/{id}/decide",
                "GET docks/{id}",
                "DELETE docks/{id}",
                "DELETE docks/{id}/purge",
                "POST docks/{id}/repair",
                "POST docks/{id}/unstick",
                "POST harbors/{id}/jobs/{jobId}/stop",
                "POST harbors/{id}/probe",
                "GET jobs/{id}",
                "POST jobs/{id}/cancel",
                "POST merge-queue/purge",
                "POST merge-queue/{id}/process",
                "DELETE merge-queue/{id}/purge",
                "GET missions/{id}/diff",
                "GET missions/{id}/instructions",
                "POST missions/{id}/restart",
                "POST missions/{id}/retry-landing",
                "POST missions/{id}/review/approve",
                "POST missions/{id}/review/deny",
                "GET objective-refinement-sessions/{id}",
                "DELETE objective-refinement-sessions/{id}",
                "POST objective-refinement-sessions/{id}/apply",
                "POST objective-refinement-sessions/{id}/messages",
                "POST objective-refinement-sessions/{id}/messages/enumerate",
                "POST objective-refinement-sessions/{id}/stop",
                "POST objective-refinement-sessions/{id}/summarize",
                "POST objectives/{id}/refinement-sessions",
                "POST planning-sessions/{id}/dispatch",
                "POST planning-sessions/{id}/messages",
                "POST planning-sessions/{id}/stop-turn",
                "POST planning-sessions/{id}/summarize",
                "POST vessels/import/batches/{id}/categorize",
                "POST vessels/import/batches/{id}/fleet-recommendations/apply",
                "POST vessels/{id}/build-context",
                "GET voyages/{id}/blackbox",
                "GET voyages/{id}/blackbox/brief",
                "DELETE voyages/{id}/purge"
            } },
            { "It needs a row that only finished work writes; the suite of the feature seeds one.", new string[]
            {
                "POST blackbox/backfill",
                "GET blackbox/fingerprints/{fingerprint}/trend",
                "POST blackbox/gc",
                "POST blackbox/purge",
                "POST blackbox/storage/migrate",
                "GET blackbox/storage/migrations/{id}",
                "GET blackbox/{id}/diff/{otherId}",
                "POST blackbox/{id}/export-fixture",
                "GET blackbox/{id}/objects/{name}",
                "POST blackbox/{id}/recommendations/{recommendationId}/apply",
                "POST blackbox/{id}/recovery/{pathId}",
                "GET blackbox/{id}/sections/{section}",
                "GET captain-selection-decisions/{id}",
                "GET captain-selection-decisions/{id}/candidates",
                "POST captain-selection-decisions/{id}/candidates/enumerate",
                "GET handoff-artifacts/{id}",
                "POST missions/{id}/captain-selection/recovery",
                "GET model-alerts/{id}",
                "POST model-alerts/{id}/apply",
                "POST model-alerts/{id}/ignore",
                "GET model-probe-runs/{id}",
                "POST model-probe-runs/{id}/cancel",
                "GET model-profiles/{id}",
                "PUT model-profiles/{id}",
                "PUT model-profiles/{id}/revisions/{revisionId}/compatible-with",
                "GET model-profiles/{id}/scorecard",
                "GET stage-outcomes/{id}",
                "PUT stage-outcomes/{id}/cause",
                "POST stage-outcomes/{id}/rule"
            } },
            { "It changes battery packs, which are files that every run shares.", new string[]
            {
                "POST battery/packs",
                "DELETE battery/packs/{packId}",
                "PUT battery/packs/{packId}/files",
                "DELETE battery/packs/{packId}/files",
                "PUT battery/packs/{packId}/manifest",
                "POST battery/runs",
                "GET battery/runs/{id}",
                "POST battery/runs/{id}/cancel",
                "GET battery/runs/{id}/results",
                "POST battery/runs/{id}/results/enumerate"
            } },
            { "It changes a shared sign-in or a built-in template.", new string[]
            {
                "PUT account/password",
                "POST onboarding",
                "POST prompt-templates/{name}/reset"
            } }
        };

        /// <summary>
        /// The routes among them whose success answer no E2E or client suite sees either, with the reason. Their schemas
        /// are compared with the serializer only (E2E.OpenApi.schemas_match_the_serializer).
        /// </summary>
        public static IReadOnlyDictionary<string, string[]> ReachedByNoSuite { get; } = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "Success stops, rebuilds or empties the server the suites share.", new string[]
            {
                "POST server/rebuild", "POST server/reset", "POST server/rollback", "POST server/stop"
            } },
            { "Success needs a connected Harbor, a terminal or an installed mux.", new string[]
            {
                "POST harbors/{id}/jobs/{jobId}/stop", "POST harbors/{id}/probe", "POST runtime-logins/{id}/open-terminal", "GET runtimes/mux/endpoints/{name}"
            } },
            { "Success needs a dock, a landing or a run in a state that lasts a moment; the service suites cover the act.", new string[]
            {
                "DELETE docks/{id}/purge", "POST docks/{id}/repair", "POST docks/{id}/unstick", "DELETE merge-queue/{id}/purge", "POST missions/{id}/retry-landing",
                "POST fleet-action-runs/{id}/cancel", "POST ask/threads/{id}/work/{workId}/targets/enumerate", "POST blackbox/{id}/recommendations/{recommendationId}/apply"
            } },
            { "The fixtures sign in with a key, which has no password to change.", new string[] { "PUT account/password" } }
        };

        /// <summary>
        /// The routes of <see cref="ByReason"/> as operations of the document, for example "GET /api/v1/docks/{id}".
        /// </summary>
        /// <returns>Operations.</returns>
        public static HashSet<string> Operations()
        {
            return ByReason.Values.SelectMany(routes => routes).Select(route => route.Replace(" ", " /api/v1/", StringComparison.Ordinal)).ToHashSet(StringComparer.Ordinal);
        }
    }
}
