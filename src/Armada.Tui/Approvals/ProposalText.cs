namespace Armada.Tui.Approvals
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Hiring;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;

    /// <summary>
    /// The card of a proposal in words: who asks, for what, why it asks, what is missing, and why this person is asked.
    /// Thread-safe (stateless).
    /// </summary>
    public static class ProposalText
    {
        #region Private-Members

        private const string _RetuneTool = "retune_employee";

        #endregion

        #region Public-Methods

        /// <summary>
        /// The lines of the card, without the exact arguments.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <param name="proposal">Proposal.</param>
        /// <param name="waitingPeer">The agent outside Armada whose task waits for the answer, or null.</param>
        /// <returns>Lines, translated.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static List<string> Lines(TuiContext context, Proposal proposal, string? waitingPeer = null)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(proposal);
            List<string> lines = new List<string>();
            Add(context, lines, "Who asks", Who(context, proposal));
            if (!String.IsNullOrEmpty(waitingPeer)) Add(context, lines, "Who is waiting", context.Loc.T("{{name}}, an agent from outside. Its task goes on once this is answered.", LocalizationArgs.Of("name", waitingPeer)));
            Add(context, lines, "For what", proposal.SummaryText);
            Add(context, lines, "Why it asks", proposal.ReasonText);
            AddOrganization(context, lines, proposal);
            if (proposal.MissingKind.HasValue) Add(context, lines, "Missing permission", context.Loc.T(PermissionText.Name(proposal.MissingKind.Value)));
            string? me = context.Session.Identity?.User?.Id;
            List<AuthorityApprover> approvers = proposal.Approvers ?? new List<AuthorityApprover>();
            AuthorityApprover? mine = approvers.FirstOrDefault(a => a.Kind == AuthorityApproverKindEnum.Person && a.Id == me);
            if (mine != null) Add(context, lines, "Why you", mine.Because);
            Add(context, lines, "Who else can answer", String.Join(", ", approvers.Where(a => !ReferenceEquals(a, mine)).Select(a => a.Name)));
            if (proposal.FilesChanged > 0)
                Add(context, lines, "Changes", "+" + proposal.LinesAdded + " -" + proposal.LinesRemoved + " (" + context.Loc.T("{{count}} files", LocalizationArgs.Of("count", proposal.FilesChanged)) + ")");
            return lines;
        }

        /// <summary>
        /// Who asks: the employee's name where it is known.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <param name="proposal">Proposal.</param>
        /// <returns>Name or id.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Who(TuiContext context, Proposal proposal)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(proposal);
            if (!String.IsNullOrEmpty(proposal.StandingAllow?.EmployeeName)) return proposal.StandingAllow.EmployeeName;
            return context.Names.Employee(proposal.EmployeeId ?? proposal.ExecutiveId) ?? context.Loc.T("Executive");
        }

        #endregion

        #region Private-Methods

        // A hire or a retune in words, so that nobody has to read the arguments to answer.
        private static void AddOrganization(TuiContext context, List<string> lines, Proposal proposal)
        {
            if (String.IsNullOrEmpty(proposal.ArgumentsText)) return;
            try
            {
                if (proposal.ToolName == HiringService.Tool) AddHire(context, lines, ArmadaJson.Deserialize<HireRequest>(proposal.ArgumentsText));
                else if (proposal.ToolName == _RetuneTool) AddRetune(context, lines, ArmadaJson.Deserialize<RetuneArguments>(proposal.ArgumentsText));
            }
            catch (JsonException)
            {
                // The exact arguments are shown below.
            }
        }

        private static void AddHire(TuiContext context, List<string> lines, HireRequest? hire)
        {
            if (hire == null) return;
            Add(context, lines, "Who would be hired", String.Join(", ", new[] { hire.Name, hire.Title }.Where(t => !String.IsNullOrWhiteSpace(t))));
            Add(context, lines, "Reports to", context.Names.Employee(hire.ParentEmployeeId) ?? context.Loc.T("The employee that asks"));
            Add(context, lines, "Duties", DutyText.Names(hire.Duties ?? new List<DutyEnum>(), context.Loc.T));
            Add(context, lines, "Authority asked for", String.Join(", ", (hire.Authority ?? new List<AuthorityGrantRequest>()).Where(a => a.Kind.HasValue).Select(a => context.Loc.T(PermissionText.Name(a.Kind!.Value)))));
            Add(context, lines, "Instructions", hire.Instructions);
        }

        private static void AddRetune(TuiContext context, List<string> lines, RetuneArguments? retune)
        {
            if (retune == null) return;
            Add(context, lines, "Employee to change", context.Names.Employee(retune.EmployeeId));
            Add(context, lines, "Why", retune.Reason);
            Add(context, lines, "Instructions", String.IsNullOrWhiteSpace(retune.Instructions) ? retune.AdditionalInstructions : retune.Instructions);
            Add(context, lines, "Duties", DutyText.Names(retune.Duties ?? new List<DutyEnum>(), context.Loc.T));
        }

        private static void Add(TuiContext context, List<string> lines, string label, string? value)
        {
            if (!String.IsNullOrWhiteSpace(value)) lines.Add(context.Loc.T(label) + ": " + value.Trim());
        }

        #endregion
    }
}
