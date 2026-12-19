namespace Test.Shared.Infrastructure
{
    using System;
    using System.Security.Cryptography;
    using System.Text.Json.Nodes;

    /// <summary>
    /// A version of a package of the local npm registry.
    /// </summary>
    internal sealed class LocalNpmVersion
    {
        /// <summary>
        /// The manifest as it was published.
        /// </summary>
        public string Manifest { get; set; } = "{}";

        /// <summary>
        /// The tarball.
        /// </summary>
        public byte[] Data { get; set; } = Array.Empty<byte>();

        /// <summary>
        /// Its file name.
        /// </summary>
        public string File { get; set; } = "";

        /// <summary>
        /// The deprecation message, or null.
        /// </summary>
        public string? Deprecated { get; set; } = null;

        /// <summary>
        /// The version as the registry serves it.
        /// </summary>
        /// <param name="tarball">Address of the tarball.</param>
        /// <returns>JSON.</returns>
        public string Render(string tarball)
        {
            JsonObject node = JsonNode.Parse(Manifest)!.AsObject();
            node["dist"] = new JsonObject
            {
                ["tarball"] = tarball, ["integrity"] = "sha512-" + Convert.ToBase64String(SHA512.HashData(Data)), ["shasum"] = Convert.ToHexString(SHA1.HashData(Data)).ToLowerInvariant()
            };
            if (Deprecated != null) node["deprecated"] = Deprecated;
            return node.ToJsonString();
        }
    }
}
