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
    /// The part of a mission's instructions that says what the stages before it asked and what they were told (AG-7.34). The
    /// answer is otherwise in the prompt of the stage that asked only, so a reviewer would ask the same person again.
    /// </summary>
    public static class UpstreamAnswersSection
    {
        /// <summary>
        /// Most answers the section lists. The latest stay.
        /// </summary>
        public const int MaxAnswers = 10;

        /// <summary>
        /// Build the section.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="mission">The mission that is about to start.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Markdown, or null when no stage before it was given an answer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<string?> BuildAsync(DatabaseDriver database, Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(mission);
            if (String.IsNullOrEmpty(mission.VoyageId) || String.IsNullOrEmpty(mission.DependsOnMissionId)) return null;
            List<Mission> voyage = await database.Missions.EnumerateByVoyageAsync(mission.VoyageId, token).ConfigureAwait(false);
            List<Escalation> answers = new List<Escalation>();
            foreach (string id in FindingContract.UpstreamIds(mission, voyage))
                answers.AddRange((await database.Escalations.EnumerateByMissionAsync(id, token).ConfigureAwait(false)).Where(e => e.State == EscalationStateEnum.Answered));
            if (answers.Count == 0) return null;
            StringBuilder text = new StringBuilder("## Answers Given To Earlier Stages\n\nThe stages before this one asked these questions. The answers hold for this work: do not ask again.\n");
            foreach (Escalation escalation in answers.OrderBy(e => e.AnsweredUtc ?? e.CreatedUtc).TakeLast(MaxAnswers))
                text.Append("- ").Append(escalation.Question).Append("\n  ").Append(escalation.AnsweredByEmployeeId == null ? "A person" : "A manager").Append(" answered (").Append(escalation.Id).Append("): ").Append(ManagerEscalationService.AnswerOf(escalation)).Append('\n');
            return text.ToString();
        }
    }
}
