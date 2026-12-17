namespace Armada.Server.Responses
{
    using Armada.Core.Enums;

    /// <summary>
    /// Reply to reading the rebuild status when no rebuild has run.
    /// </summary>
    public class ServerRebuildNone
    {
        /// <summary>
        /// Always null.
        /// </summary>
        public ServerRebuildStatusEnum? Status { get; set; } = null;
    }
}
