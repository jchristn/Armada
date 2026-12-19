namespace Armada.Core.Settings
{
    /// <summary>
    /// What the vault is known to hold for one secret of the settings. In memory only.
    /// </summary>
    internal sealed class SettingsSecretCopy
    {
        /// <summary>
        /// The secret's id.
        /// </summary>
        internal string SecretId { get; init; } = "";

        /// <summary>
        /// What the settings called it.
        /// </summary>
        internal string Reference { get; init; } = "";

        /// <summary>
        /// Its value.
        /// </summary>
        internal string Value { get; init; } = "";
    }
}
