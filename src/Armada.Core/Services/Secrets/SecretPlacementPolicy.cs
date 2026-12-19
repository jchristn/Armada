namespace Armada.Core.Services.Secrets
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Where a secret may live (AG-8.1, AG-8.22). On a hosted Admiral a value that a run is handed lives only on the tenant's own
    /// Harbor. Anywhere, a reference that makes the Admiral's own host read a file or run a program is a global admin's act,
    /// because that host serves every tenant. Stateless and thread safe.
    /// </summary>
    public static class SecretPlacementPolicy
    {
        /// <summary>
        /// Whether a kind of secret is for a process and not for the Admiral itself.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>True for a registry key, a file and a key pair.</returns>
        public static bool IsHandedToRuns(SecretKindEnum kind)
        {
            return kind == SecretKindEnum.RegistryKey || kind == SecretKindEnum.File || kind == SecretKindEnum.KeyPair;
        }

        /// <summary>
        /// Whether a secret may be delivered to a process. On a hosted Admiral only one whose value is on the tenant's Harbor is.
        /// </summary>
        /// <param name="secret">Secret.</param>
        /// <param name="hosted">Whether this Admiral is hosted.</param>
        /// <returns>True when it may.</returns>
        /// <exception cref="ArgumentNullException">The secret is missing.</exception>
        public static bool MayDeliver(Secret secret, bool hosted)
        {
            ArgumentNullException.ThrowIfNull(secret);
            return !hosted || secret.HarborId != null;
        }

        /// <summary>
        /// Why a secret may not be created where it says it lives, or null when it may.
        /// </summary>
        /// <param name="secret">The secret as asked for.</param>
        /// <param name="hosted">Whether this Admiral is hosted.</param>
        /// <param name="callerIsAdmin">Whether a global admin asks.</param>
        /// <returns>A sentence for the person, or null.</returns>
        /// <exception cref="ArgumentNullException">The secret is missing.</exception>
        public static string? Refuse(Secret secret, bool hosted, bool callerIsAdmin)
        {
            ArgumentNullException.ThrowIfNull(secret);
            if (secret.HarborId != null) return null;
            if (hosted && IsHandedToRuns(secret.Kind))
                return "This Admiral is hosted, so it does not keep a " + secret.Kind + " that runs are handed. Set HarborId to the Harbor it is for, and enter the value on that computer.";
            if (SecretReference.SourceOf(secret.Provider) == SecretSourceEnum.Stored) return null;
            if (hosted) return "This Admiral is hosted, so " + secret.Provider + " is not read on its own host. Set HarborId to the Harbor that reads it.";
            return callerIsAdmin ? null : "Only a global admin can make the Admiral's own host read " + secret.Provider + ". Set HarborId to the Harbor that reads it.";
        }
    }
}
