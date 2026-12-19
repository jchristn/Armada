namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.IO;

    /// <summary>
    /// A container image read from an OCI image layout.
    /// </summary>
    public sealed class OciLayout
    {
        /// <summary>
        /// Digest of the image, or of the index of its platforms.
        /// </summary>
        public string RootDigest { get; set; } = "";

        /// <summary>
        /// Media type of the image or the index.
        /// </summary>
        public string RootMediaType { get; set; } = "";

        /// <summary>
        /// The images of an index, one for each platform. Empty for an image of one platform.
        /// </summary>
        public List<OciDescriptor> Platforms { get; } = new List<OciDescriptor>();

        /// <summary>
        /// Every blob by its digest.
        /// </summary>
        public Dictionary<string, byte[]> Blobs { get; } = new Dictionary<string, byte[]>(StringComparer.Ordinal);

        /// <summary>
        /// A blob.
        /// </summary>
        /// <param name="digest">Digest.</param>
        /// <returns>The bytes.</returns>
        /// <exception cref="InvalidDataException">Thrown when the layout does not hold it.</exception>
        public byte[] Blob(string digest)
        {
            return Blobs.TryGetValue(digest, out byte[]? data) ? data : throw new InvalidDataException("The image layout does not hold " + digest + ".");
        }
    }
}
