namespace Armada.Core.Services.Releases
{
    using System;
    using System.Globalization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// What a person is told about the key of a registry (AG-8.9).
    /// </summary>
    public static class RegistryKeyMessages
    {
        /// <summary>
        /// Whether the key needs an answer now: it is in its last three days, expired, or a registry refused it.
        /// </summary>
        /// <param name="key">Key.</param>
        /// <returns>True when it does.</returns>
        public static bool NeedsPush(RegistryKeyStatus? key)
        {
            return key != null && (key.State == RegistryKeyStateEnum.Suspect || key.Window == RegistryKeyWindowEnum.Decision || key.Window == RegistryKeyWindowEnum.Expired);
        }

        /// <summary>
        /// The title.
        /// </summary>
        /// <param name="key">Key.</param>
        /// <returns>The message.</returns>
        public static ServerMessage Title(RegistryKeyStatus key)
        {
            ArgumentNullException.ThrowIfNull(key);
            string name = key.SecretName ?? key.SecretId;
            if (key.State == RegistryKeyStateEnum.Suspect) return new ServerMessage(ServerMessages.InboxKeyRefused, "key", name);
            if (key.ChatConnectionId != null)
                return new ServerMessage(key.Window == RegistryKeyWindowEnum.Expired ? ServerMessages.InboxChatSecretExpired : ServerMessages.InboxChatSecretExpires, "name", name, "date", key.ExpiresUtc?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "");
            return new ServerMessage(key.Window == RegistryKeyWindowEnum.Expired ? ServerMessages.InboxKeyExpired : ServerMessages.InboxKeyExpires, "key", name, "date",
                key.ExpiresUtc?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "");
        }

        /// <summary>
        /// What to do about it.
        /// </summary>
        /// <param name="key">Key.</param>
        /// <returns>The message.</returns>
        public static ServerMessage Detail(RegistryKeyStatus key)
        {
            ArgumentNullException.ThrowIfNull(key);
            if (key.ChatConnectionId != null) return new ServerMessage(ServerMessages.InboxChatSecretDetail);
            return key.BlockedReleaseIds.Count == 0 ? new ServerMessage(ServerMessages.InboxKeyDetail)
                : new ServerMessage(ServerMessages.InboxKeyBlockedDetail, "count", key.BlockedReleaseIds.Count.ToString(CultureInfo.InvariantCulture));
        }
    }
}
