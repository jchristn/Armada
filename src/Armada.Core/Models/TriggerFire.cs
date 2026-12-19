namespace Armada.Core.Models
{
    using System;
    using System.Text.Json.Serialization;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One delivery a trigger received, whatever its outcome, and what it started (AG-5.7). The payload is stored as it
    /// arrived and is delivered only as untrusted content. Attribution names the trigger's employee and the trigger kind.
    /// </summary>
    public class TriggerFire : AttributedRecord
    {
        #region Public-Members

        /// <summary>
        /// Identifier (tfr_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.TriggerFireIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// The trigger (trg_ prefix).
        /// </summary>
        public string TriggerId { get; set; } = String.Empty;

        /// <summary>
        /// What the trigger listens to.
        /// </summary>
        public TriggerKindEnum Kind { get; set; } = TriggerKindEnum.Webhook;

        /// <summary>
        /// How the delivery was received.
        /// </summary>
        public TriggerFireOutcomeEnum Outcome { get; set; } = TriggerFireOutcomeEnum.Accepted;

        /// <summary>
        /// What an accepted delivery started, or null for one that was not accepted.
        /// </summary>
        public TriggerFireResultEnum? Result { get; set; } = null;

        /// <summary>
        /// Why: the reason of a refusal, a skip or a failure, or what started.
        /// </summary>
        public string? ResultMessage { get; set; } = null;

        /// <summary>
        /// What started, when something did.
        /// </summary>
        public TriggerStartKindEnum? StartedKind { get; set; } = null;

        /// <summary>
        /// The id of what started: a wake, an inbox item, an objective or a voyage.
        /// </summary>
        public string? StartedId { get; set; } = null;

        /// <summary>
        /// The fire whose digest carried this one, when a batch started it.
        /// </summary>
        public string? BatchFireId { get; set; } = null;

        /// <summary>
        /// True for a test a person sent with a sample payload.
        /// </summary>
        public bool IsTest { get; set; } = false;

        /// <summary>
        /// The delivery id a repeat is known by: GitHub's X-GitHub-Delivery, the signature of a webhook, or the id of an
        /// Armada event. Set only on an accepted delivery.
        /// </summary>
        public string? DeliveryId { get; set; } = null;

        /// <summary>
        /// The GitHub event (issues, pull_request and so on) or the Armada event type.
        /// </summary>
        public string? EventName { get; set; } = null;

        /// <summary>
        /// The action inside a GitHub event (opened, labeled and so on).
        /// </summary>
        public string? Action { get; set; } = null;

        /// <summary>
        /// Where it came from outside, for example owner/repo#12, or the id of the Armada event.
        /// </summary>
        public string? SourceId { get; set; } = null;

        /// <summary>
        /// One line on what arrived, written from the payload; it is outside text.
        /// </summary>
        public string? Summary { get; set; } = null;

        /// <summary>
        /// Size of the body in bytes.
        /// </summary>
        public int PayloadBytes { get; set; } = 0;

        /// <summary>
        /// The body as it arrived, for an accepted delivery. Lists leave it out.
        /// </summary>
        public string? Payload { get; set; } = null;

        /// <summary>
        /// Created.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When what it starts was started, or null while it waits in a batch.
        /// </summary>
        public DateTime? DeliveredUtc { get; set; } = null;

        /// <summary>
        /// Trace context it came with (W3C traceparent), or null.
        /// </summary>
        [JsonIgnore]
        public string? TraceParent { get; set; } = null;

        #endregion
    }
}
