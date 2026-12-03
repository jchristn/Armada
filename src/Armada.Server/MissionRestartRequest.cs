namespace Armada.Server
{
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Runtime.InteropServices;
    using System.Text.Json;
    using SyslogLogging;
    using Voltaic;
    using Armada.Core;
    using ArmadaConstants = Armada.Core.Constants;
    using Armada.Core.Database;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Server.Mcp;
    using Armada.Server.WebSocket;

    /// <summary>
    /// Request model for restarting a failed or cancelled mission, or a stage held over its time budget, with optional
    /// instruction, budget and captain changes.
    /// </summary>
    public class MissionRestartRequest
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
        /// Optional new stage budget in minutes (1 to 1440), for a stage held over its budget (R17-6.4). It must exceed the
        /// time the stage already ran; it clears the stage's reroute exclusions.
        /// </summary>
        public int? StageBudgetMinutes { get; set; }

        /// <summary>
        /// Optional captain to run the stage (R17-6.4): it becomes a strict Captain target and clears the stage's reroute
        /// exclusions. 400 when the captain does not exist in the mission's tenant.
        /// </summary>
        public string? RequestedCaptainId { get; set; }
    }
}
