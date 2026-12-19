namespace Armada.Core.Services.Publishing
{
    using System;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;

    /// <summary>
    /// One spelling for each package name, by the rules of its registry, so that what one manifest publishes and another uses
    /// can be matched (AG-8.16). Pure and thread safe.
    /// </summary>
    public static class PackageNames
    {
        private static readonly Regex _PythonSeparators = new Regex("[-_.]+", RegexOptions.Compiled);

        /// <summary>
        /// The key a package is matched on: NuGet ignores case, PyPI ignores case and the kind of separator, and an image loses
        /// the Docker Hub prefix, its tag and its digest.
        /// </summary>
        /// <param name="ecosystem">Where the package comes from.</param>
        /// <param name="name">Name as it is written.</param>
        /// <returns>The key.</returns>
        /// <exception cref="ArgumentNullException">name is null.</exception>
        public static string KeyOf(PackageEcosystemEnum ecosystem, string name)
        {
            ArgumentNullException.ThrowIfNull(name);
            string key = name.Trim();
            switch (ecosystem)
            {
                case PackageEcosystemEnum.PyPi:
                    return _PythonSeparators.Replace(key, "-").ToLowerInvariant();
                case PackageEcosystemEnum.ContainerImage:
                    key = WithoutTag(key).ToLowerInvariant();
                    foreach (string prefix in new[] { "docker.io/", "index.docker.io/", "registry-1.docker.io/" })
                    {
                        if (key.StartsWith(prefix, StringComparison.Ordinal)) key = key.Substring(prefix.Length);
                    }

                    return key.StartsWith("library/", StringComparison.Ordinal) ? key.Substring("library/".Length) : key;
                default:
                    return key.ToLowerInvariant();
            }
        }

        /// <summary>
        /// An image reference without its tag and digest.
        /// </summary>
        /// <param name="image">Image reference.</param>
        /// <returns>The name of the image.</returns>
        /// <exception cref="ArgumentNullException">image is null.</exception>
        public static string WithoutTag(string image)
        {
            ArgumentNullException.ThrowIfNull(image);
            int digest = image.IndexOf('@');
            string name = digest >= 0 ? image.Substring(0, digest) : image;
            int colon = name.LastIndexOf(':');

            // A colon before the last slash belongs to the port of the registry.
            return colon > name.LastIndexOf('/') ? name.Substring(0, colon) : name;
        }

        /// <summary>
        /// The tag or digest of an image reference, or null when it names neither.
        /// </summary>
        /// <param name="image">Image reference.</param>
        /// <returns>The tag or digest.</returns>
        /// <exception cref="ArgumentNullException">image is null.</exception>
        public static string? TagOf(string image)
        {
            ArgumentNullException.ThrowIfNull(image);
            string name = WithoutTag(image);
            return image.Length > name.Length + 1 ? image.Substring(name.Length + 1) : null;
        }
    }
}
