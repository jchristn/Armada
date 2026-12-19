namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Who does one mission of a dispatch, and who else could have, so that a caller sees when Armada chose someone other
    /// than the person asked for. Returned by the dispatch responses only; never stored.
    /// </summary>
    public class DispatchAssignment
    {
        /// <summary>
        /// Most missions a dispatch answer names.
        /// </summary>
        public const int MaxAssignments = 100;

        /// <summary>
        /// Most other employees named for one mission.
        /// </summary>
        public const int MaxOthers = 10;

        /// <summary>
        /// Mission (msn_ prefix).
        /// </summary>
        public string MissionId { get; set; } = "";

        /// <summary>
        /// Its title.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Name of the employee that does it, or null.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// The duty it does.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// When the dispatch named nobody: the others who stood for the duty, the first 10. Null when there are none.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [CollectionBound(MaxOthers, Reason = "Enough to see that a choice was made; enumerate lists every employee")]
        public List<string>? ChosenOver { get; set; } = null;
    }
}
