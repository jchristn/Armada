namespace Armada.Core.Services.Containment
{
    using System;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// Decides the containment level from facts (AG-2.10). The weakest fact decides, because one captain under the Admiral's
    /// account can read what every other run relies on.
    /// </summary>
    public static class ContainmentRules
    {
        /// <summary>
        /// Decide the level.
        /// </summary>
        /// <param name="facts">Facts.</param>
        /// <returns>The level, the fact that decided it and what it protects.</returns>
        /// <exception cref="ArgumentNullException">Thrown when facts is null.</exception>
        public static ContainmentStatement Decide(ContainmentFacts facts)
        {
            ArgumentNullException.ThrowIfNull(facts);
            if (!facts.HarborRequired) return Shared(new ServerMessage(ServerMessages.ContainmentHarborNotRequired));
            if (facts.CaptainInAdmiral != null) return Shared(new ServerMessage(ServerMessages.ContainmentCaptainInAdmiral, "captain", facts.CaptainInAdmiral));
            if (facts.VesselOnAdmiral != null) return Shared(new ServerMessage(ServerMessages.ContainmentVesselOnAdmiral, "vessel", facts.VesselOnAdmiral));

            ContainmentHarbor? same = facts.Harbors.FirstOrDefault(h => IsSameComputer(facts, h) && String.Equals(h.Host!.Account, facts.Admiral.Account, AccountComparison));
            if (same != null) return Shared(new ServerMessage(ServerMessages.ContainmentSameAccount, "harbor", same.Name));
            ContainmentHarbor? privileged = facts.Harbors.FirstOrDefault(h => IsSameComputer(facts, h) && h.Host!.Privileged);
            if (privileged != null) return Shared(new ServerMessage(ServerMessages.ContainmentPrivilegedHarbor, "harbor", privileged.Name));
            bool shares = facts.Harbors.Any(h => IsSameComputer(facts, h));
            if (shares && facts.OpenPaths.Count > 0) return Shared(new ServerMessage(ServerMessages.ContainmentDataReadable));

            if (facts.Harbors.Count == 0) return Unknown(new ServerMessage(ServerMessages.ContainmentNoHarbor));
            ContainmentHarbor? silent = facts.Harbors.FirstOrDefault(h => h.Host == null || h.Host.MachineId.Length == 0 || h.Host.Account.Length == 0);
            if (silent != null) return Unknown(new ServerMessage(ServerMessages.ContainmentHarborSilent, "harbor", silent.Name));
            ContainmentHarbor? container = facts.Hosted ? null : facts.Harbors.FirstOrDefault(h => h.Host!.InContainer || facts.Admiral.InContainer);
            if (container != null) return Unknown(new ServerMessage(ServerMessages.ContainmentContainer, "harbor", container.Name));
            if (shares && !facts.DataChecked) return Unknown(new ServerMessage(ServerMessages.ContainmentDataUnchecked));

            return State(ContainmentLevelEnum.SeparateAccount, ServerMessages.ContainmentSeparateProtects, new ServerMessage(ServerMessages.ContainmentSeparate));
        }

        /// <summary>
        /// The statement about a secret that only its own runs can reach.
        /// </summary>
        /// <param name="harbor">Name of the publishing Harbor.</param>
        /// <returns>The statement.</returns>
        internal static ContainmentStatement SeparateHost(string harbor)
        {
            return State(ContainmentLevelEnum.SeparateHost, ServerMessages.ContainmentHostProtects, new ServerMessage(ServerMessages.ContainmentSeparateHost, "harbor", harbor));
        }

        /// <summary>
        /// Whether a connected Harbor said that it runs on another computer than the Admiral. One that says nothing counts as no.
        /// </summary>
        /// <param name="facts">Facts.</param>
        /// <param name="harborId">Harbor.</param>
        /// <returns>True when it does.</returns>
        internal static bool IsOnAnotherComputer(ContainmentFacts facts, string harborId)
        {
            ContainmentHarbor? harbor = facts.Harbors.FirstOrDefault(h => h.Id == harborId);
            return harbor?.Host != null && harbor.Host.MachineId.Length > 0 && !harbor.Host.InContainer && !facts.Admiral.InContainer && !IsSameComputer(facts, harbor);
        }

        private static StringComparison AccountComparison => OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        // A container has a computer id of its own, so equal ids there say nothing, and different ones do not either.
        private static bool IsSameComputer(ContainmentFacts facts, ContainmentHarbor harbor)
        {
            return harbor.Host != null && harbor.Host.MachineId.Length > 0 && !harbor.Host.InContainer && !facts.Admiral.InContainer
                && String.Equals(harbor.Host.MachineId, facts.Admiral.MachineId, StringComparison.Ordinal);
        }

        private static ContainmentStatement Shared(ServerMessage reason)
        {
            return State(ContainmentLevelEnum.SharedAccount, ServerMessages.ContainmentSharedProtects, reason);
        }

        private static ContainmentStatement Unknown(ServerMessage reason)
        {
            return State(ContainmentLevelEnum.Unknown, ServerMessages.ContainmentUnknownProtects, reason);
        }

        private static ContainmentStatement State(ContainmentLevelEnum level, string protects, ServerMessage reason)
        {
            return new ContainmentStatement { Level = level, Protects = protects, ProtectsKey = protects, Reason = reason.Text, ReasonKey = reason.Key, ReasonParams = reason.CopyParams() };
        }
    }
}
