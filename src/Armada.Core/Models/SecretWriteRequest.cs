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
        /// The value, required on create. On a change, null keeps the stored value and anything else replaces it.
        /// </summary>
        public string? Value { get; set; } = null;
    }
}
