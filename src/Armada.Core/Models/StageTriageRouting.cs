namespace Armada.Core.Models
{
    using System.ComponentModel;
    using System.ComponentModel.DataAnnotations;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a triaged item goes (AG-6.13).
    /// </summary>
    public class StageTriageRouting
    {
        /// <summary>
        /// Route it to someone.
        /// </summary>
        public const string Route = "route";

        /// <summary>
        /// Close it: a duplicate, spam or nothing to do.
        /// </summary>
        public const string Close = "close";

        /// <summary>
        /// Hand it to the manager or a person.
        /// </summary>
        public const string Escalate = "escalate";

        /// <summary>
        /// Leave it for later.
        /// </summary>
        public const string Defer = "defer";

        /// <summary>
        /// route, close, escalate or defer.
        /// </summary>
        [JsonPropertyName("decision")]
        [Required]
        [AllowedValues(Route, Close, Escalate, Defer)]
        [Description("route (to target), close, escalate (to your manager or a person) or defer.")]
        public string Decision { get; set; } = "";

        /// <summary>
        /// Who or what receives it, for route: an employee id or name, or a queue.
        /// </summary>
        [JsonPropertyName("target")]
        [Description("For route: who or what receives the item, such as an employee id or name, or a queue.")]
        public string? Target { get; set; } = null;

        /// <summary>
        /// Why.
        /// </summary>
        [JsonPropertyName("reason")]
        [Required]
        [Description("Why the item goes there.")]
        public string Reason { get; set; } = "";
    }
}
