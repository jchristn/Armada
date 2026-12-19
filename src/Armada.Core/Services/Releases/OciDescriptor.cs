namespace Armada.Core.Services.Releases
{
    /// <summary>
    /// What an OCI manifest or index points at.
    /// </summary>
    public sealed class OciDescriptor
    {
        /// <summary>
        /// Media type.
        /// </summary>
        public string MediaType { get; set; } = "";

        /// <summary>
        /// Digest.
        /// </summary>
        public string Digest { get; set; } = "";

        /// <summary>
        /// Size in bytes.
        /// </summary>
        public long Size { get; set; } = 0;

        /// <summary>
        /// The platform, for an image of an index.
        /// </summary>
        public OciPlatform? Platform { get; set; } = null;

        /// <summary>
        /// The platform as text, or the digest when none is named.
        /// </summary>
        public string Name
        {
            get { return Platform == null ? Digest : Platform.ToString(); }
        }
    }
}
