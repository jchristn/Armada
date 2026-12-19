namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// One limit of a guard, as it is named under guards in settings.json.
    /// </summary>
    public class GuardSetting
    {
        /// <summary>
        /// Name of the setting, such as lineageWork.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// The guard it belongs to.
        /// </summary>
        public GuardEnum Guard { get; set; } = GuardEnum.LineageWork;

        /// <summary>
        /// What the limit counts, such as per hour or days.
        /// </summary>
        public string Unit { get; set; } = "";

        /// <summary>
        /// Whether a higher number is the stricter one, as for a time that must pass.
        /// </summary>
        public bool HigherIsStricter { get; set; } = false;

        /// <summary>
        /// The setting that switches this one on and off, or null when it has its own switch.
        /// </summary>
        public string? OnWith { get; set; } = null;
    }
}
