namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for registering a tool server.
    /// </summary>
    public class ToolServerAddSettings : ToolServerChangeSettings
    {
        /// <summary>
        /// Name of the server: letters, digits, '-' and '_'
        /// </summary>
        [Description("Name of the server: letters, digits, '-' and '_'")]
        [CommandArgument(0, "<NAME>")]
        public string Name { get; set; } = "";

        /// <summary>
        /// Require what a new server cannot do without.
        /// </summary>
        /// <returns>The validation result.</returns>
        public override ValidationResult Validate()
        {
            if (Command == null && Url == null) return ValidationResult.Error("Say how the server is reached: --command <COMMAND> or --url <URL>.");
            if (Effect == null) return ValidationResult.Error("Say what its tools can do: --effect ReadOnly, Writes or Outward.");
            return base.Validate();
        }
    }
}
