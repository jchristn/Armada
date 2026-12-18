namespace Armada.Core.Services.Untrusted
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Finds text imported from GitHub inside a brief or a conversation and wraps it (AG-2.28). An imported backlog item keeps
    /// the issue's words as its title and description, and a client copies them into the mission description or the first
    /// planning message it sends. A line that also stands in the imported text is wrapped. The lines a person wrote around it
    /// are left alone.
    /// </summary>
    public sealed class ImportedObjectiveText
    {
        #region Private-Members

        // Shorter text than this is a common word that also stands inside a sentence a person wrote.
        private const int _MinSegmentLength = 8;
        private const int _MaxObjectives = 20;
        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public ImportedObjectiveText(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a backlog item's title and description were written outside Armada.
        /// </summary>
        /// <param name="objective">The backlog item, or null.</param>
        /// <returns>True for an item imported from GitHub.</returns>
        public static bool IsImported(Objective? objective)
        {
            return objective != null && String.Equals(objective.SourceProvider, Objective.GitHubSourceProvider, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The mark's source for an imported backlog item.
        /// </summary>
        /// <param name="objective">The backlog item.</param>
        /// <returns>Issue or pull request.</returns>
        /// <exception cref="ArgumentNullException">Thrown when objective is null.</exception>
        public static UntrustedSourceEnum SourceOf(Objective objective)
        {
            if (objective == null) throw new ArgumentNullException(nameof(objective));
            return String.Equals(objective.SourceType, GitHubObjectiveSourceTypeEnum.PullRequest.ToString(), StringComparison.OrdinalIgnoreCase)
                ? UntrustedSourceEnum.GitHubPullRequest : UntrustedSourceEnum.GitHubIssue;
        }

        /// <summary>
        /// Wrap what a text took from imported backlog items.
        /// </summary>
        /// <param name="text">The text, or null.</param>
        /// <param name="objectives">Backlog items the text may quote. Items that were not imported are ignored.</param>
        /// <returns>The text with each quoted part wrapped.</returns>
        /// <exception cref="ArgumentNullException">Thrown when objectives is null.</exception>
        public static string Guard(string? text, IEnumerable<Objective> objectives)
        {
            if (objectives == null) throw new ArgumentNullException(nameof(objectives));
            List<Objective> imported = objectives.Where(IsImported).ToList();
            if (String.IsNullOrEmpty(text) || imported.Count == 0) return text ?? String.Empty;

            Dictionary<string, Objective> origins = new Dictionary<string, Objective>(StringComparer.Ordinal);
            foreach (Objective objective in imported)
            {
                foreach (string line in Lines(objective.Title).Concat(Lines(objective.Description)).Select(l => l.Trim()).Where(l => l.Length > 0))
                    origins.TryAdd(line, objective);
            }

            List<string> segments = origins.Keys.Where(l => l.Length >= _MinSegmentLength).OrderByDescending(l => l.Length).ToList();
            List<string> output = new List<string>();
            List<string> quoted = new List<string>();
            Objective? origin = null;
            foreach (string line in Lines(text))
            {
                // Marks in the text itself are never trusted: an issue can hold a forged one.
                string trimmed = line.Trim();
                bool blank = trimmed.Length == 0;
                if (blank && origin != null)
                {
                    quoted.Add(line);
                    continue;
                }

                origins.TryGetValue(trimmed, out Objective? lineOrigin);
                if (lineOrigin == null || (origin != null && !ReferenceEquals(origin, lineOrigin))) Flush(output, quoted, origin);
                origin = lineOrigin;
                if (lineOrigin != null) quoted.Add(line);
                else output.Add(GuardSegments(line, segments, origins));
            }

            Flush(output, quoted, origin);
            return String.Join("\n", output);
        }

        /// <summary>
        /// The imported backlog items a mission's voyage, the mission itself or the conversation it came from is linked to.
        /// </summary>
        /// <param name="mission">The mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The items; empty when there are none.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public async Task<List<Objective>> ForMissionAsync(Mission mission, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            List<Objective> found = new List<Objective>();
            // A rescue and a follow-up stage carry the text of the mission they continue.
            foreach (string? id in new[] { mission.Id, mission.RescueOfMissionId, mission.ParentMissionId })
            {
                if (!String.IsNullOrEmpty(id)) await AddAsync(found, mission.TenantId, new ObjectiveQuery { MissionId = id }, token).ConfigureAwait(false);
            }

            if (String.IsNullOrEmpty(mission.VoyageId)) return found;
            await AddAsync(found, mission.TenantId, new ObjectiveQuery { VoyageId = mission.VoyageId }, token).ConfigureAwait(false);
            Voyage? voyage = await _Database.Voyages.ReadAsync(mission.VoyageId!, token).ConfigureAwait(false);
            if (!String.IsNullOrEmpty(voyage?.SourceConversationId))
                await AddAsync(found, mission.TenantId, new ObjectiveQuery { ConversationId = voyage!.SourceConversationId }, token).ConfigureAwait(false);
            return found;
        }

        /// <summary>
        /// The imported backlog items a conversation is about: the objective it is focused on and those that link it.
        /// </summary>
        /// <param name="conversation">The conversation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The items; empty when there are none.</returns>
        /// <exception cref="ArgumentNullException">Thrown when conversation is null.</exception>
        public async Task<List<Objective>> ForConversationAsync(Conversation conversation, CancellationToken token = default)
        {
            if (conversation == null) throw new ArgumentNullException(nameof(conversation));
            List<Objective> found = new List<Objective>();
            await AddAsync(found, conversation.TenantId, new ObjectiveQuery { ConversationId = conversation.Id }, token).ConfigureAwait(false);
            if (!String.IsNullOrEmpty(conversation.ObjectiveId) && !String.IsNullOrEmpty(conversation.TenantId))
            {
                Objective? focus = await _Database.Objectives.ReadAsync(conversation.TenantId!, conversation.ObjectiveId!, token).ConfigureAwait(false);
                if (focus != null && !found.Any(o => String.Equals(o.Id, focus.Id, StringComparison.Ordinal)) && IsImported(focus)) found.Add(focus);
            }

            return found;
        }

        #endregion

        #region Private-Methods

        private async Task AddAsync(List<Objective> found, string? tenantId, ObjectiveQuery query, CancellationToken token)
        {
            query.MaxResults = _MaxObjectives;
            EnumerationResult<Objective> page = await _Database.Objectives.EnumeratePageAsync(tenantId, null, query, token).ConfigureAwait(false);
            foreach (Objective objective in page.Objects)
            {
                if (IsImported(objective) && !found.Any(o => String.Equals(o.Id, objective.Id, StringComparison.Ordinal))) found.Add(objective);
            }
        }

        private static void Flush(List<string> output, List<string> quoted, Objective? origin)
        {
            if (origin == null || quoted.Count == 0) return;
            int end = quoted.Count;
            while (quoted[end - 1].Trim().Length == 0) end--;
            string block = UntrustedContent.Wrap(SourceOf(origin), String.Join("\n", quoted.Take(end)), origin.SourceId);
            if (block.Length > 0) output.Add(block);
            output.AddRange(quoted.Skip(end));
            quoted.Clear();
        }

        // A client can put a title or a one-line description inside a sentence of its own.
        private static string GuardSegments(string line, List<string> segments, Dictionary<string, Objective> origins)
        {
            foreach (string segment in segments)
            {
                int at = line.IndexOf(segment, StringComparison.Ordinal);
                if (at < 0) continue;
                Objective origin = origins[segment];
                return GuardSegments(line.Substring(0, at), segments, origins)
                    + UntrustedContent.WrapInline(SourceOf(origin), segment, origin.SourceId)
                    + GuardSegments(line.Substring(at + segment.Length), segments, origins);
            }

            return line;
        }

        private static string[] Lines(string? text)
        {
            return (text ?? String.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        }

        #endregion
    }
}
