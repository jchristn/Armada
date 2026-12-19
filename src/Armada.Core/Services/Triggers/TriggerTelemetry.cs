namespace Armada.Core.Services.Triggers
{
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core.Enums;

    /// <summary>
    /// <c>armada.triggers.fires.total</c> on the Armada meter (AG-5.28): every delivery a trigger received, by the trigger's
    /// kind and how it was received. No id becomes a label.
    /// </summary>
    public static class TriggerTelemetry
    {
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Fires = _Meter.CreateCounter<long>("armada.triggers.fires.total", null, "Deliveries triggers received, by kind and outcome");

        /// <summary>
        /// Count a delivery.
        /// </summary>
        /// <param name="kind">The trigger's kind.</param>
        /// <param name="outcome">How it was received.</param>
        public static void Count(TriggerKindEnum kind, TriggerFireOutcomeEnum outcome)
        {
            _Fires.Add(1, new TagList { { "kind", KindLabel(kind) }, { "outcome", OutcomeLabel(outcome) } });
        }

        /// <summary>
        /// The label of a kind.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>webhook, event, github or chat.</returns>
        public static string KindLabel(TriggerKindEnum kind)
        {
            switch (kind)
            {
                case TriggerKindEnum.Webhook: return "webhook";
                case TriggerKindEnum.Event: return "event";
                case TriggerKindEnum.GitHub: return "github";
                case TriggerKindEnum.Chat: return "chat";
                default: return TelemetryLabel.Other;
            }
        }

        /// <summary>
        /// The label of an outcome.
        /// </summary>
        /// <param name="outcome">Outcome.</param>
        /// <returns>accepted, bad_signature, replayed, too_large, rate_limited, disabled or ignored.</returns>
        public static string OutcomeLabel(TriggerFireOutcomeEnum outcome)
        {
            switch (outcome)
            {
                case TriggerFireOutcomeEnum.Accepted: return "accepted";
                case TriggerFireOutcomeEnum.BadSignature: return "bad_signature";
                case TriggerFireOutcomeEnum.Replayed: return "replayed";
                case TriggerFireOutcomeEnum.TooLarge: return "too_large";
                case TriggerFireOutcomeEnum.RateLimited: return "rate_limited";
                case TriggerFireOutcomeEnum.Disabled: return "disabled";
                case TriggerFireOutcomeEnum.Ignored: return "ignored";
                default: return TelemetryLabel.Other;
            }
        }
    }
}
