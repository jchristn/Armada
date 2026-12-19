namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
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
        /// The tool that finds and calls the tools a list leaves out.
        /// </summary>
        public const string FindTool = "find_tools";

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
        public const long ExecutiveListTokens = 14500;

        /// <summary>
        /// Budget of the turn of any other employee that directs work: its tools and its prompt.
        /// </summary>
        public const long ManagerTokens = 12000;

        /// <summary>
        /// The part of <see cref="ManagerTokens"/> its tools may take.
        /// </summary>
        public const long ManagerListTokens = 7300;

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
            "enumerate", "whoami", "read_incoming", "ack_incoming_item", "armada_submit_wake_outcome",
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
            "armada_submit_wake_outcome", "read_incoming", "ack_incoming_item",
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
        private static readonly string[] _Last = { "blackbox", "battery", "model_alert", "failure_cause", "gate_report", "model_probe", "stage_outcome", "model_scorecard", "reliability" };

        #endregion

        #region Public-Methods

        /// <summary>
        /// What a person's credential is sent: everything, as far as the budget goes.
        /// </summary>
        /// <returns>The plan.</returns>
        public static ToolOfferPlan ForPerson()
        {
            return new ToolOfferPlan(PersonTokens, _Person, true);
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
            first.Add("put_artifact");
            first.AddRange(held);
            return new ToolOfferPlan(ContributorTokens, first.Distinct(StringComparer.Ordinal).ToList(), false);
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
