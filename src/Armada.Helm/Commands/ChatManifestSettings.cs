namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for reading what creates the app at Slack or Teams.
    /// </summary>
    public class ChatManifestSettings : OutputSettings
    {
        /// <summary>
        /// Slack or Teams
        /// </summary>
        [Description("Slack or Teams")]
        [CommandArgument(0, "<SERVICE>")]
        public string Service { get; set; } = "";

        /// <summary>
        /// Teams: the connection the app is for, by name or ID. Then the messaging endpoint is complete
        /// </summary>
        [Description("Teams: the connection the app is for, by name or ID. Then the messaging endpoint is complete")]
        [CommandOption("--connection <CONNECTION>")]
        public string? Connection { get; set; } = null;

        /// <summary>
        /// Teams, before there is a connection: application (client) ID of the app registration
        /// </summary>
        [Description("Teams, before there is a connection: application (client) ID of the app registration")]
        [CommandOption("--app-id <ID>")]
        public string? AppId { get; set; } = null;

        /// <summary>
        /// Teams: the public https address of this Admiral, when the server does not know it
        /// </summary>
        [Description("Teams: the public https address of this Admiral, when the server does not know it")]
        [CommandOption("--address <URL>")]
        public string? Address { get; set; } = null;

        /// <summary>
        /// What the app is called there (default Armada)
        /// </summary>
        [Description("What the app is called there (default Armada)")]
        [CommandOption("--name <NAME>")]
        public string? Name { get; set; } = null;

        /// <summary>
        /// Save it: the manifest, or for a path that ends in .zip the app package of Teams
        /// </summary>
        [Description("Save it: the manifest, or for a path that ends in .zip the app package of Teams")]
        [CommandOption("--output|-o <PATH>")]
        public string? Output { get; set; } = null;

        /// <summary>
        /// Replace the file when it exists
        /// </summary>
        [Description("Replace the file when it exists")]
        [CommandOption("--force|-f")]
        public bool Force { get; set; } = false;
    }
}
