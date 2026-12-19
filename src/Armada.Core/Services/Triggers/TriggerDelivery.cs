namespace Armada.Core.Services.Triggers
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// What one delivery to a trigger says, read from its payload: the event, the thing it is about and its text. Every text
    /// field is outside text.
    /// </summary>
    public sealed class TriggerDelivery
    {
        /// <summary>
        /// The GitHub event (issues, pull_request and so on), the Armada event type, or "webhook".
        /// </summary>
        public string EventName { get; set; } = String.Empty;

        /// <summary>
        /// The action inside a GitHub event, or null.
        /// </summary>
        public string? Action { get; set; } = null;

        /// <summary>
        /// The repository of a GitHub delivery (owner/name), or null.
        /// </summary>
        public string? Repository { get; set; } = null;

        /// <summary>
        /// The vessel of an Armada event, or null.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Where it came from: owner/repo#12 for an issue or pull request, owner/repo@tag for a release, owner/repo/runs/id for
        /// a workflow run, the id of an Armada event, or null.
        /// </summary>
        public string? SourceId { get; set; } = null;

        /// <summary>
        /// "issue" or "pull_request" when the delivery is about one, which is what an intake rule turns into an objective.
        /// </summary>
        public string? SourceType { get; set; } = null;

        /// <summary>
        /// Title of the issue, pull request or release, or the message of an Armada event.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// Body of the issue, pull request, comment or release.
        /// </summary>
        public string? Body { get; set; } = null;

        /// <summary>
        /// Link to it.
        /// </summary>
        public string? Url { get; set; } = null;

        /// <summary>
        /// Labels of the issue or pull request.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> Labels { get; set; } = new List<string>();

        /// <summary>
        /// Whether the issue or pull request is closed.
        /// </summary>
        public bool Closed { get; set; } = false;

        /// <summary>
        /// The lineage of an Armada event, or null.
        /// </summary>
        public string? CauseLineageId { get; set; } = null;

        /// <summary>
        /// Where the text came from, for its untrusted mark.
        /// </summary>
        public UntrustedSourceEnum Source { get; set; } = UntrustedSourceEnum.WebhookPayload;

        /// <summary>
        /// Why the trigger takes nothing from it, or null when it does.
        /// </summary>
        public string? IgnoredBecause { get; set; } = null;

        /// <summary>
        /// One line on what arrived.
        /// </summary>
        public string Summary { get; set; } = String.Empty;
    }
}
