namespace Armada.Core.Hosting
{
    /// <summary>
    /// What a desktop tool needs from the local Admiral's settings file (where its logs are), read leniently when the whole file does not pass <see cref="Armada.Core.Settings.ArmadaSettings"/> validation.
    /// </summary>
    public class LocalAdmiralSettingsHints
    {
        #region Public-Members

        /// <summary>
        /// Log directory, or null when not set.
        /// </summary>
        public string? LogDirectory { get; set; } = null;

        #endregion
    }
}
