namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Whether one condition of a publish holds (AG-8.12).
    /// </summary>
    public class ReleaseConditionResult
    {
        /// <summary>
        /// The condition.
        /// </summary>
        public ReleaseConditionEnum Condition { get; set; } = ReleaseConditionEnum.PublishAuthority;

        /// <summary>
        /// The registry, for a condition of one registry.
        /// </summary>
        public string? RegistryId { get; set; } = null;

        /// <summary>
        /// Whether it holds.
        /// </summary>
        public bool Holds { get; set; } = false;

        /// <summary>
        /// What holds or what is missing, and who can fix it.
        /// </summary>
        public string Message { get; set; } = "";
    }
}
