namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a finding of the upgrade is about.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum UpgradeFindingKindEnum
    {
        /// <summary>
        /// A persona had no tenant and became an employee of the default tenant.
        /// </summary>
        PersonaTenantAssigned,

        /// <summary>
        /// A persona became an employee under another name, because its name was taken.
        /// </summary>
        PersonaRenamed,

        /// <summary>
        /// Rows name a persona that does not exist, so they have no employee id.
        /// </summary>
        NameNotResolved,

        /// <summary>
        /// Rows name a persona that could be more than one, so they have no employee id.
        /// </summary>
        NameAmbiguous,

        /// <summary>
        /// A captain's allowed personas could not be expressed exactly as duties.
        /// </summary>
        CaptainRestriction,

        /// <summary>
        /// A captain's preferred persona, which 2.0 has no field for.
        /// </summary>
        CaptainPreference,

        /// <summary>
        /// The persona overrides of a project profile could not be read.
        /// </summary>
        ProjectProfile,

        /// <summary>
        /// A Mux captain whose config directory is or is not a runtime login now.
        /// </summary>
        MuxDirectory,

        /// <summary>
        /// A settings key that 2.0 ignores.
        /// </summary>
        Setting,

        /// <summary>
        /// The same settings change is needed in the template settings.json is written from.
        /// </summary>
        SettingsTemplate,

        /// <summary>
        /// An auto-approve switch is on.
        /// </summary>
        AutoApprove,

        /// <summary>
        /// The seeded administrator still has its known password or token.
        /// </summary>
        DefaultCredential,

        /// <summary>
        /// A server database with no confirmed backup.
        /// </summary>
        Backup,

        /// <summary>
        /// The database is too old, too new or not complete.
        /// </summary>
        Schema,

        /// <summary>
        /// A client or a Harbor that must be updated with the Admiral.
        /// </summary>
        Client,

        /// <summary>
        /// Tokens that still work are in the clear in the backup taken before the upgrade.
        /// </summary>
        TokensInBackup,

        /// <summary>
        /// A well-known default password or token was taken away.
        /// </summary>
        DefaultCredentialRetired,

        /// <summary>
        /// A record of the 1.x API key that moved from the tenant ten_system to default under another name, was removed as an
        /// unused copy of a built-in employee, or stayed because default has one with the same key.
        /// </summary>
        SystemTenantMoved
    }
}
