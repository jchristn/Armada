namespace Armada.Core.Database
{
    /// <summary>
    /// A row of a 1.x table that holds a secret in the clear, read while the upgrade moves it. Never logged.
    /// </summary>
    internal sealed class StoredClearSecret
    {
        internal string Id { get; init; } = "";

        internal string TenantId { get; init; } = "";

        internal string Value { get; init; } = "";

        internal string? SecretId { get; init; } = null;

        internal string? EncryptedValue { get; init; } = null;
    }
}
