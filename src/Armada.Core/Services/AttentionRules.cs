namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;

    /// <summary>
    /// Every act of a person that the attention ledger records. A route that lets a person answer an item or step into open
    /// work gets a line here.
    /// </summary>
    public static class AttentionRules
    {
        #region Public-Members

        /// <summary>
        /// The acts.
        /// </summary>
        public static IReadOnlyList<AttentionRule> All { get; } = new List<AttentionRule>
        {
            // Answers to an item that waited
            Rule("POST", "/api/v1/conversations/{id}/proposals/{pid}/approve", "pid", "approve_proposal", "proposalId", AttentionItemKindEnum.Proposal, AttentionActEnum.Approved),
            Rule("POST", "/api/v1/conversations/{id}/proposals/{pid}/deny", "pid", "deny_proposal", "proposalId", AttentionItemKindEnum.Proposal, AttentionActEnum.Rejected),
            Rule("POST", "/api/v1/hire-requests/{id}/approve", "id", null, null, AttentionItemKindEnum.Proposal, AttentionActEnum.Approved),
            Rule("POST", "/api/v1/hire-requests/{id}/deny", "id", null, null, AttentionItemKindEnum.Proposal, AttentionActEnum.Rejected),
            Rule("POST", "/api/v1/cli-permissions/requests/{id}/decide", "id", "decide_cli_permission_request", "requestId", AttentionItemKindEnum.CliPermission, AttentionActEnum.Approved),
            Rule("POST", "/api/v1/missions/{id}/review/approve", "id", "approve_mission_review", "missionId", AttentionItemKindEnum.MissionReview, AttentionActEnum.Approved),
            Rule("POST", "/api/v1/missions/{id}/review/deny", "id", "deny_mission_review", "missionId", AttentionItemKindEnum.MissionReview, AttentionActEnum.Rejected),
            Rule("POST", "/api/v1/deployments/{id}/approve", "id", "approve_deployment", "deploymentId", AttentionItemKindEnum.Deployment, AttentionActEnum.Approved),
            Rule("POST", "/api/v1/deployments/{id}/deny", "id", "deny_deployment", "deploymentId", AttentionItemKindEnum.Deployment, AttentionActEnum.Rejected),
            Rule("POST", "/api/v1/release-approvals/{id}/approve", "id", null, null, AttentionItemKindEnum.ReleaseApproval, AttentionActEnum.Approved),
            Rule("POST", "/api/v1/release-approvals/{id}/deny", "id", null, null, AttentionItemKindEnum.ReleaseApproval, AttentionActEnum.Rejected),
            Rule("POST", "/api/v1/propagations/{id}/settle", "id", null, null, AttentionItemKindEnum.Propagation, AttentionActEnum.Closed),
            Rule("POST", "/api/v1/model-alerts/{id}/apply", "id", "apply_model_alert_action", "id", AttentionItemKindEnum.ModelAlert, AttentionActEnum.Applied),
            Rule("POST", "/api/v1/model-alerts/{id}/ignore", "id", "ignore_model_alert", "id", AttentionItemKindEnum.ModelAlert, AttentionActEnum.Dismissed),

            Rule("POST", "/api/v1/standing-orders/{id}/resume", "id", "resume_standing_order", "standingOrderId", AttentionItemKindEnum.StandingOrder, AttentionActEnum.Released),
            Rule("POST", "/api/v1/standing-orders/{id}/pause", "id", "pause_standing_order", "standingOrderId", AttentionItemKindEnum.StandingOrder, AttentionActEnum.Dismissed),
            Rule("POST", "/api/v1/escalations/{id}/answer", "id", "answer_escalation", "escalationId", AttentionItemKindEnum.Escalation, AttentionActEnum.Answered),
            Rule("POST", "/api/v1/disputes/{id}/decide", "id", "decide_dispute", "findingId", AttentionItemKindEnum.Dispute, AttentionActEnum.Answered),

            Rule("POST", "/api/v1/conversations/{id}/questions/{questionSetId}/answer", "questionSetId", null, null, AttentionItemKindEnum.Question, AttentionActEnum.Answered),
            Rule("POST", "/api/v1/conversations/{id}/questions/{questionSetId}/dismiss", "questionSetId", null, null, AttentionItemKindEnum.Question, AttentionActEnum.Dismissed),

            // Interventions in open work
            Rule("POST", "/api/v1/missions/{id}/restart", "id", "restart_mission", "missionId", AttentionItemKindEnum.Mission, AttentionActEnum.Retried),
            Rule("POST", "/api/v1/missions/{id}/retry-landing", "id", "retry_landing", "missionId", AttentionItemKindEnum.Mission, AttentionActEnum.Retried),
            Rule("PUT", "/api/v1/missions/{id}", "id", "update_mission", "missionId", AttentionItemKindEnum.Mission, AttentionActEnum.Edited),
            Rule("PUT", "/api/v1/missions/{id}/status", "id", "transition_mission_status", "missionId", AttentionItemKindEnum.Mission, AttentionActEnum.Edited),
            Rule("DELETE", "/api/v1/missions/{id}", "id", "cancel_mission", "missionId", AttentionItemKindEnum.Mission, AttentionActEnum.Cancelled),
            Rule("DELETE", "/api/v1/voyages/{id}", "id", "cancel_voyage", "voyageId", AttentionItemKindEnum.Voyage, AttentionActEnum.Cancelled),
            Rule("DELETE", "/api/v1/merge-queue/{id}", "id", "cancel_merge", "entryId", AttentionItemKindEnum.MergeEntry, AttentionActEnum.Cancelled),
            Rule("POST", "/api/v1/conversations/{id}/messages", "id", "send_conversation_message", "conversationId", AttentionItemKindEnum.Conversation, AttentionActEnum.Messaged),
            Rule("POST", "/api/v1/employees/{id}/revisions/{number}/rollback", "id", "rollback_employee", "employeeId", AttentionItemKindEnum.Employee, AttentionActEnum.RolledBack),
            Rule("POST", "/api/v1/employees/{id}/authority", "id", null, null, AttentionItemKindEnum.Employee, AttentionActEnum.Edited),
            Rule("DELETE", "/api/v1/employees/{id}/authority/{itemId}", "id", "revoke_authority", "employeeId", AttentionItemKindEnum.Employee, AttentionActEnum.Edited),
            Rule("PUT", "/api/v1/employees/{id}/locks", "id", null, null, AttentionItemKindEnum.Employee, AttentionActEnum.Edited),
            Rule("DELETE", "/api/v1/employees/{id}/locks", "id", null, null, AttentionItemKindEnum.Employee, AttentionActEnum.Edited),
            Rule("POST", "/api/v1/employees/{id}/restore", "id", null, null, AttentionItemKindEnum.Employee, AttentionActEnum.Edited),
            // A changed Agent Card and an announced draft wait for a person (AG-4.13, AG-4.14).
            Rule("POST", "/api/v1/remote-employees/{id}/accept-card", "id", null, null, AttentionItemKindEnum.Employee, AttentionActEnum.Approved),
            Rule("POST", "/api/v1/remote-employees/{id}/hire", "id", null, null, AttentionItemKindEnum.Employee, AttentionActEnum.Approved),
            // Only the release of a guard's freeze answers an item; the freeze itself records who placed it, when and why.
            Rule("POST", "/api/v1/freezes/{id}/release", "id", "unfreeze", "freezeId", AttentionItemKindEnum.Freeze, AttentionActEnum.Released),
            Rule("POST", "/api/v1/lineages/{id}/close", "id", null, null, AttentionItemKindEnum.Lineage, AttentionActEnum.Closed),
            Rule("POST", "/api/v1/findings/{id}/dispose", "id", "dispose_finding", "findingId", AttentionItemKindEnum.Finding, AttentionActEnum.Edited),
            Rule("POST", "/api/v1/findings/{id}/verify", "id", "verify_finding", "findingId", AttentionItemKindEnum.Finding, AttentionActEnum.Approved),
            Rule("POST", "/api/v1/findings/{id}/reopen", "id", null, null, AttentionItemKindEnum.Finding, AttentionActEnum.Rejected)
        };

        #endregion

        #region Private-Members

        private static readonly Dictionary<string, AttentionRule> _ByRoute = All.ToDictionary(rule => rule.Method + " " + rule.Route, StringComparer.Ordinal);
        private static readonly Dictionary<string, AttentionRule> _ByTool = All.Where(rule => rule.Tool != null).ToDictionary(rule => rule.Tool!, StringComparer.Ordinal);

        #endregion

        #region Public-Methods

        /// <summary>
        /// The act a route does.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="template">Route template.</param>
        /// <returns>The rule, or null.</returns>
        public static AttentionRule? FindRoute(string method, string template)
        {
            return _ByRoute.TryGetValue(method + " " + template, out AttentionRule? rule) ? rule : null;
        }

        /// <summary>
        /// The act a tool does.
        /// </summary>
        /// <param name="name">Tool name.</param>
        /// <returns>The rule, or null.</returns>
        public static AttentionRule? FindTool(string name)
        {
            return _ByTool.TryGetValue(name ?? String.Empty, out AttentionRule? rule) ? rule : null;
        }

        #endregion

        #region Private-Methods

        private static AttentionRule Rule(string method, string route, string itemParameter, string? tool, string? toolArgument, AttentionItemKindEnum itemKind, AttentionActEnum act)
        {
            return new AttentionRule(method, route, itemParameter, tool, toolArgument, itemKind, act);
        }

        #endregion
    }
}
