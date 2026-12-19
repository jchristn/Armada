namespace Armada.Core.Services.Secrets
{
    using Armada.Core.Enums;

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
    }
}
