namespace Armada.Helm.Commands
{
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Settings for captain list command.
    /// </summary>
    public class CaptainListSettings : BaseSettings
    {
        /// <summary>
        /// Only captains bound to this runtime login (ID or name).
        /// </summary>
        [Description("Only captains bound to this runtime login (ID or name)")]
        [CommandOption("--login <LOGIN>")]
        public string? Login { get; set; }
    }
}
