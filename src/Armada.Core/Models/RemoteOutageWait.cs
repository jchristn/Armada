namespace Armada.Core.Models
{
    /// <summary>
    /// A merge that waits for a remote that git cannot reach.
    /// </summary>
    internal sealed class RemoteOutageWait
    {
        /// <summary>The oldest waiting entry of the repository.</summary>
        public MergeEntry Entry { get; set; } = null!;

        /// <summary>The outage.</summary>
        public RemoteOutage Outage { get; set; } = null!;
    }
}
