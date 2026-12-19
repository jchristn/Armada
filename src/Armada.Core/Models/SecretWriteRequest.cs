namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Body of POST /api/v1/secrets and PUT /api/v1/secrets/{id}. Writing a value is a person's act.
    /// </summary>
    public class SecretWriteRequest
    {
        /// <summary>
        /// Name, required on create: letters, digits, dot, dash and underscore, at most 128. A change renames the secret.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Kind, Token when a create leaves it out. It cannot be changed.
        /// </summary>
        public SecretKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// What it is for, at most 1,000 characters. Null keeps it on a change.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// The value, required on create for a secret the Admiral stores, at least 8 characters. Never sent for a secret that a
        /// Harbor holds or a provider answers: such a request is refused. On a change, null keeps the stored value and anything
        /// else replaces it.
        /// </summary>
        public string? Value { get; set; } = null;

        /// <summary>
        /// Where the value comes from, Stored when a create leaves it out. It cannot be changed.
        /// </summary>
        public SecretProviderEnum? Provider { get; set; } = null;

        /// <summary>
        /// The Harbor on whose host the value is (hbr_). Left out, it is at the Admiral or on its host. It cannot be changed.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// What the provider looks up: a variable, a path, the name at an outside secret manager, a program or a token endpoint.
        /// Required for every provider but Stored.
        /// </summary>
        public string? ReferenceKey { get; set; } = null;

        /// <summary>
        /// The field of the provider's answer that is the value. An empty one removes it on a change.
        /// </summary>
        public string? ReferenceField { get; set; } = null;

        /// <summary>
        /// How a leased credential is minted and revoked, for the providers LeaseCommand and LeaseTokenExchange.
        /// </summary>
        public SecretLeaseOptions? Lease { get; set; } = null;

        /// <summary>
        /// When the value stops working, in UTC. Replacing the value forgets the old expiry.
        /// </summary>
        public System.DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// On a change, true removes the expiry.
        /// </summary>
        public bool RemoveExpiry { get; set; } = false;
    }
}
