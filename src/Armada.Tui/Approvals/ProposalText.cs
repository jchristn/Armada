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

        // Scope kinds whose value is a record's id rather than a word.
        private static readonly HashSet<AuthorityScopeKindEnum> _IdKinds = new HashSet<AuthorityScopeKindEnum>
        {
            AuthorityScopeKindEnum.Fleet, AuthorityScopeKindEnum.Vessel, AuthorityScopeKindEnum.Pipeline, AuthorityScopeKindEnum.Captain, AuthorityScopeKindEnum.Login,
            AuthorityScopeKindEnum.Subtree, AuthorityScopeKindEnum.Account, AuthorityScopeKindEnum.Registry, AuthorityScopeKindEnum.Channel
        };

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
            if (proposal.MissingKind.HasValue) Add(context, lines, "Missing permission", Missing(context, proposal));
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
        /// The display names the server sent for the place a permission does not reach, by the id they name.
        /// </summary>
        /// <param name="proposal">Proposal.</param>
        /// <returns>Names by id; empty when none came.</returns>
        /// <exception cref="ArgumentNullException">Thrown when proposal is null.</exception>
        public static Dictionary<string, string> PlaceNames(Proposal proposal)
        {
            ArgumentNullException.ThrowIfNull(proposal);
            Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (AuthorityPlace part in proposal.MissingPlace ?? new List<AuthorityPlace>())
                if (!String.IsNullOrWhiteSpace(part.Name)) names[part.Value] = part.Name;
            return names;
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

        // The permission it lacks; when it holds one that does not reach the act, the place by the names the server sent, as
        // the dashboard, the phone and VS Code say it. A place known only by an id that has no name stays unnamed.
        private static string Missing(TuiContext context, Proposal proposal)
        {
            string permission = context.Loc.T(PermissionText.Name(proposal.MissingKind!.Value));
            if (proposal.Reason != AuthorityReasonEnum.OutOfScope || proposal.MissingPlace == null) return permission;
            List<AuthorityPlace> parts = proposal.MissingPlace.Where(p => p.Value != AuthorityScope.Any).ToList();
            if (parts.Count == 0 || parts.Any(p => _IdKinds.Contains(p.Kind) && String.IsNullOrWhiteSpace(p.Name))) return permission;
            string place = PermissionText.Scopes(context.Loc, parts.Select(p => new AuthorityScope(p.Kind, p.Value)).ToList(), PlaceNames(proposal));
            return context.Loc.T("Its permission \"{{permission}}\" does not reach {{place}}.", LocalizationArgs.Of("permission", permission, "place", place));
        }

        private static void Add(TuiContext context, List<string> lines, string label, string? value)
        {
            if (!String.IsNullOrWhiteSpace(value)) lines.Add(context.Loc.T(label) + ": " + value.Trim());
        }

        #endregion
    }
}
