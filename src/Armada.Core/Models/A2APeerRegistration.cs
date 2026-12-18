namespace Armada.Core.Models
{
    /// <summary>
    /// A registered peer with its credential, which is shown this once.
    /// </summary>
    public class A2APeerRegistration
    {
        /// <summary>
        /// The peer.
        /// </summary>
        public A2APeer Peer { get; set; } = new A2APeer();

        /// <summary>
        /// The credential the peer sends as a bearer token. It is not shown again.
        /// </summary>
        public string Credential { get; set; } = string.Empty;
    }
}
