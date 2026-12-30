namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The tool list budgets (AG-0.28) and the tools each kind of caller is sent first. A harness puts every listed tool in
    /// front of the model on every turn, so a list that grows with the catalog fills the window of a local model. A list
    /// decides only what is shown: what a caller may do is decided at the call.
    /// </summary>
    public static class ToolOffers
    {
        #region Public-Members

        /// <summary>
        /// The tool that searches the tools a list leaves out. It runs none of them, so a person can allow it for good.
        /// </summary>
        public const string FindTool = "find_tools";

        /// <summary>
        /// The tool that calls a tool which only reads and is not in the list.
        /// </summary>
        public const string CallReadTool = "call_read_tool";

        /// <summary>
        /// The tool that calls a tool which changes something and is not in the list.
        /// </summary>
        public const string CallActingTool = "call_acting_tool";

        /// <summary>
        /// Budget of the list a person's harness gets, the employees offered as tools included.
        /// </summary>
        public const long PersonTokens = 90000;

        /// <summary>
        /// Budget of an executive's turn: its tools and its prompt.
        /// </summary>
        public const long ExecutiveTokens = 20000;

        /// <summary>
        /// The part of <see cref="ExecutiveTokens"/> its tools may take.
        /// </summary>
        public const long ExecutiveListTokens = 15100;

        /// <summary>
        /// Budget of the turn of any other employee that directs work: its tools and its prompt.
        /// </summary>
        public const long ManagerTokens = 12200;

        /// <summary>
        /// The part of <see cref="ManagerTokens"/> its tools may take.
        /// </summary>
        public const long ManagerListTokens = 7600;

        /// <summary>
        /// Budget of the list of a mission, and of a turn that answers a consult.
        /// </summary>
        public const long ContributorTokens = 6000;

        /// <summary>
        /// Tools an executive's turn and wake are sent, most needed first.
        /// </summary>
        public static readonly IReadOnlyList<string> Executive = new List<string>
        {
            CliPermissionPolicyResolver.PromptToolName,
            "ask_user", "enumerate", "whoami", "read_incoming", "ack_incoming_item", "armada_submit_wake_outcome", OneTimeWakeService.ScheduleTool,
            "find_employees", "get_agent_card", "get_employee", "get_organization_tree",
            "assign_work", "get_agent_task", "consult_employee", "get_consult", "send_message",
            "escalate", "get_escalation", "answer_escalation", "get_dispute", "decide_dispute",
            "request_authority", "grant_authority", "act_for_team", "freeze",
            "dispatch", "voyage_status", "mission_status", "get_mission_log", "cancel_mission",
            "get_objective", "get_vessel", "file_report", "get_report", "search_memory", "create_memory"
        }.AsReadOnly();

        /// <summary>
        /// Tools the turn of a manager, or of another employee without an office, is sent, most needed first.
        /// </summary>
        public static readonly IReadOnlyList<string> Manager = new List<string>
        {
            CliPermissionPolicyResolver.PromptToolName,
            "armada_submit_wake_outcome", "read_incoming", "ack_incoming_item", OneTimeWakeService.ScheduleTool,
            "assign_work", "get_agent_task", "answer_escalation", "escalate", "consult_employee", "get_consult", "send_message",
            "decide_dispute", "request_authority", "act_for_team", "whoami", "find_employees", "get_agent_card",
            "voyage_status", "mission_status", "get_mission_log", "search_memory", "file_report", "get_objective"
        }.AsReadOnly();

        /// <summary>
        /// Tools a turn that answers a consult is sent. It reads, and may ask somebody else.
        /// </summary>
        public static readonly IReadOnlyList<string> Consult = new List<string>
        {
            CliPermissionPolicyResolver.PromptToolName,
            "consult_employee", "get_consult", "enumerate", "search_memory", "get_memory", "find_employees", "get_agent_card", "get_employee",
            "mission_status", "voyage_status", "get_mission_log", "get_mission_diff", "get_objective", "get_vessel", "get_report"
        }.AsReadOnly();

        #endregion

        #region Private-Members

        // Diagnosis and measurement of models: a person's list leaves these out first, because they are the longest and the
        // least used. get_blackbox stays, because it is where a failure is read first.
        private static readonly string[] _Person = { "get_blackbox" };

        // Acts that end, take back or publish something, beyond those declared as Delete, Admin or Approve.
        private static readonly string[] _DestructivePrefixes = { "cancel_", "delete_", "deny_", "disconnect_", "purge_", "reject_", "remove_", "reset_", "retire_", "revert_", "revoke_", "rollback_", "stop_" };
        private static readonly string[] _Destructive = { "post_outward", "post_to_chat", "process_merge_entry", "process_merge_queue", "publish_package", "run_blackbox_gc", "start_release_workflow" };
        private static readonly string[] _Last = { "blackbox", "battery", "model_alert", "failure_cause", "gate_report", "model_probe", "stage_outcome", "model_scorecard", "reliability" };

        #endregion

        #region Public-Methods

        /// <summary>
        /// What a person's credential is sent: everything, as far as the budget goes. The destructive tools come first, because a
        /// harness asks for permission by the name of a tool, and an answer for a destructive one must be about that one.
        /// </summary>
        /// <returns>The plan.</returns>
        public static ToolOfferPlan ForPerson()
        {
            return new ToolOfferPlan(PersonTokens, _Person.Concat(McpToolAuthorizationRegistry.GetDeclaredTools().Where(IsDestructive)).ToList(), true);
        }

        /// <summary>
        /// What an employee's turn is sent.
        /// </summary>
        /// <param name="hasOffice">Whether the employee is an executive.</param>
        /// <param name="held">The tools of the authority it holds.</param>
        /// <returns>The plan.</returns>
        /// <exception cref="ArgumentNullException">Thrown when held is null.</exception>
        public static ToolOfferPlan ForTurn(bool hasOffice, IEnumerable<string> held)
        {
            ArgumentNullException.ThrowIfNull(held);
            return new ToolOfferPlan(hasOffice ? ExecutiveListTokens : ManagerListTokens, (hasOffice ? Executive : Manager).Concat(held).Distinct(StringComparer.Ordinal).ToList(), false);
        }

        /// <summary>
        /// What a turn that answers a consult is sent.
        /// </summary>
        /// <returns>The plan.</returns>
        public static ToolOfferPlan ForConsult()
        {
            return new ToolOfferPlan(ContributorTokens, Consult, false);
        }

        /// <summary>
        /// What a mission is sent: the tools of its duty, then those of the authority its employee holds.
        /// </summary>
        /// <param name="mission">Mission, or null when it is gone.</param>
        /// <param name="held">The tools of the authority it holds.</param>
        /// <returns>The plan.</returns>
        /// <exception cref="ArgumentNullException">Thrown when held is null.</exception>
        public static ToolOfferPlan ForMission(Mission? mission, IEnumerable<string> held)
        {
            ArgumentNullException.ThrowIfNull(held);
            IEnumerable<string> duty = mission == null ? DutyToolScope.CommonTools : DutyToolScope.ForMission(mission);
            List<string> first = new List<string> { CliPermissionPolicyResolver.PromptToolName };
            string? submit = mission == null ? null : StageSubmissionTools.ToolForDuty(DutyResolver.OfOrBuild(mission));
            if (submit != null) first.Add(submit);
            first.AddRange(duty);
            // Its instructions name both: a stage is handed files, and hands files on.
            first.AddRange(DutyToolScope.ArtifactTools);
            first.AddRange(held);
            return new ToolOfferPlan(ContributorTokens, first.Distinct(StringComparer.Ordinal).ToList(), false);
        }

        /// <summary>
        /// Whether a tool is one that searches for other tools or calls them.
        /// </summary>
        /// <param name="toolName">Tool, without a client's prefix.</param>
        /// <returns>True for find_tools, call_read_tool and call_acting_tool.</returns>
        public static bool IsReach(string? toolName)
        {
            return toolName == FindTool || toolName == CallReadTool || toolName == CallActingTool;
        }

        /// <summary>
        /// Whether a tool deletes, ends, takes back, approves or publishes something, or performs an act that is for people only.
        /// </summary>
        /// <param name="toolName">Tool, without a client's prefix.</param>
        /// <returns>True when it is destructive. A tool with no declaration is not: it is an employee offered as a tool.</returns>
        /// <exception cref="ArgumentNullException">Thrown when toolName is null.</exception>
        public static bool IsDestructive(string toolName)
        {
            ArgumentNullException.ThrowIfNull(toolName);
            if (!McpToolAuthorizationRegistry.TryGet(toolName, out AuthorizationRequirement? requirement) || requirement!.ActionClass == ToolActionClassEnum.Read) return false;
            return requirement.Operation == ResourceOperationEnum.Delete || requirement.Operation == ResourceOperationEnum.Admin
                || requirement.ActionClass == ToolActionClassEnum.Approve || requirement.PersonOnly.Count > 0
                || _Destructive.Contains(toolName, StringComparer.Ordinal) || _DestructivePrefixes.Any(p => toolName.StartsWith(p, StringComparison.Ordinal));
        }

        /// <summary>
        /// Whether a tool is one of those a list leaves out first.
        /// </summary>
        /// <param name="toolName">Tool.</param>
        /// <returns>True when it goes last.</returns>
        /// <exception cref="ArgumentNullException">Thrown when toolName is null.</exception>
        public static bool IsLast(string toolName)
        {
            ArgumentNullException.ThrowIfNull(toolName);
            return _Last.Any(part => toolName.Contains(part, StringComparison.Ordinal));
        }

        #endregion
    }
}
