namespace Armada.Proxy.Services
{
    using Armada.Core;
    using Armada.Core.Models;

    /// <summary>
    /// Central policy gate for generic dashboard relay requests. The rules are <see cref="RelayedRoutePolicy"/>, which the
    /// Admiral applies too, so both sides refuse the same routes. On success the request's path is replaced with the
    /// canonical path, so the relayed request is exactly the request the policy evaluated.
    /// </summary>
    public class ProxyRoutePolicyService
    {
        #region Public-Methods

        /// <summary>
        /// Evaluate whether a relayed dashboard request is allowed. When allowed, <see cref="RemoteTunnelHttpRelayRequest.Path"/>
        /// is rewritten to the canonical path that was evaluated.
        /// </summary>
        /// <param name="request">Relay request.</param>
        /// <param name="statusCode">200 when allowed; 400 for a malformed or non-API path; 403 for a blocked route.</param>
        /// <param name="message">Denial reason, or null when allowed.</param>
        /// <returns>True when the request may be relayed.</returns>
        public bool TryAuthorize(RemoteTunnelHttpRelayRequest? request, out int statusCode, out string? message)
        {
            if (request == null)
            {
                statusCode = 400;
                message = "Relay request payload is required.";
                return false;
            }

            RelayedRouteDecision decision = RelayedRoutePolicy.Evaluate(request.Method, request.Path);
            statusCode = decision.StatusCode;
            message = decision.Message;
            if (decision.Allowed) request.Path = decision.CanonicalPath!;
            return decision.Allowed;
        }

        #endregion
    }
}
