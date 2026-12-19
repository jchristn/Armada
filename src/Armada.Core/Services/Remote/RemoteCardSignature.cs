namespace Armada.Core.Services.Remote
{
    /// <summary>
    /// One signature of an Agent Card, as far as Armada compares it.
    /// </summary>
    public class RemoteCardSignature
    {
        /// <summary>
        /// The protected header.
        /// </summary>
        public string? Protected { get; set; } = null;
    }
}
