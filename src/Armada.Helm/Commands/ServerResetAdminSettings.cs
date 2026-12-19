namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the server reset-admin command.
    /// </summary>
    public class ServerResetAdminSettings : BaseSettings
    {
        /// <summary>
        /// Email of the administrator.
        /// </summary>
        [Description("The administrator's email (default: the first administrator, or the only one)")]
        [CommandOption("--email <EMAIL>")]
        public string? Email { get; set; } = null;
    }
}
