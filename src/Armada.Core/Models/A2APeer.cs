namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// An outside caller of A2A (AG-4.12): a name, a credential, the employees and duties it may ask for, and a rate. A person
    /// registers it. It is a principal of the audit trail, and its tasks open lineages whose root is Peer.
    /// </summary>
    public class A2APeer
    {
        /// <summary>
        /// ID (apr_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.PeerIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Name, unique in the tenant.
        /// </summary>
        public string Name { get; set; } = String.Empty;

        /// <summary>
        /// What it is, for people.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Whether it may call.
        /// </summary>
        public A2APeerStateEnum State { get; set; } = A2APeerStateEnum.Active;

        /// <summary>
        /// The employees it may ask for, by id. Empty with no duties is nobody.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> Employees { get; set; } = new List<string>();

        /// <summary>
        /// The duties it may ask for, on any employee of the tenant that is exposed to it.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<DutyEnum> Duties { get; set; } = new List<DutyEnum>();

        /// <summary>
        /// Tasks it may send in one hour.
        /// </summary>
        public int TasksPerHour { get; set; } = 60;

        /// <summary>
        /// Tasks of it that may be unfinished at once.
        /// </summary>
        public int TasksAtOnce { get; set; } = 5;

        /// <summary>
        /// Tasks it may send in one day.
        /// </summary>
        public int TasksPerDay { get; set; } = 500;

        /// <summary>
        /// The start of its credential, so a person can tell two apart. The credential itself is shown once.
        /// </summary>
        public string? CredentialPreview { get; set; } = null;

        /// <summary>
        /// The vault secret (kind PeerCredential) that holds its credential. Setting a new value on the secret rotates the
        /// credential; removing the peer deletes the secret.
        /// </summary>
        public string SecretId { get; set; } = String.Empty;

        /// <summary>
        /// The person who registered it.
        /// </summary>
        public string? CreatedByUserId { get; set; } = null;

        /// <summary>
        /// When it last called.
        /// </summary>
        public DateTime? LastSeenUtc { get; set; } = null;

        /// <summary>
        /// Created.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;
    }
}
