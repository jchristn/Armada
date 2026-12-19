namespace Armada.Core.Services.Triggers
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Chat;
    using Armada.Core.Services.Untrusted;

    /// <summary>
    /// What an employee receives when a trigger fires (AG-5.7, AG-5.8): one digest for a batch of fires, in which every
    /// word that came from outside is wrapped as untrusted content. A flood of a hundred deliveries becomes one digest that
    /// lists them all and quotes the newest few in full. Stateless.
    /// </summary>
    public static class TriggerDigest
    {
        #region Public-Members

        /// <summary>
        /// How many fires the digest lists one by one; the rest are counted.
        /// </summary>
        public const int MaxListed = 50;

        /// <summary>
        /// How many payloads the digest quotes.
        /// </summary>
        public const int MaxQuoted = 5;

        /// <summary>
        /// The longest quoted payload, in characters.
        /// </summary>
        public const int MaxQuotedLength = 4000;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Render the digest of a batch.
        /// </summary>
        /// <param name="trigger">The trigger.</param>
        /// <param name="fires">Its fires, oldest first.</param>
        /// <param name="deliveries">What each fire says, by fire id; a fire without one is listed by its summary.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static string Render(Trigger trigger, IReadOnlyList<TriggerFire> fires, IReadOnlyDictionary<string, TriggerDelivery> deliveries)
        {
            ArgumentNullException.ThrowIfNull(trigger);
            ArgumentNullException.ThrowIfNull(fires);
            ArgumentNullException.ThrowIfNull(deliveries);
            StringBuilder text = new StringBuilder();
            text.Append("Trigger ").Append(trigger.Name).Append(" (").Append(trigger.Kind.ToString()).Append(", ").Append(trigger.Id).Append(") received ")
                .Append(fires.Count.ToString(CultureInfo.InvariantCulture)).Append(fires.Count == 1 ? " delivery" : " deliveries");
            if (fires.Count > 0) text.Append(" from ").Append(fires[0].CreatedUtc.ToString("u", CultureInfo.InvariantCulture));
            text.Append(". ").Append(UntrustedContent.EmployeeGuidance).Append('\n');

            if (trigger.Kind == TriggerKindEnum.Chat) text.Append(ChatWakePrompt.Guidance).Append(" An unlinked_message is from somebody who is not linked to Armada.").Append('\n');

            foreach (TriggerFire fire in fires.Take(MaxListed))
            {
                deliveries.TryGetValue(fire.Id, out TriggerDelivery? delivery);
                text.Append("- ").Append(fire.Id).Append(' ').Append(fire.CreatedUtc.ToString("u", CultureInfo.InvariantCulture)).Append(' ')
                    .Append(Plain(fire.EventName ?? "webhook"));
                if (!String.IsNullOrEmpty(fire.Action)) text.Append('/').Append(Plain(fire.Action));
                text.Append(": ").Append(UntrustedContent.WrapInline(delivery?.Source ?? UntrustedSourceEnum.WebhookPayload, TriggerDeliveryReader.Clip(delivery?.Summary ?? fire.Summary, TriggerDeliveryReader.MaxSummaryLength), fire.SourceId));
                if (!String.IsNullOrEmpty(fire.StartedId)) text.Append(" (").Append(fire.StartedKind?.ToString() ?? "started").Append(' ').Append(fire.StartedId).Append(')');
                text.Append('\n');
            }

            if (fires.Count > MaxListed) text.Append("- and ").Append((fires.Count - MaxListed).ToString(CultureInfo.InvariantCulture)).Append(" more.\n");

            foreach (TriggerFire fire in fires.Skip(Math.Max(0, fires.Count - MaxQuoted)))
            {
                if (!deliveries.TryGetValue(fire.Id, out TriggerDelivery? delivery)) continue;
                text.Append('\n').Append("Delivery ").Append(fire.Id).Append(':').Append('\n');
                if (!String.IsNullOrEmpty(delivery.Title)) text.Append("Title: ").Append(UntrustedContent.WrapInline(delivery.Source, TriggerDeliveryReader.Clip(delivery.Title, 300), delivery.SourceId)).Append('\n');
                if (!String.IsNullOrEmpty(delivery.Url)) text.Append("Link: ").Append(UntrustedContent.WrapInline(delivery.Source, TriggerDeliveryReader.Clip(delivery.Url, 300), null)).Append('\n');
                if (delivery.Labels.Count > 0) text.Append("Labels: ").Append(UntrustedContent.WrapInline(delivery.Source, TriggerDeliveryReader.Clip(String.Join(", ", delivery.Labels), 300), null)).Append('\n');
                if (!String.IsNullOrEmpty(delivery.Body)) text.Append(UntrustedContent.Wrap(delivery.Source, Cut(delivery.Body), delivery.SourceId)).Append('\n');
            }

            return text.ToString().TrimEnd();
        }

        /// <summary>
        /// The description of a voyage a Pipeline trigger dispatches: what fired it, with the payload as untrusted content.
        /// </summary>
        /// <param name="trigger">The trigger.</param>
        /// <param name="fire">The fire.</param>
        /// <param name="delivery">What it says.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static string Dispatch(Trigger trigger, TriggerFire fire, TriggerDelivery delivery)
        {
            ArgumentNullException.ThrowIfNull(fire);
            ArgumentNullException.ThrowIfNull(delivery);
            return Render(trigger, new[] { fire }, new Dictionary<string, TriggerDelivery>(StringComparer.Ordinal) { [fire.Id] = delivery });
        }

        #endregion

        #region Private-Methods

        private static string Cut(string text)
        {
            return text.Length <= MaxQuotedLength ? text : text.Substring(0, MaxQuotedLength) + "\n...";
        }

        private static string Plain(string text)
        {
            StringBuilder plain = new StringBuilder();
            foreach (char c in text.Take(60))
            {
                if (Char.IsLetterOrDigit(c) || c == '.' || c == '_' || c == '-') plain.Append(c);
            }

            return plain.Length == 0 ? "event" : plain.ToString();
        }

        #endregion
    }
}
