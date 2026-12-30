namespace Armada.Core.Services
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// One logical mission of a voyage while its flow is put together: the first stage and the ids of all its stages.
    /// </summary>
    internal sealed class VoyageFlowLane
    {
        #region Internal-Members

        /// <summary>The first stage.</summary>
        internal MissionSummary Root { get; }

        /// <summary>Every stage in order, the first included.</summary>
        internal List<string> StageIds { get; } = new List<string>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate from a logical mission.
        /// </summary>
        /// <param name="node">The logical mission.</param>
        internal VoyageFlowLane(MissionTreeNode node)
        {
            Root = node.Mission;
            StageIds.Add(node.Mission.Id);
            foreach (MissionSummary stage in node.Stages) StageIds.Add(stage.Id);
        }

        #endregion
    }
}
