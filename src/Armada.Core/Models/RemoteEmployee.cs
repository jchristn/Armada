namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;
    using Armada.Core.Services.Remote;

    /// <summary>
    /// A remote employee: its employee record, its agent, and the differences of a changed card a person has to accept.
    /// </summary>
    public class RemoteEmployee
    {
        /// <summary>
        /// The employee.
        /// </summary>
        public Employee Employee { get; set; } = new Employee();

        /// <summary>
        /// Its agent.
        /// </summary>
        public RemoteAgent Agent { get; set; } = new RemoteAgent();

        /// <summary>
        /// When a changed card waits, what changed, one line a field. Empty otherwise.
        /// </summary>
        [CollectionBound(RemoteCards.MaxChanges)]
        public List<string> CardChanges { get; set; } = new List<string>();

        /// <summary>
        /// When a changed card waits, what names it: the SHA-256 of the card and of whether its signature was verified. Send it
        /// back to accept this card. Null otherwise.
        /// </summary>
        public string? PendingCardHash { get; set; } = null;
    }
}
