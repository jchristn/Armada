namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Compares a2a.publicBaseUrl with the address the remote tunnel gives the Admiral (AG-4.17).
    /// </summary>
    public static class A2APublicAddressCheck
    {
        /// <summary>
        /// Compare them.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <param name="tunnelUrl">The tunnel's address, or null when the tunnel is off or its address is not valid.</param>
        /// <param name="instanceId">The instance id the Admiral gives the proxy.</param>
        /// <returns>The finding.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public static A2APublicAddress Compare(ArmadaSettings settings, Uri? tunnelUrl, string instanceId)
        {
            ArgumentNullException.ThrowIfNull(settings);
            A2APublicAddress found = new A2APublicAddress { Configured = settings.A2A.PublicBaseUrl };
            if (tunnelUrl != null) found.Tunnel = A2ARelayPath.PublicBaseUrl(tunnelUrl, instanceId);
            if (found.Configured == null)
            {
                found.Message = found.Tunnel == null
                    ? "Agent Cards name the Admiral's own address, which callers on this network reach. To publish employees further, set a2a.publicBaseUrl."
                    : "Agent Cards name the Admiral's own address, which callers of the proxy cannot reach. To publish employees through the proxy, set a2a.publicBaseUrl to " + found.Tunnel + ".";
                return found;
            }

            if (found.Tunnel == null)
            {
                found.Message = "Agent Cards name " + found.Configured + ".";
                return found;
            }

            found.Mismatch = !Same(found.Configured, found.Tunnel);
            found.Message = found.Mismatch
                ? "Agent Cards name " + found.Configured + ", but the tunnel puts this Admiral at " + found.Tunnel + ". Set a2a.publicBaseUrl to that address, unless something else forwards the first one here."
                : "Agent Cards name " + found.Configured + ", the address the tunnel gives this Admiral.";
            return found;
        }

        private static bool Same(string left, string right)
        {
            Uri one = new Uri(left);
            Uri other = new Uri(right);
            return Uri.Compare(one, other, UriComponents.SchemeAndServer, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0
                && String.Equals(one.AbsolutePath.TrimEnd('/'), other.AbsolutePath.TrimEnd('/'), StringComparison.Ordinal);
        }
    }
}
