namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of the commands that write the value of a secret.
    /// </summary>
    public class SecretValueSettings : OutputSettings
    {
        /// <summary>
        /// Name of the secret.
        /// </summary>
        [Description("Name: letters, digits, dot, dash and underscore")]
        [CommandArgument(0, "<NAME>")]
        public string Name { get; set; } = "";

        /// <summary>
        /// Description.
        /// </summary>
        [Description("What the secret is for")]
        [CommandOption("--description <TEXT>")]
        public string? Description { get; set; }

        /// <summary>
        /// File to read the value from.
        /// </summary>
        [Description("Read the value from this file. Without it the value is asked for without echo. From another program: --from-file <(command)")]
        [CommandOption("--from-file <PATH>")]
        public string? FromFile { get; set; }

        /// <summary>
        /// When the value expires.
        /// </summary>
        [Description("When the value expires: a date such as 2027-03-31, or a number of days such as 90d")]
        [CommandOption("--expires <WHEN>")]
        public string? Expires { get; set; }
    }
}
