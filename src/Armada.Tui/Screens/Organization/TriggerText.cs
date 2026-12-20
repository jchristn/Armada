namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;

    /// <summary>
    /// Triggers and their fires in the words a person uses. Labels are English catalog keys. Thread-safe: no state.
    /// </summary>
    public static class TriggerText
    {
        #region Public-Methods

        /// <summary>
        /// What a trigger listens to.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>English label.</returns>
        public static string Kind(TriggerKindEnum kind)
        {
            return kind == TriggerKindEnum.Event ? "Event in Armada" : kind == TriggerKindEnum.Chat ? "Messages in a chat channel" : kind.ToString();
        }

        /// <summary>
        /// What a kind means.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>English sentence.</returns>
        public static string KindMeaning(TriggerKindEnum kind)
        {
            switch (kind)
            {
                case TriggerKindEnum.GitHub: return "Issues, pull requests, comments, releases and workflow runs of a repository.";
                case TriggerKindEnum.Event: return "Something that happens in Armada, such as a failed mission.";
                case TriggerKindEnum.Chat: return "What people write in a linked Slack or Teams channel.";
                default: return "Any service that can post a signed message.";
            }
        }

        /// <summary>
        /// What a trigger starts.
        /// </summary>
        /// <param name="target">Target kind.</param>
        /// <returns>English label.</returns>
        public static string Target(TriggerTargetKindEnum target)
        {
            switch (target)
            {
                case TriggerTargetKindEnum.Employee: return "Wake an employee";
                case TriggerTargetKindEnum.StandingOrder: return "Wake for a standing order";
                case TriggerTargetKindEnum.Pipeline: return "Dispatch a pipeline";
                case TriggerTargetKindEnum.IntakeRule: return "File it";
                default: return target.ToString();
            }
        }

        /// <summary>
        /// What an intake rule does with a delivery.
        /// </summary>
        /// <param name="action">Action.</param>
        /// <returns>English label.</returns>
        public static string Intake(TriggerIntakeActionEnum action)
        {
            switch (action)
            {
                case TriggerIntakeActionEnum.CreateObjective: return "Add an objective to the backlog";
                case TriggerIntakeActionEnum.FileMessage: return "Leave a message, without waking the employee";
                default: return "Wake the employee";
            }
        }

        /// <summary>
        /// What the Admiral answered a delivery.
        /// </summary>
        /// <param name="outcome">Outcome, or null before the first one.</param>
        /// <returns>English label.</returns>
        public static string Outcome(TriggerFireOutcomeEnum? outcome)
        {
            switch (outcome)
            {
                case null: return "Nothing yet";
                case TriggerFireOutcomeEnum.Accepted: return "Accepted";
                case TriggerFireOutcomeEnum.Ignored: return "Passed over";
                case TriggerFireOutcomeEnum.BadSignature: return "Wrong signature";
                case TriggerFireOutcomeEnum.Replayed: return "Sent before";
                case TriggerFireOutcomeEnum.TooLarge: return "Too large";
                case TriggerFireOutcomeEnum.RateLimited: return "Over the limit";
                case TriggerFireOutcomeEnum.Disabled: return "Turned off";
                default: return outcome.Value.ToString();
            }
        }

        /// <summary>
        /// What to do about an outcome, or null when nothing is wrong.
        /// </summary>
        /// <param name="outcome">Outcome.</param>
        /// <returns>English sentence, or null.</returns>
        public static string? Advice(TriggerFireOutcomeEnum outcome)
        {
            switch (outcome)
            {
                case TriggerFireOutcomeEnum.BadSignature: return "The sender signed with another secret, or its clock is more than five minutes off. Make a new signing secret and enter it at the sender.";
                case TriggerFireOutcomeEnum.Replayed: return "The same delivery came before. It started nothing a second time.";
                case TriggerFireOutcomeEnum.TooLarge: return "A delivery is at most 256 KB.";
                case TriggerFireOutcomeEnum.RateLimited: return "More arrived in a minute than the trigger takes. The sender may send it again later.";
                case TriggerFireOutcomeEnum.Disabled: return "The trigger is off. Turn it on to take deliveries.";
                case TriggerFireOutcomeEnum.Ignored: return "It is not one this trigger takes.";
                default: return null;
            }
        }

        /// <summary>
        /// Theme status of an outcome.
        /// </summary>
        /// <param name="outcome">Outcome, or null.</param>
        /// <returns>Status name, empty for one that asks for no attention.</returns>
        public static string Status(TriggerFireOutcomeEnum? outcome)
        {
            switch (outcome)
            {
                case TriggerFireOutcomeEnum.Accepted: return "Complete";
                case TriggerFireOutcomeEnum.BadSignature: return "Failed";
                case TriggerFireOutcomeEnum.TooLarge:
                case TriggerFireOutcomeEnum.RateLimited:
                case TriggerFireOutcomeEnum.Disabled: return "Warning";
                default: return "";
            }
        }

        /// <summary>
        /// What came of an accepted delivery.
        /// </summary>
        /// <param name="fire">Fire.</param>
        /// <returns>English label, "-" for one that was not accepted.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="fire"/> is null.</exception>
        public static string Result(TriggerFire fire)
        {
            ArgumentNullException.ThrowIfNull(fire);
            switch (fire.Result)
            {
                case null: return "-";
                case TriggerFireResultEnum.Waiting: return "Waiting to start";
                case TriggerFireResultEnum.Started: return fire.StartedKind.HasValue ? Started(fire.StartedKind.Value) : "Started";
                case TriggerFireResultEnum.Previewed: return "Test only";
                default: return fire.Result.Value.ToString();
            }
        }

        /// <summary>
        /// What was started.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>English label.</returns>
        public static string Started(TriggerStartKindEnum kind)
        {
            switch (kind)
            {
                case TriggerStartKindEnum.Wake: return "Woke somebody";
                case TriggerStartKindEnum.Message: return "Left a message";
                case TriggerStartKindEnum.Objective: return "Wrote a backlog item";
                case TriggerStartKindEnum.Voyage: return "Started a voyage";
                default: return kind.ToString();
            }
        }

        /// <summary>
        /// Address of what a fire started.
        /// </summary>
        /// <param name="fire">Fire.</param>
        /// <param name="employeeId">The trigger's employee, whose page shows a message.</param>
        /// <returns>Address, or null when nothing was started.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="fire"/> is null.</exception>
        public static string? StartedAt(TriggerFire fire, string? employeeId)
        {
            ArgumentNullException.ThrowIfNull(fire);
            if (String.IsNullOrEmpty(fire.StartedId)) return null;
            string id = Uri.EscapeDataString(fire.StartedId);
            switch (fire.StartedKind)
            {
                case TriggerStartKindEnum.Wake: return "/wakes/" + id;
                case TriggerStartKindEnum.Objective: return "/backlog/" + id;
                case TriggerStartKindEnum.Voyage: return "/voyages/" + id;
                case TriggerStartKindEnum.Message: return String.IsNullOrEmpty(employeeId) ? null : "/employees/" + Uri.EscapeDataString(employeeId) + "?tab=incoming";
                default: return null;
            }
        }

        /// <summary>
        /// What the work may do, in a sentence.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="kinds">Authority kinds the trigger names.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string May(ITextLocalizer loc, IReadOnlyCollection<AuthorityKindEnum> kinds)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(kinds);
            return kinds.Count == 0 ? loc.T("Read and report. Everything else waits for a person.") : String.Join(", ", kinds.Select(k => loc.T(PermissionText.Name(k))));
        }

        /// <summary>
        /// Label mappings as a person types them, one a line.
        /// </summary>
        /// <param name="mappings">Mappings.</param>
        /// <returns>Text such as "urgent = Bug, P0".</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="mappings"/> is null.</exception>
        public static string Labels(IEnumerable<TriggerLabelMapping> mappings)
        {
            ArgumentNullException.ThrowIfNull(mappings);
            return String.Join("\n", mappings.Select(m => m.Label + " = " + String.Join(", ", new[] { m.Kind?.ToString(), m.Priority?.ToString() }.Where(v => v != null))));
        }

        /// <summary>
        /// Read label mappings, one a line.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <param name="wrong">The first line that does not read as one, or null.</param>
        /// <returns>Mappings read.</returns>
        public static List<TriggerLabelMapping> ParseLabels(string? text, out string? wrong)
        {
            wrong = null;
            List<TriggerLabelMapping> mappings = new List<TriggerLabelMapping>();
            foreach (string line in (text ?? "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0))
            {
                // A label may hold an equals sign; what it means never does.
                int at = line.LastIndexOf('=');
                TriggerLabelMapping mapping = new TriggerLabelMapping { Label = at > 0 ? line.Substring(0, at).Trim() : "" };
                bool read = mapping.Label.Length > 0;
                foreach (string word in (at > 0 ? line.Substring(at + 1) : "").Split(',').Select(w => w.Trim()).Where(w => w.Length > 0))
                {
                    if (!Char.IsLetter(word[0])) read = false;
                    else if (Enum.TryParse(word, true, out ObjectiveKindEnum kind)) mapping.Kind = kind;
                    else if (Enum.TryParse(word, true, out ObjectivePriorityEnum priority)) mapping.Priority = priority;
                    else read = false;
                }

                if (!read || (mapping.Kind == null && mapping.Priority == null))
                {
                    wrong = line;
                    return mappings;
                }

                mappings.Add(mapping);
            }

            return mappings;
        }

        #endregion
    }
}
