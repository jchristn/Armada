namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for trying a release again.
    /// </summary>
    public class ReleaseRetrySettings : ReleaseStatusSettings
    {
        /// <summary>
        /// Go on although the registry's answer was unclear or the smoke command failed
        /// </summary>
        [Description("Go on although the registry's answer was unclear or the smoke command failed")]
        [CommandOption("--accept")]
        public bool Accept { get; set; } = false;
    }
}
