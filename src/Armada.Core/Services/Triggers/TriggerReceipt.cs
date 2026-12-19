namespace Armada.Core.Services.Triggers
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What a trigger's endpoint answers a delivery: the outcome, the HTTP status, the code of a refusal and the fire it
    /// recorded.
    /// </summary>
    public sealed class TriggerReceipt
    {
        /// <summary>
        /// How the delivery was received.
        /// </summary>
        public TriggerFireOutcomeEnum Outcome { get; set; } = TriggerFireOutcomeEnum.Accepted;

        /// <summary>
        /// The HTTP status: 202 accepted, 200 replayed or ignored, 401 bad signature, 403 disabled, 404 no such trigger, 413
        /// too large, 429 rate limited.
        /// </summary>
        public int StatusCode { get; set; } = 202;

        /// <summary>
        /// The code of a refusal, or null.
        /// </summary>
        public string? Code { get; set; } = null;

        /// <summary>
        /// The fire recorded (tfr_), or null when the trigger does not exist.
        /// </summary>
        public string? FireId { get; set; } = null;

        /// <summary>
        /// One line for the sender.
        /// </summary>
        public string Message { get; set; } = String.Empty;
    }
}
