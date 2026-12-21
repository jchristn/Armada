namespace Armada.Core.Models
{
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>Change only a landing mode. Explicit null clears the override.</summary>
    public sealed class LandingModeChangeRequest
    {
        /// <summary>None, LocalMerge, MergeAndPush, PullRequest, MergeQueue, or null to inherit.</summary>
        [JsonRequired]
        [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
        public LandingModeEnum? LandingMode { get; set; }
    }
}
