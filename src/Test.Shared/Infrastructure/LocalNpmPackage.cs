namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;

    /// <summary>
    /// A package of the local npm registry.
    /// </summary>
    internal sealed class LocalNpmPackage
    {
        /// <summary>
        /// Every version that ever existed. npm never takes one of them again.
        /// </summary>
        public HashSet<string> Times { get; } = new HashSet<string>();

        /// <summary>
        /// The versions it serves.
        /// </summary>
        public SortedDictionary<string, LocalNpmVersion> Versions { get; } = new SortedDictionary<string, LocalNpmVersion>();
    }
}
