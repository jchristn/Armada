namespace Armada.Core.Models
{
    /// <summary>
    /// Accept the changed Agent Card of a remote employee: the one the person read, and no newer one.
    /// </summary>
    public class RemoteCardAcceptRequest
    {
        /// <summary>
        /// <see cref="RemoteEmployee.PendingCardHash"/> of the card the person read. Required.
        /// </summary>
        public string? PendingCardHash { get; set; } = null;
    }
}
