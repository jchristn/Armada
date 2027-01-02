namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Why an unfinished mission stands still and what comes next. Computed by the server when a single mission is read;
    /// never stored, and a value sent by a caller is ignored.
    /// </summary>
    public class MissionStanding
    {
        #region Public-Members

        /// <summary>The reason (English), or null when Armada recorded none. Never a guess.</summary>
        public string? Reason { get; set; } = null;

        /// <summary>Catalog key of Reason for a client in another language, or null when it is English only.</summary>
        public string? ReasonKey { get; set; } = null;

        /// <summary>Values of the placeholders of ReasonKey, or null when it has none.</summary>
        [CollectionBound(8, Reason = "The placeholders of one sentence")]
        public Dictionary<string, string>? ReasonParams { get; set; } = null;

        /// <summary>What happens next, or what a person can do (English). Never empty.</summary>
        public string NextStep { get; set; } = "";

        /// <summary>Catalog key of NextStep for a client in another language, or null when it is English only.</summary>
        public string? NextStepKey { get; set; } = null;

        /// <summary>Values of the placeholders of NextStepKey, or null when it has none.</summary>
        [CollectionBound(8, Reason = "The placeholders of one sentence")]
        public Dictionary<string, string>? NextStepParams { get; set; } = null;

        /// <summary>The armada command of the next step, or null when it needs none or the caller may not run it.</summary>
        public string? Command { get; set; } = null;

        #endregion
    }
}
