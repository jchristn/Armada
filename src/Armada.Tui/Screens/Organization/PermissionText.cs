namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;

    /// <summary>
    /// What each kind of authority means to somebody who has never used Armada, with the dashboard's words. English, for
    /// translation. Thread-safe (stateless).
    /// </summary>
    public static class PermissionText
    {
        #region Public-Members

        /// <summary>
        /// The kinds a person can give today, the everyday ones first.
        /// </summary>
        public static IReadOnlyList<AuthorityKindEnum> Given { get; } = new AuthorityKindEnum[]
        {
            AuthorityKindEnum.Dispatch, AuthorityKindEnum.ChoosePipeline, AuthorityKindEnum.ChooseCaptain, AuthorityKindEnum.Hire, AuthorityKindEnum.Retune, AuthorityKindEnum.Retire,
            AuthorityKindEnum.OpenPullRequest, AuthorityKindEnum.Land, AuthorityKindEnum.CreateVessel, AuthorityKindEnum.ActForTeam, AuthorityKindEnum.ReadAcross
        };

        /// <summary>
        /// The kinds that can be given to an employee that exists: writing in a chat channel needs one to choose.
        /// </summary>
        public static IReadOnlyList<AuthorityKindEnum> Grantable { get; } = Given.Append(AuthorityKindEnum.UseChat).ToList().AsReadOnly();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Name of a kind.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>English name.</returns>
        public static string Name(AuthorityKindEnum kind)
        {
            switch (kind)
            {
                case AuthorityKindEnum.Dispatch: return "Start work";
                case AuthorityKindEnum.ChoosePipeline: return "Choose the steps of the work";
                case AuthorityKindEnum.ChooseCaptain: return "Choose who does the work";
                case AuthorityKindEnum.Hire: return "Add employees to its team";
                case AuthorityKindEnum.Retune: return "Change employees of its team";
                case AuthorityKindEnum.Retire: return "Retire employees of its team";
                case AuthorityKindEnum.OpenPullRequest: return "Open pull requests";
                case AuthorityKindEnum.Land: return "Merge finished work";
                case AuthorityKindEnum.CreateVessel: return "Add repositories";
                case AuthorityKindEnum.ActForTeam: return "Decide what its team asks for";
                case AuthorityKindEnum.ReadAcross: return "Read about other teams";
                case AuthorityKindEnum.Publish: return "Publish releases";
                case AuthorityKindEnum.PostOutward: return "Post where outsiders read";
                case AuthorityKindEnum.UseToolServer: return "Use outside tools";
                case AuthorityKindEnum.ConsultOutside: return "Work with employees of other organizations";
                case AuthorityKindEnum.SetStandingOrders: return "Set its own standing orders";
                case AuthorityKindEnum.UseChat: return "Write first in a chat channel";
                default: return kind.ToString();
            }
        }

        /// <summary>
        /// What a kind that can be given today allows.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>English sentence, or empty.</returns>
        public static string Detail(AuthorityKindEnum kind)
        {
            switch (kind)
            {
                case AuthorityKindEnum.Dispatch: return "Start, change, restart and cancel voyages and missions.";
                case AuthorityKindEnum.ChoosePipeline: return "Pick the pipeline a voyage goes through, such as build, test and review.";
                case AuthorityKindEnum.ChooseCaptain: return "Pick the captain, the account or the model that runs a mission.";
                case AuthorityKindEnum.Hire: return "Create employees that report to it, up to the number you set.";
                case AuthorityKindEnum.Retune: return "Change the instructions, duties and captains of employees below it.";
                case AuthorityKindEnum.Retire: return "Stop giving work to an employee below it. The history stays.";
                case AuthorityKindEnum.UseChat: return "Report, ask or warn in the linked channels you choose. Where people from outside read along it needs the other permission, to post where outsiders read.";
                case AuthorityKindEnum.OpenPullRequest: return "Open and update pull requests, which a person can then review and merge.";
                case AuthorityKindEnum.Land: return "Merge the changes of a mission into the main branch.";
                case AuthorityKindEnum.CreateVessel: return "Register a repository from any account as a vessel, so that work can start on it.";
                case AuthorityKindEnum.ActForTeam: return "Take on requests of employees below it, within what you let it pass on.";
                case AuthorityKindEnum.ReadAcross: return "See the work and the records of employees outside its own team.";
                default: return "";
            }
        }

        /// <summary>
        /// Where a permission applies, for example <c>Vessel: api</c>. Nothing in particular reads as everywhere.
        /// </summary>
        /// <param name="loc">Localizer, or null for English.</param>
        /// <param name="scopes">Scopes, or null.</param>
        /// <param name="names">Names by id, or null.</param>
        /// <returns>Text.</returns>
        public static string Scopes(ITextLocalizer? loc, IReadOnlyList<AuthorityScope>? scopes, IReadOnlyDictionary<string, string>? names = null)
        {
            if (scopes == null || scopes.Count == 0) return loc != null ? loc.T("Everywhere") : "Everywhere";
            return String.Join(", ", scopes.Select(s =>
            {
                string kind = s.Kind.ToString();
                string value = s.Value == AuthorityScope.Any ? (loc != null ? loc.T("All") : "All") : names != null && names.TryGetValue(s.Value, out string? name) ? name : s.Value;
                if (s.Kind == AuthorityScopeKindEnum.Duty && s.Value != AuthorityScope.Any && Enum.TryParse(s.Value, out DutyEnum duty))
                    value = DutyText.Name(duty, text => loc != null ? loc.T(text) : text);
                if (s.Kind == AuthorityScopeKindEnum.Channel && s.Value.StartsWith(Constants.ChatLinkIdPrefix, StringComparison.Ordinal) && value != s.Value) return value;
                if (s.Kind == AuthorityScopeKindEnum.Channel && s.Value.StartsWith(Constants.ChatConnectionIdPrefix, StringComparison.Ordinal))
                    return loc != null ? loc.T("Every linked channel of {{name}}", LocalizationArgs.Of("name", value)) : "Every linked channel of {{name}}".Replace("{{name}}", value, StringComparison.Ordinal);
                return (loc != null ? loc.T(kind) : kind) + ": " + value;
            }));
        }

        #endregion
    }
}
