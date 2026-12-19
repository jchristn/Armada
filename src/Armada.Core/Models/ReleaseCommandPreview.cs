namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// One command a release would run (AG-8.14).
    /// </summary>
    public class ReleaseCommandPreview
    {
        /// <summary>
        /// The stage that runs it.
        /// </summary>
        public ReleaseStageEnum Stage { get; set; } = ReleaseStageEnum.BuildAndTest;

        /// <summary>
        /// What it is.
        /// </summary>
        public string Label { get; set; } = "";

        /// <summary>
        /// The command. Keys are named by their variable and never shown.
        /// </summary>
        public string Command { get; set; } = "";
    }
}
