namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Keeps the ids of what findings handed on.
    /// </summary>
    public sealed class RecordingFindingEscalations : IFindingEscalations
    {
        /// <summary>Findings in dispute.</summary>
        public List<string> Disputed { get; } = new List<string>();

        /// <summary>Findings whose plan is not amended again.</summary>
        public List<string> Refused { get; } = new List<string>();

        /// <inheritdoc />
        public Task DisputedAsync(Finding finding, CancellationToken token = default)
        {
            Disputed.Add(finding.Id);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task AmendmentRefusedAsync(Finding finding, string reason, CancellationToken token = default)
        {
            Refused.Add(finding.Id);
            return Task.CompletedTask;
        }
    }
}
