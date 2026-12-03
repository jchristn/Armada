namespace Armada.Server.WebSocket
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using SyslogLogging;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;

    /// <summary>
    /// Data payload for the restart_mission WebSocket command.
    /// </summary>
    public class MissionRestartData
    {
        /// <summary>
        /// Optional new title. If null or empty, the original title is preserved.
        /// </summary>
        public string? Title { get; set; }

        /// <summary>
        /// Optional new description/instructions. If null or empty, the original description is preserved.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Optional new stage budget in minutes (1 to 1440) for a stage held over its budget; it must exceed the time the
        /// stage already ran.
        /// </summary>
        public int? StageBudgetMinutes { get; set; }

        /// <summary>
        /// Optional captain to run the stage; it becomes a strict Captain target.
        /// </summary>
        public string? RequestedCaptainId { get; set; }
    }
}
