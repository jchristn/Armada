namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The claim on one version of one package at one registry (AG-8.13), made before anything is pushed. One claim stands at a time, so two releases cannot both push.
    /// </summary>
    public class PublishIntent
    {
        /// <summary>
        /// Id (<c>pin_</c>).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.PublishIntentIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The registry.
        /// </summary>
        public string RegistryId { get; set; } = "";

        /// <summary>
        /// The vessel.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// The package, as the registry compares names.
        /// </summary>
        public string Package { get; set; } = "";

        /// <summary>
        /// The version, as the registry compares versions.
        /// </summary>
        public string Version { get; set; } = "";

        /// <summary>
        /// Unique while the claim stands. Null once it is abandoned, which frees the version.
        /// </summary>
        public string? ClaimKey { get; set; } = null;

        /// <summary>
        /// The release that claimed it.
        /// </summary>
        public string ReleaseId { get; set; } = "";

        /// <summary>
        /// The lineage of that release.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The employee that claimed it.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The Publish mission that last held it.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Where it stands.
        /// </summary>
        public PublishIntentStateEnum State { get; set; } = PublishIntentStateEnum.Intent;

        /// <summary>
        /// Whether the registry already held this version with the digest that was built.
        /// </summary>
        public bool AlreadyPublished { get; set; } = false;

        /// <summary>
        /// Digest of what was built, in the form the registry reports.
        /// </summary>
        public string? ExpectedDigest { get; set; } = null;

        /// <summary>
        /// Digest the registry reported last.
        /// </summary>
        public string? RegistryDigest { get; set; } = null;

        /// <summary>
        /// When a push could first have begun: the key was handed over, or Armada started the push itself.
        /// </summary>
        public DateTime? PushStartedUtc { get; set; } = null;

        /// <summary>
        /// When it was known to be pushed.
        /// </summary>
        public DateTime? PushedUtc { get; set; } = null;

        /// <summary>
        /// When the registry confirmed it.
        /// </summary>
        public DateTime? ConfirmedUtc { get; set; } = null;

        /// <summary>
        /// How often a push was started.
        /// </summary>
        public int Attempts { get; set; } = 0;

        /// <summary>
        /// Why it was abandoned, burned or stopped.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// When it was claimed.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The parts of a publish with several, in push order. The index of a container image is last.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<PublishIntentPart> Parts { get; set; } = new List<PublishIntentPart>();

        /// <summary>
        /// Whether the version may have reached the registry.
        /// </summary>
        public bool MayHavePushed
        {
            get { return State != PublishIntentStateEnum.Intent && State != PublishIntentStateEnum.Abandoned || PushStartedUtc.HasValue; }
        }

        /// <summary>
        /// Whether a person declared its push lost: it may be published, nobody knows, and it is not pushed again.
        /// </summary>
        [JsonIgnore]
        public bool IsDeclaredLost
        {
            get { return State == PublishIntentStateEnum.Pushed && PushStartedUtc.HasValue && !PushedUtc.HasValue; }
        }

        /// <summary>
        /// The key that makes a claim unique.
        /// </summary>
        /// <param name="registryId">Registry.</param>
        /// <param name="package">Package.</param>
        /// <param name="version">Version.</param>
        /// <returns>The key.</returns>
        public static string KeyOf(string registryId, string package, string version)
        {
            return registryId + "|" + package + "|" + version;
        }
    }
}
