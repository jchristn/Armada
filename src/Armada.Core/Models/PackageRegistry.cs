namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A registry that packages are published to (AG-8.9): what kind it is, where it is, and which secret opens it.
    /// </summary>
    public class PackageRegistry
    {
        /// <summary>
        /// Id (<c>reg_</c>).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.RegistryIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Name, unique in the tenant.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// What kind of registry it is.
        /// </summary>
        public RegistryKindEnum Kind { get; set; } = RegistryKindEnum.NuGet;

        /// <summary>
        /// Address the packages go to: the v3 index of a NuGet feed or a folder, the root of an npm registry, a Python index or a container registry.
        /// </summary>
        public string Url { get; set; } = "";

        /// <summary>
        /// Address a push goes to, when it is not <see cref="Url"/>. A Python index uploads to another address than it serves from.
        /// </summary>
        public string? PublishUrl { get; set; } = null;

        /// <summary>
        /// Page of the registry where a person makes a new key. Null uses the one known for the kind.
        /// </summary>
        public string? KeyPageUrl { get; set; } = null;

        /// <summary>
        /// Secret in the vault that holds the key (<c>sec_</c>), or null for a registry that takes pushes without one. Never the value.
        /// </summary>
        public string? SecretId { get; set; } = null;

        /// <summary>
        /// What the key can push to at the registry, as the person entered it: its packages, or an owner.
        /// </summary>
        public string? KeyReach { get; set; } = null;

        /// <summary>
        /// When the key was made, which says how long its life is.
        /// </summary>
        public DateTime? KeyIssuedUtc { get; set; } = null;

        /// <summary>
        /// When the key expires, as the person entered it.
        /// </summary>
        public DateTime? KeyExpiresUtc { get; set; } = null;

        /// <summary>
        /// What the last publish said about the key.
        /// </summary>
        public RegistryKeyStateEnum KeyState { get; set; } = RegistryKeyStateEnum.Unknown;

        /// <summary>
        /// Why the key is suspect.
        /// </summary>
        public string? KeySuspectReason { get; set; } = null;

        /// <summary>
        /// Whether Armada pushes itself through <c>publish_package</c>, so the captain never holds the key.
        /// </summary>
        public bool Brokered { get; set; } = false;

        /// <summary>
        /// Whether releases may publish here.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// When it was added.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The packages each vessel publishes here.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<RegistryPackage> Packages { get; set; } = new List<RegistryPackage>();

        /// <summary>
        /// How its key stands, filled when the registry is read. Null for a registry that takes pushes without a key.
        /// </summary>
        public RegistryKeyStatus? Key { get; set; } = null;
    }
}
