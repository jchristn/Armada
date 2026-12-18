namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Keeps the landing proposals it is given, and can fail once.
    /// </summary>
    public sealed class LandingProposalRecorder : ILandingProposals
    {
        /// <summary>
        /// Proposals filed.
        /// </summary>
        public List<LandingProposal> Filed { get; } = new List<LandingProposal>();

        /// <summary>
        /// Fail the next proposal.
        /// </summary>
        public bool FailNext { get; set; } = false;

        private readonly ILandingProposals? _Inner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="inner">Where proposals go as well, or null.</param>
        public LandingProposalRecorder(ILandingProposals? inner)
        {
            _Inner = inner;
        }

        /// <inheritdoc />
        public async Task ProposeAsync(LandingProposal proposal, CancellationToken token = default)
        {
            if (FailNext)
            {
                FailNext = false;
                throw new InvalidOperationException("The proposal could not be filed.");
            }

            Filed.Add(proposal);
            if (_Inner != null) await _Inner.ProposeAsync(proposal, token).ConfigureAwait(false);
        }
    }
}
