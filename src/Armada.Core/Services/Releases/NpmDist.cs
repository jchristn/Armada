namespace Armada.Core.Services.Releases
{
    /// <summary>
    /// The file of one version of an npm package.
    /// </summary>
    internal sealed class NpmDist
    {
        /// <summary>
        /// Its digest as subresource integrity.
        /// </summary>
        public string? Integrity { get; set; } = null;

        /// <summary>
        /// Its address.
        /// </summary>
        public string? Tarball { get; set; } = null;
    }
}
