namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada notify update</c>.
    /// </summary>
    public class NotifyUpdateSettings : NotifyWriteSettings
    {
        /// <summary>
        /// Endpoint id.
        /// </summary>
        [Description("Endpoint ID (nep_ prefix)")]
        [CommandArgument(0, "<id>")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// New name.
        /// </summary>
        [Description("New name")]
        [CommandOption("--name")]
        public string? Name { get; set; } = null;

        /// <summary>
        /// New address.
        /// </summary>
        [Description("New address")]
        [CommandOption("--url")]
        public string? Url { get; set; } = null;

        /// <summary>
        /// Whether it is sent to.
        /// </summary>
        [Description("true to send to it, false to stop")]
        [CommandOption("--active")]
        public bool? Active { get; set; } = null;

        /// <summary>
        /// Make a new signing secret.
        /// </summary>
        [Description("Make a new signing secret and print it once")]
        [CommandOption("--rotate-secret")]
        public bool RotateSecret { get; set; } = false;
    }
}
