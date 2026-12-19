namespace Armada.Core.Services.Releases
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// One version of an npm package.
    /// </summary>
    internal sealed class NpmVersion
    {
        /// <summary>
        /// Its file.
        /// </summary>
        public NpmDist? Dist { get; set; } = null;

        /// <summary>
        /// Whether it is deprecated.
        /// </summary>
        [JsonConverter(typeof(SaidSomethingConverter))]
        public bool Deprecated { get; set; } = false;
    }
}
