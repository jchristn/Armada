namespace Armada.Core.Models
{
    /// <summary>
    /// A repository that a release would update (AG-8.14, AG-8.16).
    /// </summary>
    public class ReleaseDependent
    {
        /// <summary>
        /// The vessel.
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// Its name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// What it uses, or why it is left for a person.
        /// </summary>
        public string? Detail { get; set; } = null;
    }
}
