namespace Armada.Core.Harbor
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Asks a Harbor whether a package registry has a version, using a key that only that Harbor can read. The request names the
    /// secret and never carries its value, and neither does the answer.
    /// </summary>
    public class HarborRegistryProbeRequest : HarborMessage
    {
        /// <summary>Identifier of the request.</summary>
        public string RequestId { get; set; } = Guid.NewGuid().ToString("N");

        /// <summary>Tenant of the registry.</summary>
        public string TenantId { get; set; } = "";

        /// <summary>Registry identifier.</summary>
        public string RegistryId { get; set; } = "";

        /// <summary>Kind of the registry.</summary>
        public RegistryKindEnum Kind { get; set; } = RegistryKindEnum.NuGet;

        /// <summary>Address of the registry.</summary>
        public string Url { get; set; } = "";

        /// <summary>Package.</summary>
        public string Package { get; set; } = "";

        /// <summary>Version.</summary>
        public string Version { get; set; } = "";

        /// <summary>The key, by reference.</summary>
        public SecretReference? Secret { get; set; } = null;
    }
}
