namespace Armada.Core.Services.Releases
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Takes a release of the pipeline on after its workflow ended well (AG-8.20): the registries are asked, the release is recorded
    /// and its dependents are updated, as after a push of Armada's own.
    /// </summary>
    public sealed class ReleaseWorkflowFollowUp : IReleaseWorkflowFollowUp
    {
        private readonly ReleasePipelineService _Pipeline;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="pipeline">The release pipeline.</param>
        /// <exception cref="ArgumentNullException">Thrown when the pipeline is null.</exception>
        public ReleaseWorkflowFollowUp(ReleasePipelineService pipeline)
        {
            _Pipeline = pipeline ?? throw new ArgumentNullException(nameof(pipeline));
        }

        /// <inheritdoc />
        public async Task<string?> SucceededAsync(ReleaseWorkflow workflow, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(workflow);
            ReleaseRun? run = await _Pipeline.Parts.Database.ReleaseRuns.ReadAsync(workflow.ReleaseId, token).ConfigureAwait(false);
            if (run == null) return "The workflow ended well. Confirm the version in the registry, then mark the release shipped.";
            _ = _Pipeline.Wake(workflow.ReleaseId);
            return "The workflow ended well. The release asks its registries now.";
        }
    }
}
