namespace Armada.Core.Models
{
    /// <summary>
    /// One place where a repository writes its version (AG-8.11).
    /// </summary>
    public class VersionLocation
    {
        /// <summary>
        /// The vessel.
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// Order.
        /// </summary>
        public int Ordinal { get; set; } = 0;

        /// <summary>
        /// File, relative to the repository.
        /// </summary>
        public string Path { get; set; } = "";

        /// <summary>
        /// Regular expression whose first group is the version.
        /// </summary>
        public string Pattern { get; set; } = "";

        /// <summary>
        /// What the place is.
        /// </summary>
        public string? Description { get; set; } = null;
    }
}
