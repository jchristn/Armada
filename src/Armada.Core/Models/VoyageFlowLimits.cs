namespace Armada.Core.Models
{
    /// <summary>
    /// How much of a voyage a <see cref="VoyageFlow"/> carries. Runs and texts of a stage are bounded by <see cref="MissionFlowLimits"/>.
    /// </summary>
    public static class VoyageFlowLimits
    {
        #region Public-Members

        /// <summary>Most stages over all missions of the voyage.</summary>
        public const int MaxStages = 300;

        #endregion
    }
}
