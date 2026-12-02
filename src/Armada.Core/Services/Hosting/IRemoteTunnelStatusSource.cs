namespace Armada.Core.Services.Hosting
{
    using Armada.Core.Models;

    /// <summary>
    /// Outbound remote-tunnel status for the Admiral's status reports (R17-3.1).
    /// Thread safety: implementations must be safe to call from any thread.
    /// </summary>
    public interface IRemoteTunnelStatusSource
    {
        /// <summary>
        /// Current tunnel status.
        /// </summary>
        /// <returns>The status, or null when no tunnel is configured.</returns>
        RemoteTunnelStatus? GetRemoteTunnelStatus();
    }
}
