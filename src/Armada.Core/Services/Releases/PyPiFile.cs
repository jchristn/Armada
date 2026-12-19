namespace Armada.Core.Services.Releases
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// One file of a Python package.
    /// </summary>
    internal sealed class PyPiFile
    {
        /// <summary>
        /// Its name.
        /// </summary>
        public string Filename { get; set; } = "";

        /// <summary>
        /// Its hashes by algorithm.
        /// </summary>
        public Dictionary<string, string>? Hashes { get; set; } = null;

        /// <summary>
        /// Whether it was yanked.
        /// </summary>
        [JsonConverter(typeof(SaidSomethingConverter))]
        public bool Yanked { get; set; } = false;
    }
}
