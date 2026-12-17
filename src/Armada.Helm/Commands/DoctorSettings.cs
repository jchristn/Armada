namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;

    /// <summary>
    /// Settings for doctor command.
    /// </summary>
    public class DoctorSettings : BaseSettings
    {
        /// <summary>
        /// Report what an upgrade to 2.0 would do to this machine's installation, and change nothing.
        /// </summary>
        [Description("Report what the upgrade to 2.0 would move, drop or be unable to keep on this machine. Changes nothing")]
        [CommandOption("--upgrade-check")]
        public bool UpgradeCheck { get; set; } = false;
    }
}
