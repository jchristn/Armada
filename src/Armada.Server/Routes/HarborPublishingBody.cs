namespace Armada.Server.Routes
{
    /// <summary>
    /// The part of a Harbor update that says whether it is a publishing host. A body that leaves it out keeps it as it is.
    /// </summary>
    internal sealed class HarborPublishingBody
    {
        /// <summary>
        /// Whether the Harbor is a publishing host, or null to leave that as it is.
        /// </summary>
        public bool? PublishingHost { get; set; } = null;
    }
}
