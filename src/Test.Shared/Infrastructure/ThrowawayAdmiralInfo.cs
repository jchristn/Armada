namespace Test.Shared.Infrastructure
{
    /// <summary>
    /// How to reach a <see cref="ThrowawayAdmiral"/>.
    /// </summary>
    public sealed class ThrowawayAdmiralInfo
    {
        /// <summary>
        /// REST base URL.
        /// </summary>
        public string BaseUrl { get; set; } = "";

        /// <summary>
        /// Personal token of the default administrator.
        /// </summary>
        public string AdminToken { get; set; } = "";

        /// <summary>
        /// A vessel to dispatch to.
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// Bare repository behind the vessel.
        /// </summary>
        public string RepositoryPath { get; set; } = "";
    }
}
