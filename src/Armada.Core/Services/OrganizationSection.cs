namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The part of an executive's prompt that says what it is responsible for: its team, the objectives it owns, the work
    /// its lineages have under way, the proposals that wait for an answer and anything frozen. Work a person started privately is named with who asked for it;
    /// nothing anyone wrote in a conversation is in it.
    /// </summary>
    public static class OrganizationSection
    {
        #region Public-Members

        /// <summary>
        /// Heading of the section.
        /// </summary>
        public const string Heading = "## Your organization";

        /// <summary>
        /// Most entries each list shows.
        /// </summary>
        public const int MaxEntries = 25;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Write the section of an executive as things stand now.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="executive">The executive.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The section.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<string> BuildAsync(DatabaseDriver database, Employee executive, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(executive);
            string tenantId = executive.TenantId ?? Constants.DefaultTenantId;
            Dictionary<string, string> people = new Dictionary<string, string>(StringComparer.Ordinal);
            StringBuilder text = new StringBuilder();
            text.AppendLine(Heading);
            text.AppendLine("You are " + executive.Name + (String.IsNullOrWhiteSpace(executive.Title) ? String.Empty : ", " + Line(executive.Title, 120)) + " (" + executive.Id + ").");

            List<Employee> team = await database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenantId), new EmployeeCriteria { ParentEmployeeId = executive.Id, ExcludeRetired = true }, token).ConfigureAwait(false);
            List<string> members = team.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
                .Select(e => e.Name + " (" + e.Id + "): " + (e.Duties.Count == 0 ? "no duty" : String.Join(", ", e.Duties)) + ", " + e.Status).ToList();
            Append(text, "Your team:", members, "You have no direct reports.");

            Append(text, "Objectives you own:", await ObjectivesAsync(database, executive, tenantId, token).ConfigureAwait(false), "You own no open objective.");

            Append(text, "Work under way:", await WorkAsync(database, people, executive, tenantId, token).ConfigureAwait(false), "No work of yours is under way.");

            List<string> proposals = new List<string>();
            foreach (Proposal proposal in await database.EmployeeInbox.EnumerateOpenProposalsAsync(executive.Id, MaxEntries + 1, token).ConfigureAwait(false))
                proposals.Add(proposal.Id + ": " + Line(proposal.SummaryText, 200) + " (asked by " + await NameOfAsync(database, people, proposal.UserId, token).ConfigureAwait(false) + ")");
            Append(text, "Proposals that wait for an answer:", proposals, "No proposal waits for an answer.");

            HashSet<string> own = new HashSet<string>(team.Select(e => e.Id), StringComparer.Ordinal) { executive.Id };
            List<string> frozen = new List<string>();
            foreach (Freeze freeze in await database.Freezes.EnumerateActiveAsync(tenantId, token).ConfigureAwait(false))
            {
                string? scope = ScopeOf(freeze, team, own);
                if (scope == null) continue;
                string by = freeze.PlacedBy == FreezePlacerEnum.Person ? await NameOfAsync(database, people, freeze.PlacedByUserId, token).ConfigureAwait(false) : freeze.PlacedByEmployeeId ?? "Armada";
                frozen.Add(scope + ": " + Line(freeze.Reason, 200) + " (placed by " + by + ")");
            }

            Append(text, "Frozen now:", frozen, "Nothing is frozen.");
            return text.ToString().TrimEnd();
        }

        #endregion

        #region Private-Methods

        private static async Task<List<string>> ObjectivesAsync(DatabaseDriver database, Employee executive, string tenantId, CancellationToken token)
        {
            List<string> lines = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string owner in new[] { executive.Id, executive.Name })
            {
                EnumerationResult<Objective> page = await database.Objectives.EnumeratePageAsync(tenantId, null, new ObjectiveQuery { Owner = owner, MaxResults = 100 }, token).ConfigureAwait(false);
                foreach (Objective objective in page.Objects.Where(o => o.Status != ObjectiveStatusEnum.Completed && o.Status != ObjectiveStatusEnum.Cancelled))
                    if (seen.Add(objective.Id)) lines.Add(objective.Id + ": " + Line(objective.Title, 160) + ", " + objective.Status);
            }

            return lines;
        }

        // Missions of the lineages the executive opened, in any conversation, with the people behind each. Who asked is named;
        // what they wrote is not, so work started in a private conversation is visible without its text (AG-2.12).
        private static async Task<List<string>> WorkAsync(DatabaseDriver database, Dictionary<string, string> people, Employee executive, string tenantId, CancellationToken token)
        {
            List<string> lines = new List<string>();
            foreach (LineageStateEnum state in new[] { LineageStateEnum.Open, LineageStateEnum.Frozen })
            {
                EnumerationResult<Lineage> page = await database.Lineages.EnumeratePageAsync(new EnumerationQuery { MaxResults = MaxEntries + 1 }, ScopedEnumerationFilter.ForTenant(tenantId),
                    new LineageCriteria { RootEmployeeId = executive.Id, State = state }, token).ConfigureAwait(false);
                foreach (Lineage lineage in page.Objects)
                {
                    List<string> askers = new List<string>();
                    foreach (LineagePerson person in lineage.People) askers.Add(await NameOfAsync(database, people, person.UserId, token).ConfigureAwait(false));
                    string by = askers.Count == 0 ? "nobody on record" : String.Join(", ", askers.Distinct(StringComparer.Ordinal));
                    foreach (LineageMission mission in await database.Lineages.EnumerateMissionsAsync(lineage.Id, MaxEntries + 1, token).ConfigureAwait(false))
                    {
                        if (MissionStateMachine.IsTerminal(mission.Status)) continue;
                        lines.Add(mission.Id + ": " + Line(mission.Title, 160) + ", " + mission.Status + (state == LineageStateEnum.Frozen ? ", frozen" : String.Empty) + " (asked by " + by + ")");
                        if (lines.Count > MaxEntries) return lines;
                    }
                }
            }

            return lines;
        }

        private static string? ScopeOf(Freeze freeze, List<Employee> team, HashSet<string> own)
        {
            if (freeze.Scope == FreezeScopeEnum.Tenant || freeze.Scope == FreezeScopeEnum.Server) return "Everything";
            if (freeze.ScopeId == null) return freeze.Scope.ToString();
            if (freeze.Scope == FreezeScopeEnum.Lineage) return "Lineage " + freeze.ScopeId;
            if (!own.Contains(freeze.ScopeId)) return null;
            return (team.Find(e => e.Id == freeze.ScopeId)?.Name ?? "You") + (freeze.Scope == FreezeScopeEnum.Employee ? String.Empty : " and everyone below");
        }

        private static async Task<string> NameOfAsync(DatabaseDriver database, Dictionary<string, string> people, string? userId, CancellationToken token)
        {
            if (String.IsNullOrEmpty(userId)) return "nobody on record";
            if (people.TryGetValue(userId, out string? known)) return known;
            string name = PersonName.Of(await database.Users.ReadByIdAsync(userId, token).ConfigureAwait(false), userId);
            people[userId] = name;
            return name;
        }

        private static void Append(StringBuilder text, string heading, List<string> entries, string none)
        {
            if (entries.Count == 0)
            {
                text.AppendLine(none);
                return;
            }

            text.AppendLine(heading);
            foreach (string entry in entries.Take(MaxEntries)) text.AppendLine("- " + entry);
            if (entries.Count > MaxEntries) text.AppendLine("- and more; look them up when you need them");
        }

        private static string Line(string? value, int max)
        {
            string line = (value ?? String.Empty).Replace('\r', ' ').Replace('\n', ' ').Trim();
            return line.Length <= max ? line : line.Substring(0, max) + "...";
        }

        #endregion
    }
}
