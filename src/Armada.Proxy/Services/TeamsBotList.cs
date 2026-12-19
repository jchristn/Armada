namespace Armada.Proxy.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using Armada.Core.Services.Chat.Teams;

    /// <summary>
    /// The Teams bots of one connected Admiral, as it last named them.
    /// </summary>
    internal sealed class TeamsBotList
    {
        /// <summary>
        /// Lets one request at a time ask the Admiral.
        /// </summary>
        internal SemaphoreSlim One { get; } = new SemaphoreSlim(1, 1);

        /// <summary>
        /// The bots.
        /// </summary>
        internal volatile List<TeamsBot> Bots = new List<TeamsBot>();

        /// <summary>
        /// When they were read.
        /// </summary>
        internal DateTime ReadUtc { get; set; } = DateTime.MinValue;
    }
}
