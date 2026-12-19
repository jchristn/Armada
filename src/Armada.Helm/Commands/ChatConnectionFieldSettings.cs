namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// What can be set of a chat connection, when it is added and later.
    /// </summary>
    public class ChatConnectionFieldSettings : OutputSettings
    {
        /// <summary>
        /// Teams: directory (tenant) ID of the app registration
        /// </summary>
        [Description("Teams: directory (tenant) ID of the app registration")]
        [CommandOption("--tenant-id <ID>")]
        public string? WorkspaceId { get; set; } = null;

        /// <summary>
        /// Teams: application (client) ID of the app registration
        /// </summary>
        [Description("Teams: application (client) ID of the app registration")]
        [CommandOption("--app-id <ID>")]
        public string? AppId { get; set; } = null;

        /// <summary>
        /// Teams: Https (recommended) or Socket, a preview of Microsoft for new bots that needs no public address
        /// </summary>
        [Description("Teams: Https (recommended) or Socket, a preview of Microsoft for new bots that needs no public address")]
        [CommandOption("--delivery <WAY>")]
        public string? Delivery { get; set; } = null;

        /// <summary>
        /// Slack: read the bot token (xoxb-) from this file. Without it the token is asked for without echo
        /// </summary>
        [Description("Slack: read the bot token (xoxb-) from this file. Without it the token is asked for without echo")]
        [CommandOption("--bot-token-file <PATH>")]
        public string? BotTokenFile { get; set; } = null;

        /// <summary>
        /// Slack: read the app-level token (xapp-) from this file. Without it the token is asked for without echo
        /// </summary>
        [Description("Slack: read the app-level token (xapp-) from this file. Without it the token is asked for without echo")]
        [CommandOption("--app-token-file <PATH>")]
        public string? AppTokenFile { get; set; } = null;

        /// <summary>
        /// Teams: read the client secret from this file. Without it the secret is asked for without echo
        /// </summary>
        [Description("Teams: read the client secret from this file. Without it the secret is asked for without echo")]
        [CommandOption("--client-secret-file <PATH>")]
        public string? ClientSecretFile { get; set; } = null;

        /// <summary>
        /// Teams: the day the client secret ends, as Microsoft Entra shows it. Armada warns before that day
        /// </summary>
        [Description("Teams: the day the client secret ends, as Microsoft Entra shows it. Armada warns before that day")]
        [CommandOption("--secret-expires <DATE>")]
        public string? SecretExpires { get; set; } = null;
    }
}
