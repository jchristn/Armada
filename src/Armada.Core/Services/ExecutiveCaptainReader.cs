namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Says which captains an executive may use and how many of them can hold an act for approval.
    /// </summary>
    public static class ExecutiveCaptainReader
    {
        /// <summary>
        /// Count the captains of one executive.
        /// </summary>
        /// <param name="executive">Executive.</param>
        /// <param name="captains">Captains to choose from. Those of other tenants and inactive ones are left out.</param>
        /// <param name="settings">Settings, for the captains the server lists for employees without routing of their own.</param>
        /// <returns>The counts.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static ExecutiveCaptains Read(Employee executive, IEnumerable<Captain> captains, ArmadaSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(executive);
            ArgumentNullException.ThrowIfNull(captains);
            bool limited = ExecutiveCaptainRouter.IsLimitedByServerSetting(executive, settings);
            List<Captain> allowed = captains.Where(c => c.Active && String.Equals(c.TenantId, executive.TenantId, StringComparison.Ordinal)
                && (executive.CaptainPriorities.Count == 0 || executive.CaptainPriorities.Any(p => p != null && EmployeeCaptainPrioritySelector.Matches(p, c)))
                && (!limited || ExecutiveCaptainRouter.IsListedByServerSetting(settings, c))).ToList();
            return new ExecutiveCaptains
            {
                Allowed = allowed.Count,
                SupportApproval = allowed.Count(c => CaptainThreadMcpPlanner.SupportsApprovalGating(c.Runtime)),
                SupportedRuntimes = SupportedRuntimes()
            };
        }

        /// <summary>
        /// The runtimes that can hold an act for approval.
        /// </summary>
        /// <returns>Runtimes.</returns>
        public static List<AgentRuntimeEnum> SupportedRuntimes()
        {
            return Enum.GetValues<AgentRuntimeEnum>().Where(CaptainThreadMcpPlanner.SupportsApprovalGating).ToList();
        }

        /// <summary>
        /// Why a captain cannot answer in a conversation, with the runtimes that can.
        /// </summary>
        /// <param name="captain">The captain whose runtime cannot hold an act for approval.</param>
        /// <returns>The message.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the captain is null.</exception>
        public static string CannotHoldApprovalMessage(Captain captain)
        {
            ArgumentNullException.ThrowIfNull(captain);
            return captain.Name + " runs " + captain.Runtime + ", which cannot hold a tool call for approval. Choose a captain on one of these runtimes: "
                + String.Join(", ", SupportedRuntimes()) + ".";
        }
    }
}
