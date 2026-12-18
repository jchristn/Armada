namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// One act a turn made, as the turn after an interrupted one is told about it.
    /// </summary>
    public class TurnAct
    {
        /// <summary>Tool or operation, for example dispatch.</summary>
        public string Name { get; set; } = String.Empty;

        /// <summary>The act in one sentence.</summary>
        public string Summary { get; set; } = String.Empty;

        /// <summary>What became of it, for example Executed, Pending or Failed.</summary>
        public string Outcome { get; set; } = String.Empty;

        /// <summary>When the act was made (UTC).</summary>
        public DateTime AtUtc { get; set; } = DateTime.UtcNow;
    }
}
