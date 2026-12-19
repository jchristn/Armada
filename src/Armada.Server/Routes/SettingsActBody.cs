namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using Armada.Core.Settings;

    /// <summary>
    /// What a settings update asks for, as the authority rules judge it. Clients send the whole settings object back, so a
    /// group that says what is stored already is no act of its own: saving the maximum number of captains changes neither
    /// the sign-in settings nor the command permissions.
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
                if (sent == null || (sent.Permissions == null && sent.RemoteControl == null)) return body;
                if (sent.RemoteControl != null)
                {
                    SettingsSecretSlot.KeepReferences(sent.RemoteControl, settings.RemoteControl);
                    if (sent.RemoteControl.EnrollmentToken == redacted) sent.RemoteControl.EnrollmentToken = settings.RemoteControl.EnrollmentToken;
                    if (sent.RemoteControl.Password == redacted) sent.RemoteControl.Password = settings.RemoteControl.Password;
                }

                JsonObject judged = new JsonObject();
                if (sent.Permissions != null && !Same(sent.Permissions, settings.Permissions)) judged[nameof(sent.Permissions)] = new JsonObject();
                if (sent.RemoteControl != null && !Same(sent.RemoteControl, settings.RemoteControl)) judged[nameof(sent.RemoteControl)] = new JsonObject();
                return judged.ToJsonString();
            }
            catch (Exception ex) when (ex is JsonException || ex is ArgumentException)
            {
                return body;
            }
        }

        private static bool Same<T>(T sent, T stored)
        {
            return String.Equals(JsonSerializer.Serialize(sent), JsonSerializer.Serialize(stored), StringComparison.Ordinal);
        }
    }
}
