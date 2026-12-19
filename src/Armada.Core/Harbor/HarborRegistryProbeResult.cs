namespace Armada.Core.Harbor
{
    using Armada.Core.Models;

    /// <summary>
    /// What a Harbor found at a package registry. It never holds the key.
    /// </summary>
    public class HarborRegistryProbeResult : HarborMessage
    {
        /// <summary>Identifier of the request this answers.</summary>
        public string RequestId { get; set; } = "";

        /// <summary>What the registry said. Null when it was not asked.</summary>
        public RegistryProbeResult? Result { get; set; } = null;

        /// <summary>Why the registry was not asked. Null when it was.</summary>
        public string? Error { get; set; } = null;
    }
}
