namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// What can be set of a registry, when it is added and later.
    /// </summary>
    public class RegistryFieldSettings : OutputSettings
    {
        /// <summary>
        /// Vault secret that holds the key, by name or id. Never the key itself
        /// </summary>
        [Description("Vault secret that holds the key, by name or id. Never the key itself")]
        [CommandOption("--secret <ID>")]
        public string? SecretId { get; set; } = null;

        /// <summary>
        /// Address that takes pushes, when it is another one
        /// </summary>
        [Description("Address that takes pushes, when it is another one")]
        [CommandOption("--publish-url <URL>")]
        public string? PublishUrl { get; set; } = null;

        /// <summary>
        /// When the key ends, as a date. When its secret has a date of its own, that one counts
        /// </summary>
        [Description("When the key ends, as a date. When its secret has a date of its own, that one counts")]
        [CommandOption("--expires <DATE>")]
        public string? Expires { get; set; } = null;

        /// <summary>
        /// What the key can push to at the registry
        /// </summary>
        [Description("What the key can push to at the registry")]
        [CommandOption("--key-reach <TEXT>")]
        public string? KeyReach { get; set; } = null;

        /// <summary>
        /// Page where the registry issues keys
        /// </summary>
        [Description("Page where the registry issues keys")]
        [CommandOption("--key-page <URL>")]
        public string? KeyPage { get; set; } = null;

        /// <summary>
        /// Whether Armada pushes itself, so no captain gets the key (true or false)
        /// </summary>
        [Description("Whether Armada pushes itself, so no captain gets the key (true or false)")]
        [CommandOption("--brokered <BOOL>")]
        public bool? Brokered { get; set; } = null;

        /// <summary>
        /// Vessel that publishes a package here: its name or ID
        /// </summary>
        [Description("Vessel that publishes a package here: its name or ID")]
        [CommandOption("--vessel <VESSEL>")]
        public string? Vessel { get; set; } = null;

        /// <summary>
        /// Name of that package at the registry
        /// </summary>
        [Description("Name of that package at the registry")]
        [CommandOption("--package <NAME>")]
        public string? Package { get; set; } = null;

        /// <summary>
        /// Which built files it is, such as *.nupkg
        /// </summary>
        [Description("Which built files it is, such as *.nupkg")]
        [CommandOption("--artifact <PATTERN>")]
        public string? Artifact { get; set; } = null;
    }
}
