namespace Armada.Core.Database
{
    /// <summary>
    /// A credential of a 1.x installation, with its value in the clear, while the upgrade hashes it.
    /// </summary>
    internal sealed class StoredClearToken
    {
        /// <summary>
        /// Credential id.
        /// </summary>
        internal string Id { get; init; } = "";

        /// <summary>
        /// The value.
        /// </summary>
        internal string Value { get; init; } = "";
    }
}
