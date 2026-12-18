namespace Armada.Core.Models
{
    /// <summary>
    /// A Harbor that the upgraded Admiral refuses until a newer one is installed.
    /// </summary>
    public class UpgradeHarbor
    {
        /// <summary>
        /// Harbor id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Harbor name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// The operating system it reported last; null when it never did.
        /// </summary>
        public string? OsPlatform { get; set; } = null;
    }
}
