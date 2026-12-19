namespace Test.Shared.Infrastructure.Scenarios
{
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// A release of a repository to registries on this machine. Its missions run the commands Armada writes, as a captain would.
    /// </summary>
    public sealed class ScenarioRelease
    {
        /// <summary>
        /// The repository.
        /// </summary>
        public string Vessel { get; set; } = "";

        /// <summary>
        /// The employee that prepares and publishes it.
        /// </summary>
        public string Employee { get; set; } = "";

        /// <summary>
        /// The registries a person added, each with the key and the authority to publish there.
        /// </summary>
        public List<RegistryKindEnum> Registries { get; set; } = new List<RegistryKindEnum>();
    }
}
