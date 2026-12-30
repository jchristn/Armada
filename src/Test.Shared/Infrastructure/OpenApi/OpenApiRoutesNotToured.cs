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
            { "It renames and moves the employees that the other steps use. Services.CompanyReorganization and E2E.CompanyStructure adopt the company structure.", new string[]
            {
                "POST organization/company-structure/adopt"
            } },
            { "It tries a draft revision, and the only way to write one, a retune with a trial, starts that trial. Services.Trials calls it.", new string[]
            {
                "POST employees/{id}/trials"
            } },
            { "It belongs to a release that runs in the pipeline, and starting one runs captains. E2E.ReleasePipeline and E2E.PublishStage start, read, retry, cancel, answer and withdraw releases on loopback registries, and Services.PublishIntents abandons an intent.", new string[]
            {
                "GET releases/{id}/run",
                "POST releases/start",
                "POST releases/{id}/version",
                "POST releases/{id}/retry",
                "POST releases/{id}/cancel",
                "POST releases/{id}/withdraw",
                "GET release-approvals/{id}",
                "POST release-approvals/{id}/approve",
                "POST release-approvals/{id}/deny",
                "GET publish-intents/{id}",
                "POST publish-intents/{id}/abandon"
            } },
            { "Only a shipped release that other vessels use leaves a propagation to settle. Services.Propagations settles one.", new string[]
            {
                "POST propagations/{id}/settle"
            } },
            { "Its last part is a version and no id. Client.ContractPublishing takes one back.", new string[]
            {
                "DELETE objectives/{id}/versions/{version}"
            } },
            { "It reads the plan of a Plan stage, and the tour runs none. E2E.PlanFit reads one.", new string[]
            {
                "GET plans/{id}/fit"
            } },
            { "It changes a slice of a plan that waits to be dispatched, which only a Plan stage submits. Services.PlanFit changes one, and E2E.PlanFit checks its refusals.", new string[]
            {
                "PUT plans/{id}/slices/{n}/target"
            } },
            { "A move needs a second employee to move under, and the tour has one. Services.TreeOperations moves one.", new string[]
            {
                "POST employees/{id}/move"
            } },
            { "Only a call of an employee makes the row it reads, and the tour is a person. E2E.Records reads one.", new string[]
            {
                "GET audit/agents/{id}"
            } },
            { "It creates a repository and registers a vessel, which needs a repository host the tour has not configured. E2E.NewRepository calls it.", new string[]
            {
                "POST vessels/scaffold"
            } },
            { "Only an employee's run raises an escalation, and the tour is a person. Services.Escalations reads, answers and passes one up.", new string[]
            {
                "GET escalations/{id}", "POST escalations/{id}/answer", "POST escalations/{id}/pass-up"
            } },
            { "Only a finding that two employees argue over opens a dispute, and the tour is a person. Services.Disputes reads and decides one.", new string[]
            {
                "GET disputes/{id}", "POST disputes/{id}/decide"
            } },
            { "Only a call of an employee (assign_work) makes the task it reads, and the tour is a person. Services.AgentTasks reads one.", new string[]
            {
                "GET agent-tasks/{id}",
                "POST agent-tasks/{id}/cancel"
            } },
            { "The employee it asks must run turns or be an agent outside Armada, and the tour has neither. Client.ContractPeers and Services.RemoteEmployees ask one.", new string[]
            {
                "POST agent-tasks"
            } },
            { "It fetches an Agent Card from an agent outside Armada, or is called by a peer with its credential. Services.RemoteEmployees calls them against an in-process stand-in agent.", new string[]
            {
                "GET remote-employees/{id}",
                "POST remote-employees",
                "POST remote-employees/announcements",
                "POST remote-employees/{id}/accept-card",
                "POST remote-employees/{id}/hire",
                "POST remote-employees/{id}/refresh"
            } },
            { "Only a call of an employee (consult_employee) makes the consult it reads, and the tour is a person. E2E.ConsultReadOnly reads one.", new string[]
            {
                "GET consults/{id}"
            } },
            { "Only an employee raises the finding they act on, and the tour is a person. E2E.Findings carries one through its life.", new string[]
            {
                "GET findings/{id}",
                "POST findings/{id}/dispose",
                "POST findings/{id}/verify",
                "POST findings/{id}/reopen"
            } },
            { "Only an employee's hire past a guard, or without Hire authority, files a hire request, and the tour is a person. Services.Hiring reads and edits one.", new string[]
            {
                "GET hire-requests/{id}",
                "POST hire-requests/{id}/approve",
                "POST hire-requests/{id}/deny"
            } },
            { "Only a call of an employee (file_report) makes the report it reads, and the tour is a person. Services.Reports reads one.", new string[]
            {
                "GET reports/{id}"
            } },
            { "It sends a request to the endpoint, which the tour has nowhere to receive. Services.NotificationSender sends one to an in-process listener.", new string[]
            {
                "POST notification-endpoints/{id}/test"
            } },
            { "It starts a wake turn of an employee, which runs a captain. E2E.StandingOrders calls them on the scripted captain.", new string[]
            {
                "POST standing-orders/{id}/wake"
            } },
            { "Microsoft signs the call, and a chat account is linked by a message from the chat. Services.TeamsConnector and Services.Chat do both.", new string[]
            {
                "POST chat/connections/{id}/teams",
                "DELETE chat/people/{id}"
            } },
            { "A fire needs a signed delivery or a test that fires, which wakes an employee; the tour only asks what a test would start. E2E.Triggers posts signed deliveries and reads their fires.", new string[]
            {
                "POST triggers/{id}/webhook",
                "GET triggers/{id}/fires/{fireId}"
            } },
            { "Only a hosted Admiral has the notice it marks. E2E.TokenReveal calls it.", new string[]
            {
                "POST account-notices/{id}/sent"
            } },
            { "It signs the caller in, elevates or signs out, or needs a hosted Admiral: E2E.FirstCredential and E2E.Elevation call it.", new string[]
            {
                "POST account/elevate",
                "DELETE account/session",
                "POST credentials/enroll",
                "POST credentials/provisioning"
            } },
            { "It needs a release that has shipped, or a vessel on GitHub, and the tour's vessel is a local repository. E2E.Publishing calls them with GitHub answered by a stub.", new string[]
            {
                "POST propagations",
                "POST outward-posts",
                "GET releases/{id}/workflow",
                "POST releases/{id}/workflow"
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
            { "Turning on a standing approval takes a tenant admin's session with an elevation, and the tour runs with a key; revoking needs one it turned on (E2E.StandingApprovals covers both).", new string[]
            {
                "POST standing-approvals",
                "DELETE standing-approvals/{id}"
            } },
            { "Only the owner of a token may call it, in a session, and the tour runs with a key (E2E.DelegatedApproval covers it).", new string[]
            {
                "PUT credentials/{id}/approvals"
            } },
            { "Only a signed-in person may create an executive or change who is in its office, and the built-in one cannot be retired (E2E.Offices, E2E.ExecutiveCreation and Client.ContractExecutives cover them).", new string[]
            {
                "POST executives",
                "DELETE executives/{id}",
                "PUT executives/{id}/members/{userId}",
                "DELETE executives/{id}/members/{userId}"
            } },
            { "It needs a captain at work, and the answer depends on how far it is.", new string[]
            {
                "POST conversations/{id}/actions",
                "POST conversations/{id}/cancel",
                "POST conversations/{id}/captain-reassign",
                "POST conversations/{id}/messages",
                "POST conversations/{id}/tool-calls/enumerate",
                "POST conversations/{id}/proposals/{pid}/approve",
                "POST conversations/{id}/proposals/{pid}/deny",
                "POST conversations/{id}/questions/{questionSetId}/answer",
                "POST conversations/{id}/questions/{questionSetId}/dismiss",
                "GET inbox/{id}",
                "POST inbox/{id}/answer",
                "POST inbox/{id}/snooze",
                "POST conversations/{id}/summarize",
                "GET conversations/{id}/work/{workId}",
                "POST conversations/{id}/work/{workId}/missions/enumerate",
                "POST conversations/{id}/work/{workId}/targets/enumerate",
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
                "POST battery/reviewer-runs",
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
                "POST fleet-action-runs/{id}/cancel", "POST conversations/{id}/work/{workId}/targets/enumerate", "POST blackbox/{id}/recommendations/{recommendationId}/apply"
            } },
            { "Success needs a person's approval of the version, and nothing records one in the fixture. Services.ReleaseWorkflows starts one.", new string[] { "POST releases/{id}/workflow" } },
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
