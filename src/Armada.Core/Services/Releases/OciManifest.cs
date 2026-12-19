namespace Armada.Core.Services.Releases
{
    using System.Collections.Generic;

    /// <summary>
    /// An OCI image manifest or index, as far as Armada reads it.
    /// </summary>
    public sealed class OciManifest
    {
        /// <summary>
        /// Media type.
        /// </summary>
        public string? MediaType { get; set; } = null;

        /// <summary>
        /// Configuration of an image.
        /// </summary>
        public OciDescriptor? Config { get; set; } = null;

        /// <summary>
        /// Layers of an image.
        /// </summary>
        public List<OciDescriptor>? Layers { get; set; } = null;

        /// <summary>
        /// Images of an index.
        /// </summary>
        public List<OciDescriptor>? Manifests { get; set; } = null;
    }
}
