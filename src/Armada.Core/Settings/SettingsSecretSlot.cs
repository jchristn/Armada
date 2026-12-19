namespace Armada.Core.Settings
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Runtime.CompilerServices;
    using System.Text.Json;
    using System.Text.Json.Serialization.Metadata;

    /// <summary>
    /// One secret of the settings (AG-8.3). Its value is kept in the vault and only in memory on the settings object, where
    /// the code that uses it reads it. The settings file holds the name of the vault secret. Stateless and thread safe.
    /// </summary>
    public sealed class SettingsSecretSlot
    {
        #region Public-Members

        /// <summary>
        /// Every slot.
        /// </summary>
        public static IReadOnlyList<SettingsSecretSlot> All { get; } = new List<SettingsSecretSlot>
        {
            new SettingsSecretSlot("gitHubToken", "settings.github-token", "GitHub token of the Admiral", typeof(ArmadaSettings), nameof(ArmadaSettings.GitHubToken), s => s,
                o => ((ArmadaSettings)o).GitHubToken, (o, v) => ((ArmadaSettings)o).GitHubToken = v, o => ((ArmadaSettings)o).GitHubTokenSecret, (o, v) => ((ArmadaSettings)o).GitHubTokenSecret = v),
            new SettingsSecretSlot("push.expoAccessToken", "settings.expo-access-token", "Expo access token for push notifications", typeof(PushSettings), nameof(PushSettings.ExpoAccessToken), s => s.Push,
                o => ((PushSettings)o).ExpoAccessToken, (o, v) => ((PushSettings)o).ExpoAccessToken = v, o => ((PushSettings)o).ExpoAccessTokenSecret, (o, v) => ((PushSettings)o).ExpoAccessTokenSecret = v),
            new SettingsSecretSlot("remoteControl.password", "settings.remote-control-password", "Password of the remote-access tunnel", typeof(RemoteControlSettings), nameof(RemoteControlSettings.Password), s => s.RemoteControl,
                o => ((RemoteControlSettings)o).Password, (o, v) => ((RemoteControlSettings)o).Password = v, o => ((RemoteControlSettings)o).PasswordSecret, (o, v) => ((RemoteControlSettings)o).PasswordSecret = v)
            { Default = Constants.DefaultRemoteTunnelPassword },
            new SettingsSecretSlot("remoteControl.enrollmentToken", "settings.remote-control-enrollment-token", "Enrollment token of the remote-access tunnel", typeof(RemoteControlSettings), nameof(RemoteControlSettings.EnrollmentToken), s => s.RemoteControl,
                o => ((RemoteControlSettings)o).EnrollmentToken, (o, v) => ((RemoteControlSettings)o).EnrollmentToken = v, o => ((RemoteControlSettings)o).EnrollmentTokenSecret, (o, v) => ((RemoteControlSettings)o).EnrollmentTokenSecret = v),
            new SettingsSecretSlot("blackBox.storage.s3.accessKey", "settings.black-box-s3-access-key", "S3 access key of the black box", typeof(BlackBoxS3Settings), nameof(BlackBoxS3Settings.AccessKey), s => s.BlackBox.Storage.S3,
                o => ((BlackBoxS3Settings)o).AccessKey, (o, v) => ((BlackBoxS3Settings)o).AccessKey = v, o => ((BlackBoxS3Settings)o).AccessKeySecret, (o, v) => ((BlackBoxS3Settings)o).AccessKeySecret = v),
            new SettingsSecretSlot("blackBox.storage.s3.secretKey", "settings.black-box-s3-secret-key", "S3 secret key of the black box", typeof(BlackBoxS3Settings), nameof(BlackBoxS3Settings.SecretKey), s => s.BlackBox.Storage.S3,
                o => ((BlackBoxS3Settings)o).SecretKey, (o, v) => ((BlackBoxS3Settings)o).SecretKey = v, o => ((BlackBoxS3Settings)o).SecretKeySecret, (o, v) => ((BlackBoxS3Settings)o).SecretKeySecret = v),
            new SettingsSecretSlot("blackBox.storage.azureBlob.accessKey", "settings.black-box-azure-access-key", "Azure access key of the black box", typeof(BlackBoxAzureBlobSettings), nameof(BlackBoxAzureBlobSettings.AccessKey), s => s.BlackBox.Storage.AzureBlob,
                o => ((BlackBoxAzureBlobSettings)o).AccessKey, (o, v) => ((BlackBoxAzureBlobSettings)o).AccessKey = v, o => ((BlackBoxAzureBlobSettings)o).AccessKeySecret, (o, v) => ((BlackBoxAzureBlobSettings)o).AccessKeySecret = v),
            new SettingsSecretSlot("blackBox.storage.azureBlob.connectionString", "settings.black-box-azure-connection-string", "Azure connection string of the black box", typeof(BlackBoxAzureBlobSettings), nameof(BlackBoxAzureBlobSettings.ConnectionString), s => s.BlackBox.Storage.AzureBlob,
                o => ((BlackBoxAzureBlobSettings)o).ConnectionString, (o, v) => ((BlackBoxAzureBlobSettings)o).ConnectionString = v, o => ((BlackBoxAzureBlobSettings)o).ConnectionStringSecret, (o, v) => ((BlackBoxAzureBlobSettings)o).ConnectionStringSecret = v),
            new SettingsSecretSlot("blackBox.storage.cifs.password", "settings.black-box-cifs-password", "CIFS password of the black box", typeof(BlackBoxCifsSettings), nameof(BlackBoxCifsSettings.Password), s => s.BlackBox.Storage.Cifs,
                o => ((BlackBoxCifsSettings)o).Password, (o, v) => ((BlackBoxCifsSettings)o).Password = v, o => ((BlackBoxCifsSettings)o).PasswordSecret, (o, v) => ((BlackBoxCifsSettings)o).PasswordSecret = v)
        }.AsReadOnly();

        /// <summary>
        /// The 1.x key in the settings file that held the value in the clear.
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// The key that names the vault secret in its place.
        /// </summary>
        public string ReferencePath
        {
            get { return Path + "Secret"; }
        }

        /// <summary>
        /// The name Armada gives the secret in the default tenant's vault.
        /// </summary>
        public string SecretName { get; }

        /// <summary>
        /// What the secret is for.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// A value everyone knows, which is no secret and is never stored, or null.
        /// </summary>
        public string? Default { get; private init; } = null;

        #endregion

        #region Private-Members

        private readonly Type _OwnerType;
        private readonly string _Property;
        private readonly Func<ArmadaSettings, object> _Owner;
        private readonly Func<object, string?> _Get;
        private readonly Action<object, string?> _Set;
        private readonly Func<object, string?> _GetReference;
        private readonly Action<object, string?> _SetReference;
        private readonly ConditionalWeakTable<object, SettingsSecretCopy> _Copies = new ConditionalWeakTable<object, SettingsSecretCopy>();

        #endregion

        #region Constructors-and-Factories

        private SettingsSecretSlot(string path, string secretName, string description, Type ownerType, string property, Func<ArmadaSettings, object> owner,
            Func<object, string?> get, Action<object, string?> set, Func<object, string?> getReference, Action<object, string?> setReference)
        {
            Path = path;
            SecretName = secretName;
            Description = description;
            _OwnerType = ownerType;
            _Property = property;
            _Owner = owner;
            _Get = get;
            _Set = set;
            _GetReference = getReference;
            _SetReference = setReference;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The value in memory, or null when there is none or it is the well-known default.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <returns>The value.</returns>
        /// <exception cref="ArgumentNullException">The settings are missing.</exception>
        public string? ReadValue(ArmadaSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            return Own(_Get(_Owner(settings)));
        }

        /// <summary>
        /// Put a value in memory.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <param name="value">Value, or null for none.</param>
        /// <exception cref="ArgumentNullException">The settings are missing.</exception>
        public void WriteValue(ArmadaSettings settings, string? value)
        {
            ArgumentNullException.ThrowIfNull(settings);
            _Set(_Owner(settings), value);
        }

        /// <summary>
        /// The name or id of the vault secret the settings point to, or null.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <returns>The reference.</returns>
        /// <exception cref="ArgumentNullException">The settings are missing.</exception>
        public string? ReadReference(ArmadaSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            string? reference = _GetReference(_Owner(settings));
            return String.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
        }

        /// <summary>
        /// Point the settings to a vault secret.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <param name="reference">Name or id, or null for none.</param>
        /// <exception cref="ArgumentNullException">The settings are missing.</exception>
        public void WriteReference(ArmadaSettings settings, string? reference)
        {
            ArgumentNullException.ThrowIfNull(settings);
            _SetReference(_Owner(settings), reference);
        }

        /// <summary>
        /// Carry what is known about the stored settings group into one a client sent: the references it left out, because a
        /// client that does not know them must not lose them by saving another field, and what the vault holds.
        /// </summary>
        /// <param name="incoming">The group a client sent.</param>
        /// <param name="current">The group that is stored.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        public static void KeepReferences(object incoming, object current)
        {
            ArgumentNullException.ThrowIfNull(incoming);
            ArgumentNullException.ThrowIfNull(current);
            if (ReferenceEquals(incoming, current)) return;
            foreach (SettingsSecretSlot slot in All.Where(slot => slot._OwnerType.IsInstanceOfType(incoming) && slot._OwnerType.IsInstanceOfType(current)))
            {
                if (String.IsNullOrWhiteSpace(slot._GetReference(incoming))) slot._SetReference(incoming, slot._GetReference(current));
                if (slot._Copies.TryGetValue(current, out SettingsSecretCopy? copy)) slot._Copies.AddOrUpdate(incoming, copy);
            }
        }

        /// <summary>
        /// Carry everything <see cref="KeepReferences"/> carries from one settings object into a copy of it.
        /// </summary>
        /// <param name="copy">The copy.</param>
        /// <param name="settings">The settings it was made from.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        public static void KeepAllReferences(ArmadaSettings copy, ArmadaSettings settings)
        {
            ArgumentNullException.ThrowIfNull(copy);
            ArgumentNullException.ThrowIfNull(settings);
            foreach (SettingsSecretSlot slot in All) KeepReferences(slot._Owner(copy), slot._Owner(settings));
        }

        /// <summary>
        /// The secrets a settings file holds in the clear.
        /// </summary>
        /// <param name="json">Text of the settings file.</param>
        /// <returns>Their slots; none for text that is not a settings file.</returns>
        /// <exception cref="ArgumentNullException">The text is missing.</exception>
        public static List<SettingsSecretSlot> FindClear(string json)
        {
            ArgumentNullException.ThrowIfNull(json);
            try
            {
                ArmadaSettings settings = ArmadaSettings.Parse(json);
                return All.Where(slot => slot.ReadValue(settings) != null).ToList();
            }
            catch (Exception ex) when (ex is JsonException || ex is ArgumentException || ex is InvalidOperationException)
            {
                return new List<SettingsSecretSlot>();
            }
        }

        /// <summary>
        /// Leaves values out of the settings file. A value that has not reached the vault yet is written, so that saving the
        /// file never loses one. For <see cref="DefaultJsonTypeInfoResolver.Modifiers"/>.
        /// </summary>
        /// <param name="type">The type being described.</param>
        /// <exception cref="ArgumentNullException">The type is missing.</exception>
        public static void LeaveValuesOut(JsonTypeInfo type)
        {
            ArgumentNullException.ThrowIfNull(type);
            foreach (SettingsSecretSlot slot in All.Where(slot => slot._OwnerType == type.Type))
            {
                foreach (JsonPropertyInfo property in type.Properties.Where(p => String.Equals(p.Name, slot._Property, StringComparison.OrdinalIgnoreCase)))
                    property.ShouldSerialize = (owner, value) => slot.IsUnsaved(owner, value as string);
            }
        }

        #endregion

        #region Private-Methods

        /// <summary>
        /// What the vault is known to hold for this slot of these settings, or null.
        /// </summary>
        internal SettingsSecretCopy? ReadCopy(ArmadaSettings settings)
        {
            return _Copies.TryGetValue(_Owner(settings), out SettingsSecretCopy? copy) ? copy : null;
        }

        /// <summary>
        /// Remember what the vault holds, or forget it.
        /// </summary>
        internal void WriteCopy(ArmadaSettings settings, SettingsSecretCopy? copy)
        {
            if (copy == null) _Copies.Remove(_Owner(settings));
            else _Copies.AddOrUpdate(_Owner(settings), copy);
        }

        private bool IsUnsaved(object owner, string? value)
        {
            string? own = Own(value);
            return own != null && !(_Copies.TryGetValue(owner, out SettingsSecretCopy? copy) && String.Equals(copy.Value, own, StringComparison.Ordinal));
        }

        private string? Own(string? value)
        {
            return String.IsNullOrWhiteSpace(value) || String.Equals(value, Default, StringComparison.Ordinal) ? null : value;
        }

        #endregion
    }
}
