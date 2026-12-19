namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Which kinds of secret may be handed to a process. Thread safe.
    /// </summary>
    public static class SecretKinds
    {
        /// <summary>
        /// Whether a secret of a kind can be granted. A signing key, a webhook secret and a peer's credential are Armada's own and never leave it.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>True when it can.</returns>
        public static bool IsGrantable(SecretKindEnum kind)
        {
            return kind != SecretKindEnum.SigningKey && kind != SecretKindEnum.WebhookSecret && kind != SecretKindEnum.PeerCredential;
        }

        /// <summary>
        /// Whether a grant of a kind must name the registry the key is for, so that only a release that may publish gets it.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>True when it must.</returns>
        public static bool NeedsRegistry(SecretKindEnum kind)
        {
            return kind == SecretKindEnum.RegistryKey;
        }

        /// <summary>
        /// Refuse a secret that Armada holds for itself where a caller names one to be sent to an address: a key it signs or
        /// recognizes others with, the token or key of a record, or a secret of the settings.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="secret">Secret that was named.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database or secret is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the secret is Armada's own.</exception>
        public static async Task RequireSendableAsync(DatabaseDriver database, Secret secret, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(secret);
            string? owner = !IsGrantable(secret.Kind) ? "one that Armada itself uses"
                : secret.TenantId == Constants.DefaultTenantId && SettingsSecretSlot.All.Any(s => s.SecretName == secret.Name) ? "part of the settings"
                : await EntitySecrets.FindOwnerAsync(database, secret, token).ConfigureAwait(false);
            if (owner != null) throw new ArgumentException("The secret " + secret.Name + " is " + owner + ", so it is never sent to an address. Store a secret of its own and name that.", nameof(secret));
        }
    }
}
