namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using Armada.Core.BlackBox;
    using Armada.Core.Settings;

    /// <summary>
    /// What a settings update asks for, as the authority rules judge it. Clients send the whole settings object back, so a
    /// group that says what is stored already is no act of its own: saving the maximum number of captains changes neither
    /// the sign-in settings nor the command permissions. Every group that a row of PersonOnlyActs reads is judged here, each
    /// by whether it changes what is stored: the command permissions, the sign-in settings, the detection rates of reviewers,
    /// the vessel the Admiral rebuilds itself from, the prices that cost budgets measure, where the black box keeps and sends
    /// the records of every tenant, and which host variables and key files reach a captain that runs under a login.
    /// </summary>
    public static class SettingsActBody
    {
        /// <summary>
        /// Template of the route.
        /// </summary>
        public const string Route = "/api/v1/settings";

        /// <summary>
        /// The body without the person-only groups that change nothing.
        /// </summary>
        /// <param name="body">Request body.</param>
        /// <param name="settings">Stored settings.</param>
        /// <param name="redacted">The mark that a read shows in place of a secret. Sent back, it keeps the secret.</param>
        /// <param name="options">JSON options of the API.</param>
        /// <returns>The body to judge. A body that cannot be read comes back as it is.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the settings or the options are null.</exception>
        public static string? WithoutUnchanged(string? body, ArmadaSettings settings, string redacted, JsonSerializerOptions options)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (String.IsNullOrWhiteSpace(body)) return body;
            try
            {
                SettingsUpdateRequest? sent = JsonSerializer.Deserialize<SettingsUpdateRequest>(body, options);
                if (sent == null) return body;
                if (sent.RemoteControl != null)
                {
                    SettingsSecretSlot.KeepReferences(sent.RemoteControl, settings.RemoteControl);
                    if (sent.RemoteControl.EnrollmentToken == redacted) sent.RemoteControl.EnrollmentToken = settings.RemoteControl.EnrollmentToken;
                    if (sent.RemoteControl.Password == redacted) sent.RemoteControl.Password = settings.RemoteControl.Password;
                }

                JsonObject judged = new JsonObject();
                if (sent.Permissions != null && !Same(sent.Permissions, settings.Permissions)) judged[nameof(sent.Permissions)] = new JsonObject();
                if (sent.RemoteControl != null && !Same(sent.RemoteControl, settings.RemoteControl)) judged[nameof(sent.RemoteControl)] = new JsonObject();
                if (sent.Verification != null && !Same(sent.Verification, settings.Verification)) judged[nameof(sent.Verification)] = new JsonObject();
                if (sent.SelfVesselId != null && !String.Equals(Blank(sent.SelfVesselId), Blank(settings.SelfVesselId), StringComparison.Ordinal))
                    judged[nameof(sent.SelfVesselId)] = sent.SelfVesselId;
                if (sent.Weathertop != null && (sent.Weathertop.Enabled != settings.Weathertop.Enabled || !String.Equals(sent.Weathertop.BaseUrl, settings.Weathertop.BaseUrl, StringComparison.Ordinal)))
                    judged[nameof(sent.Weathertop)] = new JsonObject();
                if (sent.BlackBox != null && ChangesDestination(sent.BlackBox, settings.BlackBox, redacted)) judged[nameof(sent.BlackBox)] = new JsonObject();
                if (sent.RuntimeLogins != null && ChangesCredentials(body, settings.RuntimeLogins, options)) judged[nameof(sent.RuntimeLogins)] = new JsonObject();
                return judged.ToJsonString();
            }
            catch (Exception ex) when (ex is JsonException || ex is ArgumentException || ex is InvalidOperationException)
            {
                return body;
            }
        }

        private static bool ChangesDestination(BlackBoxSettings sent, BlackBoxSettings stored, string redacted)
        {
            // A read shows the storage secrets masked; sent back, a masked value keeps the stored one.
            BlackBoxSettingsSecrets.KeepMasked(sent, stored, redacted);
            return !Same(sent.Storage, stored.Storage) || !String.Equals(sent.SummaryEndpointId, stored.SummaryEndpointId, StringComparison.Ordinal);
        }

        private static bool ChangesCredentials(string body, RuntimeLoginSettings stored, JsonSerializerOptions options)
        {
            // The group is a patch: members left out keep their values.
            RuntimeLoginSettingsPatch? patch = JsonSerializer.Deserialize<RuntimeLoginSettingsPatchRequest>(body, options)?.RuntimeLogins;
            if (patch == null) return false;
            RuntimeLoginSettings merged = patch.ApplyTo(stored);
            return !String.Equals(merged.ManagedRoot, stored.ManagedRoot, StringComparison.Ordinal) || !Same(merged.Launch, stored.Launch);
        }

        private static string? Blank(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static bool Same<T>(T sent, T stored)
        {
            return String.Equals(JsonSerializer.Serialize(sent), JsonSerializer.Serialize(stored), StringComparison.Ordinal);
        }
    }
}
