namespace Armada.Server
{
    using System;
    using Armada.Core.Services;
    using Armada.Runtimes.Logins;

    /// <summary>
    /// Hands the hosted-mode policy (2.0.0) and the outbound URL guard to the Admiral's services, so that on an Admiral
    /// shared by unrelated tenants none of them runs a command or reads a file on the Admiral's host for a tenant, or
    /// sends a request to an internal address. Off hosted mode every service behaves as before: the policy allows the
    /// Admiral's host and the guard passes every URL through unchanged.
    /// </summary>
    internal static class ServerHostedModeWiring
    {
        /// <summary>
        /// Give the policy and guard to the services the server built.
        /// </summary>
        /// <param name="components">Server components, after the services are created.</param>
        /// <param name="loginHosts">The runtime login host channel.</param>
        /// <param name="provenance">The model probe's provenance probe.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        internal static void Apply(ArmadaServerComponents components, RuntimeLoginHostChannel loginHosts, StageProvenanceProbe provenance)
        {
            if (components == null) throw new ArgumentNullException(nameof(components));
            if (loginHosts == null) throw new ArgumentNullException(nameof(loginHosts));
            if (provenance == null) throw new ArgumentNullException(nameof(provenance));

            HostedModePolicy policy = new HostedModePolicy(components.Settings);
            OutboundUrlGuard guard = new OutboundUrlGuard(components.Settings);

            components.DefaultWorkflowProfiles.Policy = policy;
            components.DeploymentService.OutboundGuard = guard;
            components.ModelEndpointService.OutboundGuard = guard;
            components.ModelProbeService.ServedContextReader = (endpoint, model, token) => ModelProbeServedContext.ReadOllamaAsync(endpoint, model, guard, token);
            provenance.OutboundGuard = guard;
            loginHosts.Policy = policy;
            if (components.RuntimeLoginOperations is RuntimeLoginOperations operations) operations.Policy = policy;
            components.UsageAccess.Policy = policy;
            components.CaptainTools.Policy = policy;
        }
    }
}
