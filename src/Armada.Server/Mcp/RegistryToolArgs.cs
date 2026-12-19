namespace Armada.Server.Mcp
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Arguments of the registry tools. What is left out of an update stays as it is.
    /// </summary>
    public class RegistryToolArgs
    {
        /// <summary>
        /// The registry.
        /// </summary>
        public string RegistryId { get; set; } = "";

        /// <summary>
        /// Name.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Kind.
        /// </summary>
        public RegistryKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Address.
        /// </summary>
        public string? Url { get; set; } = null;

        /// <summary>
        /// Address that takes pushes, when it is another one.
        /// </summary>
        public string? PublishUrl { get; set; } = null;

        /// <summary>
        /// Page where the registry issues keys.
        /// </summary>
        public string? KeyPageUrl { get; set; } = null;

        /// <summary>
        /// Vault secret that holds the key.
        /// </summary>
        public string? SecretId { get; set; } = null;

        /// <summary>
        /// What the key can do at the registry.
        /// </summary>
        public string? KeyReach { get; set; } = null;

        /// <summary>
        /// When the registry issued the key.
        /// </summary>
        public DateTime? KeyIssuedUtc { get; set; } = null;

        /// <summary>
        /// When the key ends.
        /// </summary>
        public DateTime? KeyExpiresUtc { get; set; } = null;

        /// <summary>
        /// Whether Armada pushes itself.
        /// </summary>
        public bool? Brokered { get; set; } = null;

        /// <summary>
        /// Whether releases use it.
        /// </summary>
        public bool? Enabled { get; set; } = null;

        /// <summary>
        /// The packages vessels publish there.
        /// </summary>
        public List<RegistryPackage>? Packages { get; set; } = null;

        /// <summary>
        /// The package to ask about.
        /// </summary>
        public string? Package { get; set; } = null;

        /// <summary>
        /// The version to ask about.
        /// </summary>
        public string? Version { get; set; } = null;

        /// <summary>
        /// Write what was given to a registry.
        /// </summary>
        /// <param name="registry">Registry to change.</param>
        /// <returns>The same registry.</returns>
        /// <exception cref="ArgumentNullException">The registry is null.</exception>
        public PackageRegistry ApplyTo(PackageRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);
            registry.Name = Name ?? registry.Name;
            registry.Kind = Kind ?? registry.Kind;
            registry.Url = Url ?? registry.Url;
            registry.PublishUrl = PublishUrl ?? registry.PublishUrl;
            registry.KeyPageUrl = KeyPageUrl ?? registry.KeyPageUrl;
            registry.SecretId = SecretId ?? registry.SecretId;
            registry.KeyReach = KeyReach ?? registry.KeyReach;
            registry.KeyIssuedUtc = KeyIssuedUtc ?? registry.KeyIssuedUtc;
            registry.KeyExpiresUtc = KeyExpiresUtc ?? registry.KeyExpiresUtc;
            registry.Brokered = Brokered ?? registry.Brokered;
            registry.Enabled = Enabled ?? registry.Enabled;
            registry.Packages = Packages ?? registry.Packages;
            return registry;
        }
    }
}
