namespace Armada.Tui.Screens.Publishing
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// What can be chosen when a secret is granted.
    /// </summary>
    public class SecretGrantChoices
    {
        /// <summary>
        /// Secrets, without values. Never null.
        /// </summary>
        public List<Secret> Secrets { get; set; } = new List<Secret>();

        /// <summary>
        /// Employees that run in Armada. Never null.
        /// </summary>
        public List<Employee> Employees { get; set; } = new List<Employee>();

        /// <summary>
        /// Vessels. Never null.
        /// </summary>
        public List<Vessel> Vessels { get; set; } = new List<Vessel>();

        /// <summary>
        /// Workflow profiles. Never null.
        /// </summary>
        public List<WorkflowProfile> Profiles { get; set; } = new List<WorkflowProfile>();

        /// <summary>
        /// Registries. Never null.
        /// </summary>
        public List<PackageRegistry> Registries { get; set; } = new List<PackageRegistry>();

        /// <summary>
        /// Tool servers. Never null.
        /// </summary>
        public List<ToolServer> ToolServers { get; set; } = new List<ToolServer>();

        /// <summary>
        /// Harbors. Never null.
        /// </summary>
        public List<Harbor> Harbors { get; set; } = new List<Harbor>();
    }
}
