namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A secret in the vault (AG-4.1). No list and no read carries its value: <see cref="HasValue"/> and
    /// <see cref="ValuePreview"/> say what is there, and the reveal route is the one way to read it back.
    /// </summary>
    public class Secret
    {
        #region Public-Members

        /// <summary>
        /// Event raised when a secret was revealed.
        /// </summary>
        public const string RevealedEventType = "secret.revealed";

        /// <summary>
        /// Event raised when a secret comes closer to its expiry.
        /// </summary>
        public const string ExpiringEventType = "secret.expiring";

        /// <summary>
        /// Shortest value a person may store, in characters. A shorter one cannot be taken out of logs safely.
        /// </summary>
        public const int MinValueLength = 8;

        /// <summary>
        /// Longest provider key, field or lease part, in characters.
        /// </summary>
        public const int MaxReferenceLength = 2048;

        /// <summary>
        /// Longest name.
        /// </summary>
        public const int MaxNameLength = 128;

        /// <summary>
        /// Longest description.
        /// </summary>
        public const int MaxDescriptionLength = 1000;

        /// <summary>
        /// Longest value, in characters.
        /// </summary>
        public const int MaxValueLength = 65536;

        /// <summary>
        /// Unique identifier (prefix: sec_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.SecretIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Name, unique in the tenant: letters, digits, dot, dash and underscore.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// What the secret is.
        /// </summary>
        public SecretKindEnum Kind { get; set; } = SecretKindEnum.Token;

        /// <summary>
        /// What it is for, or null.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Whether a value is stored.
        /// </summary>
        public bool HasValue { get; set; } = false;

        /// <summary>
        /// The last four characters of a value of twelve or more, or null. Shorter values have no preview.
        /// </summary>
        public string? ValuePreview { get; set; } = null;

        /// <summary>
        /// Where the value lives: <c>Admiral</c> (its database, encrypted), <c>Harbor</c> (that host alone holds it),
        /// <c>Host</c> (a variable or file of the host), <c>Provider</c> (an outside secret manager) or <c>Lease</c> (minted for
        /// each run). Only a value at the Admiral can be revealed through it.
        /// </summary>
        public string Location
        {
            get
            {
                switch (SecretReference.SourceOf(Provider))
                {
                    case SecretSourceEnum.Host: return LocationHost;
                    case SecretSourceEnum.External: return LocationProvider;
                    case SecretSourceEnum.Leased: return LocationLease;
                    default: return HarborId == null ? LocationAdmiral : LocationHarbor;
                }
            }
        }

        /// <summary>
        /// Where the value comes from.
        /// </summary>
        public SecretProviderEnum Provider { get; set; } = SecretProviderEnum.Stored;

        /// <summary>
        /// The Harbor whose host holds the value or resolves it (hbr_), or null for the Admiral.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// What the provider looks up (see <see cref="SecretReference.Key"/>), or null for a stored secret.
        /// </summary>
        public string? ReferenceKey { get; set; } = null;

        /// <summary>
        /// The field to take from the provider's answer, or null.
        /// </summary>
        public string? ReferenceField { get; set; } = null;

        /// <summary>
        /// How a lease is minted, or null.
        /// </summary>
        public SecretLeaseOptions? Lease { get; set; } = null;

        /// <summary>
        /// When the value stops working at the place that issued it, in UTC, as a person entered it, or null when not known.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// How close the expiry is, as last announced with <see cref="ExpiringEventType"/>. Replacing the value starts over.
        /// </summary>
        public SecretExpiryStageEnum ExpiryStage { get; set; } = SecretExpiryStageEnum.None;

        /// <summary>
        /// The person who created it, or null when the Admiral did.
        /// </summary>
        public string? CreatedByUserId { get; set; } = null;

        /// <summary>
        /// The person who last wrote the value, or null when the Admiral did.
        /// </summary>
        public string? ValueSetByUserId { get; set; } = null;

        /// <summary>
        /// When the value was last written, in UTC.
        /// </summary>
        public DateTime? ValueSetUtc { get; set; } = null;

        /// <summary>
        /// When it was last revealed, in UTC, or null.
        /// </summary>
        public DateTime? LastRevealedUtc { get; set; } = null;

        /// <summary>
        /// The personal tokens that may reveal it. Filled when one secret is read, null in a list.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<SecretRevealScope>? RevealScopes { get; set; } = null;

        /// <summary>
        /// When and by whom the value was written, newest first, at most 100. Never a value. Filled when one secret is read, null
        /// in a list.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<SecretValueChange>? ValueChanges { get; set; } = null;

        /// <summary>
        /// Created, in UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last changed, in UTC.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The value encrypted under the master key. Never serialized.
        /// </summary>
        [JsonIgnore]
        public string? EncryptedValue { get; set; } = null;

        /// <summary>
        /// Hash of a peer credential's value, to find it by. Never serialized.
        /// </summary>
        [JsonIgnore]
        public string? LookupHash { get; set; } = null;

        /// <summary>
        /// The location of a value the Admiral stores.
        /// </summary>
        public const string LocationAdmiral = "Admiral";

        /// <summary>
        /// The location of a value one Harbor's host stores.
        /// </summary>
        public const string LocationHarbor = "Harbor";

        /// <summary>
        /// The location of a value that is a variable or file of a host.
        /// </summary>
        public const string LocationHost = "Host";

        /// <summary>
        /// The location of a value an outside secret manager holds.
        /// </summary>
        public const string LocationProvider = "Provider";

        /// <summary>
        /// The location of a value minted for each run.
        /// </summary>
        public const string LocationLease = "Lease";

        #endregion

        #region Public-Methods

        /// <summary>
        /// The reference an <see cref="Services.Interfaces.ISecretProvider"/> resolves to get this secret's value.
        /// </summary>
        /// <returns>The reference.</returns>
        public SecretReference ToReference()
        {
            return new SecretReference { Provider = Provider, SecretId = Id, Name = Name, HarborId = HarborId, Key = ReferenceKey, Field = ReferenceField, Lease = Lease };
        }

        /// <summary>
        /// The preview kept for a value: its last four characters when it has twelve or more, otherwise null.
        /// </summary>
        /// <param name="value">Value, or null.</param>
        /// <returns>The preview, or null.</returns>
        public static string? PreviewOf(string? value)
        {
            if (String.IsNullOrEmpty(value) || value.Length < 12) return null;
            return value.Substring(value.Length - 4);
        }

        /// <summary>
        /// Whether a name may name a secret.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <returns>True when it may.</returns>
        public static bool IsValidName(string? name)
        {
            if (String.IsNullOrEmpty(name) || name.Length > MaxNameLength) return false;
            if (name.StartsWith(Constants.SecretIdPrefix, StringComparison.Ordinal)) return false;
            foreach (char c in name)
            {
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '.' || c == '-' || c == '_';
                if (!ok) return false;
            }

            return true;
        }

        #endregion
    }
}
