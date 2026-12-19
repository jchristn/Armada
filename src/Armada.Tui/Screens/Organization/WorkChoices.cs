namespace Armada.Tui.Screens.Organization
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// What a standing order or trigger form lets a person choose from. Not thread-safe.
    /// </summary>
    public class WorkChoices
    {
        /// <summary>
        /// Employees that can be woken.
        /// </summary>
        public List<Employee> Employees { get; set; } = new List<Employee>();

        /// <summary>
        /// Vessels.
        /// </summary>
        public List<Vessel> Vessels { get; set; } = new List<Vessel>();

        /// <summary>
        /// Pipelines.
        /// </summary>
        public List<Pipeline> Pipelines { get; set; } = new List<Pipeline>();

        /// <summary>
        /// Standing orders.
        /// </summary>
        public List<StandingOrder> Orders { get; set; } = new List<StandingOrder>();

        /// <summary>
        /// Linked chat channels where people talk to an executive.
        /// </summary>
        public List<ChatLink> Channels { get; set; } = new List<ChatLink>();
    }
}
