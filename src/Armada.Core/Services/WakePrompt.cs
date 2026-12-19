namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Text;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Untrusted;

    /// <summary>
    /// The text a wake turn reads (AG-5.9): the order, the hold it looks at again, what changed since the last wake, the last
    /// five outcomes, the pinned notes, and how to report. What arrived from outside is marked as untrusted content.
    /// </summary>
    public static class WakePrompt
    {
        #region Public-Members

        /// <summary>
        /// The longest digest of what changed that is shown.
        /// </summary>
        public const int MaxDigest = 6000;

        /// <summary>
        /// The longest pinned notes that are shown.
        /// </summary>
        public const int MaxNotes = 4000;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the text.
        /// </summary>
        /// <param name="order">The order.</param>
        /// <param name="wake">The wake.</param>
        /// <param name="recent">The latest ended wakes of the order, newest first.</param>
        /// <param name="digest">What changed since the last wake, or null.</param>
        /// <param name="notes">The pinned notes, or null.</param>
        /// <param name="triggers">The enabled triggers that wake the employee for this order, or null.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when order, wake or recent is null.</exception>
        public static string Build(StandingOrder order, Wake wake, List<Wake> recent, string? digest, string? notes, List<Trigger>? triggers = null)
        {
            ArgumentNullException.ThrowIfNull(order);
            ArgumentNullException.ThrowIfNull(wake);
            ArgumentNullException.ThrowIfNull(recent);
            StandingOrderDefinition d = order.Definition;
            StringBuilder text = new StringBuilder();
            text.Append("Wake ").Append(wake.Id).Append(" of your standing order ").Append(order.Id).Append(" (").Append(d.Title).Append("), ")
                .Append(SourceText(wake)).Append(", due ").Append(Stamp(wake.DueUtc)).Append(".\n\n");
            text.Append("Objective: ").Append(d.Objective).Append('\n');
            if (!String.IsNullOrWhiteSpace(d.Healthy)) text.Append("Healthy looks like: ").Append(d.Healthy).Append('\n');
            if (!String.IsNullOrWhiteSpace(d.MayDo)) text.Append("You may, without asking: ").Append(d.MayDo).Append('\n');
            if (!String.IsNullOrWhiteSpace(d.EscalateTo)) text.Append("Escalate to: ").Append(d.EscalateTo).Append('\n');

            if (order.IsHeld)
            {
                text.Append("\nAn earlier wake raised this, and nobody has answered it yet: ").Append(order.HeldCondition ?? "(no condition given)").Append('\n')
                    .Append("Look again. If it still holds, report the same outcome with the same condition: the item is updated where it is and nobody is pushed again. "
                        + "If it cleared, report Quiet or Acted and the item is withdrawn.\n");
            }

            if (!String.IsNullOrWhiteSpace(wake.Note))
            {
                // The scheduler wrapped what a trigger sent, word by word, when it wrote the wake.
                text.Append('\n').Append(IsMessage(wake) ? "An urgent message woke you:\n" : wake.Source == WakeSourceEnum.Manual ? "The person who woke you says:\n" : "What fired this wake:\n");
                text.Append(wake.Source == WakeSourceEnum.Manual ? UntrustedContent.Wrap(UntrustedSourceEnum.CommandOutput, wake.Note, wake.SourceReference) : wake.Note).Append('\n');
            }

            if (triggers != null && triggers.Count > 0)
            {
                // Without this a real model looks for GitHub access of its own, finds none and reports Failed on every quiet day.
                text.Append("\nDelivered to you when it happens:\n");
                foreach (Trigger trigger in triggers) text.Append("- ").Append(DeliveryText(trigger)).Append('\n');
                text.Append("Each delivery wakes you. When nothing is listed below and no earlier one is open, nothing new came: that is a check, and you need no access of your own to the source.\n");
            }

            text.Append("\nWhat changed since ").Append(order.LastWakeUtc.HasValue ? "your last wake (" + Stamp(order.LastWakeUtc.Value) + ")" : "the order was set").Append(":\n");
            if (String.IsNullOrWhiteSpace(digest)) text.Append("Nothing arrived for you.\n");
            else text.Append(UntrustedContent.Wrap(UntrustedSourceEnum.CommandOutput, Cut(digest, MaxDigest), "what arrived")).Append('\n');

            text.Append("\nYour last wakes of this order:\n");
            if (recent.Count == 0) text.Append("None: this is the first.\n");
            foreach (Wake past in recent)
                text.Append("- ").Append(Stamp(past.EndedUtc ?? past.CreatedUtc)).Append(' ').Append(past.Outcome?.ToString() ?? "?").Append(": ").Append(Cut(past.Summary ?? "", 300)).Append('\n');

            if (!String.IsNullOrWhiteSpace(notes)) text.Append('\n').Append(EmployeeNotesSection.PromptHeading).Append('\n').Append(Cut(notes, MaxNotes)).Append('\n');

            text.Append("\nCheck what the objective names. Act only within what you may do, and escalate the rest. Then call armada_submit_wake_outcome once, with wakeId \"")
                .Append(wake.Id).Append("\", an outcome and a short summary:\n")
                .Append("- Quiet: all is healthy and you did nothing. The next wake comes later.\n")
                .Append("- Acted: you found something and dealt with it.\n")
                .Append("- Attention: a person needs to look. Give the condition.\n")
                .Append("- Escalated: you raised it with your manager. Give the condition.\n")
                .Append("- Failed: you could not check.\n")
                .Append("You may add nextWakeMinutes to look again at another time, within the order's shortest and longest interval. After Quiet or Failed it can only bring the next wake forward.");
            return text.ToString();
        }

        #endregion

        #region Private-Methods

        private static string SourceText(Wake wake)
        {
            switch (wake.Source)
            {
                case WakeSourceEnum.Schedule: return "on its schedule";
                case WakeSourceEnum.Manual: return IsMessage(wake) ? "woken by message " + wake.SourceReference : "woken by hand";
                default: return "woken by " + wake.Source + (String.IsNullOrEmpty(wake.SourceReference) ? "" : " " + wake.SourceReference);
            }
        }

        private static bool IsMessage(Wake wake)
        {
            return wake.Source == WakeSourceEnum.Manual && wake.SourceReference != null && wake.SourceReference.StartsWith(Constants.AgentMessageIdPrefix, StringComparison.Ordinal);
        }

        private static string DeliveryText(Trigger trigger)
        {
            string what = trigger.Kind == TriggerKindEnum.GitHub ? "GitHub" : trigger.Kind == TriggerKindEnum.Event ? "Armada events" : "webhook calls";
            if (trigger.EventTypes.Count > 0) what += " (" + String.Join(", ", trigger.EventTypes) + ")";
            if (!String.IsNullOrWhiteSpace(trigger.Filter)) what += " of " + trigger.Filter;
            return what + ", through the trigger " + trigger.Name + (trigger.TargetKind == TriggerTargetKindEnum.IntakeRule ? ", kept as backlog objectives" : "");
        }

        private static string Stamp(DateTime utc)
        {
            return utc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC";
        }

        private static string Cut(string text, int max)
        {
            string trimmed = text.Trim();
            return trimmed.Length <= max ? trimmed : trimmed.Substring(0, max) + "...";
        }

        #endregion
    }
}
