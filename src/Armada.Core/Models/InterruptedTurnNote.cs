namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What a turn is told about the interrupted turns before it.
    /// </summary>
    public class InterruptedTurnNote
    {
        /// <summary>The text for the prompt.</summary>
        public string Text { get; set; } = String.Empty;

        /// <summary>The interrupted turns it covers.</summary>
        [CollectionBound(5, Reason = "At most TurnService.MaxToldTurns interrupted turns are read")]
        public List<string> TurnIds { get; set; } = new List<string>();
    }
}
