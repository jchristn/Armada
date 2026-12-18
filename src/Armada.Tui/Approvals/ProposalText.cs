namespace Armada.Tui.Approvals
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;

    /// <summary>
    /// The card of a proposal in words: who asks, for what, why it asks, what is missing, and why this person is asked.
    /// Thread-safe (stateless).
    /// </summary>
    public static class ProposalText
    {
        #region Public-Methods

        /// <summary>
        /// The lines of the card, without the exact arguments.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <param name="proposal">Proposal.</param>
        /// <returns>Lines, translated.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static List<string> Lines(TuiContext context, Proposal proposal)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(proposal);
            List<string> lines = new List<string>();
            Add(context, lines, "Who asks", Who(context, proposal));
            Add(context, lines, "For what", proposal.SummaryText);
            Add(context, lines, "Why it asks", proposal.ReasonText);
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
            return context.Ask?.Executives.Label(proposal.EmployeeId ?? proposal.ExecutiveId) ?? context.Loc.T("Executive");
        }

        #endregion

        #region Private-Methods

        private static void Add(TuiContext context, List<string> lines, string label, string? value)
        {
            if (!String.IsNullOrWhiteSpace(value)) lines.Add(context.Loc.T(label) + ": " + value.Trim());
        }

        #endregion
    }
}
