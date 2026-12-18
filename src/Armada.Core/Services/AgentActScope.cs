namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The agent act being recorded on this flow. What decides about a call sets its decision, its authority item or its
    /// proposal here, and the audit writes them when the call ends.
    /// </summary>
    public static class AgentActScope
    {
        private static readonly AsyncLocal<AgentAct?> _Current = new AsyncLocal<AgentAct?>();

        /// <summary>
        /// The act, or null when no agent's call is running.
        /// </summary>
        public static AgentAct? Current
        {
            get { return _Current.Value; }
        }

        /// <summary>
        /// Record that an authority item allowed the call. Does nothing when no agent's call is running.
        /// </summary>
        /// <param name="authorityItemId">Authority item.</param>
        public static void Allowed(string? authorityItemId)
        {
            AgentAct? act = _Current.Value;
            if (act == null) return;
            act.Decision = AgentActDecisionEnum.Allowed;
            act.AuthorityItemId = authorityItemId;
        }

        /// <summary>
        /// Record that the call became a proposal and was not run. Does nothing when no agent's call is running.
        /// </summary>
        /// <param name="proposalId">Proposal.</param>
        public static void Proposed(string? proposalId)
        {
            AgentAct? act = _Current.Value;
            if (act == null) return;
            act.Decision = AgentActDecisionEnum.NeedsApproval;
            act.ProposalId = proposalId;
        }

        /// <summary>
        /// Record that the call was refused and not run. Does nothing when no agent's call is running.
        /// </summary>
        /// <param name="code">Code of the refusal.</param>
        public static void Refused(string? code)
        {
            AgentAct? act = _Current.Value;
            if (act == null) return;
            act.Decision = AgentActDecisionEnum.Refused;
            act.ErrorCode = code;
        }

        internal static IDisposable Push(AgentAct act)
        {
            AgentAct? previous = _Current.Value;
            _Current.Value = act;
            return new AmbientScope(() => _Current.Value = previous);
        }
    }
}
