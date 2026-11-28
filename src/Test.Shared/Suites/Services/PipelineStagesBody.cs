namespace Test.Shared.Suites.Services
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// The stages a pipeline update sends (<c>PUT /api/v1/pipelines/{name}</c> with <c>Stages</c> only), as the Helm
    /// <c>pipeline stage-target</c> tests read it back.
    /// </summary>
    public sealed class PipelineStagesBody
    {
        /// <summary>
        /// Stages sent.
        /// </summary>
        public List<PipelineStage> Stages { get; set; } = new List<PipelineStage>();
    }
}
