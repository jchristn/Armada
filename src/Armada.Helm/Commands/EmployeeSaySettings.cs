namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada employee say</c>.
    /// </summary>
    public class EmployeeSaySettings : ExecutiveSaySettings
    {
        /// <summary>
        /// Vessel a new conversation reads, by id or name.
        /// </summary>
        [Description("Give a new conversation this vessel (id or name) to read, in a reading dock that lands nothing")]
        [CommandOption("--vessel <VESSEL>")]
        public string? Vessel { get; set; }
    }
}
