namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// The plain English of <c>armada auto-approve</c>.
    /// </summary>
    public static class AutoApproveWords
    {
        /// <summary>
        /// What turning auto-approve on allows.
        /// </summary>
        public const string Allows = "Each request is approved at once in your name. Nobody is asked, and a command can read everything the account of its host can read.";

        /// <summary>
        /// Where it never applies.
        /// </summary>
        public const string Limits = "It never applies while a freeze holds the work, while your account is held, to requests that came through remote access, or, on a server shared by several tenants, to commands on the Admiral's own host unless a server admin turned it on.";

        /// <summary>
        /// What a kind of act lets the employees do without asking.
        /// </summary>
        /// <param name="act">Kind of act.</param>
        /// <returns>English text.</returns>
        public static string Act(HostCommandActKindEnum act)
        {
            switch (act)
            {
                case HostCommandActKindEnum.StoreCommand: return "store commands that Armada runs later on your hosts";
                case HostCommandActKindEnum.CheckCommand: return "run checks with a command of their own";
                default: return "run fleet actions that run a command";
            }
        }

        /// <summary>
        /// The kinds of act, as a list in a sentence.
        /// </summary>
        /// <param name="acts">Kinds of act.</param>
        /// <returns>English text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="acts"/> is null.</exception>
        public static string Acts(IEnumerable<HostCommandActKindEnum> acts)
        {
            ArgumentNullException.ThrowIfNull(acts);
            return String.Join("; ", acts.Select(Act));
        }

        /// <summary>
        /// Whose requests a standing approval answers.
        /// </summary>
        /// <param name="scope">Scope.</param>
        /// <param name="employee">The employee's name, or null.</param>
        /// <returns>English text.</returns>
        public static string Who(StandingApprovalScopeEnum scope, string? employee)
        {
            switch (scope)
            {
                case StandingApprovalScopeEnum.Tenant: return "every employee of this tenant";
                case StandingApprovalScopeEnum.Team: return (employee ?? "-") + " and everyone below it";
                default: return employee ?? "-";
            }
        }
    }
}
