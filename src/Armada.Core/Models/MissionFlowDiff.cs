namespace Armada.Core.Models
{
    /// <summary>
    /// Size of a change in a <see cref="MissionFlow"/>.
    /// </summary>
    public class MissionFlowDiff
    {
        #region Public-Members

        /// <summary>Files changed.</summary>
        public int Files { get; set; } = 0;

        /// <summary>Lines added.</summary>
        public int Added { get; set; } = 0;

        /// <summary>Lines removed.</summary>
        public int Removed { get; set; } = 0;

        #endregion
    }
}
