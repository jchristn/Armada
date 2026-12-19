namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Compression;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Chat.Slack;

    /// <summary>
    /// Writes the manifest of Armada's app for Slack and for Teams (AG-16.16). It names no secret.
    /// </summary>
    public static class ChatManifests
    {
        /// <summary>
        /// Name of the app when none is given.
        /// </summary>
        public const string DefaultName = "Armada";

        /// <summary>
        /// Longest name. Teams allows 30 characters, and Slack 35.
        /// </summary>
        public const int MaxNameLength = 30;

        private const string _About = "Talk to your executives and follow what your employees do.";
        private const string _Site = "https://github.com/jchristn/Armada";
        private static readonly JsonSerializerOptions _Indented = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        /// <summary>
        /// The manifest for Slack. Slack reaches nothing at Armada, so it names no address.
        /// </summary>
        /// <param name="name">Name of the app, or null.</param>
        /// <returns>The manifest.</returns>
        /// <exception cref="ArgumentException">Thrown when the name is too long.</exception>
        public static ChatAppManifest Slack(string? name)
        {
            string app = NameOf(name);
            string content = JsonSerializer.Serialize(new
            {
                display_information = new { name = app, description = _About },
                features = new
                {
                    app_home = new { home_tab_enabled = false, messages_tab_enabled = true, messages_tab_read_only_enabled = false },
                    bot_user = new { display_name = app, always_online = true }
                },
                oauth_config = new { scopes = new { bot = SlackPermissions.All.Select(p => p.Permission).ToArray() } },
                settings = new
                {
                    event_subscriptions = new { bot_events = new[] { "app_mention", "message.channels", "message.groups", "message.im" } },
                    interactivity = new { is_enabled = true },
                    org_deploy_enabled = false,
                    socket_mode_enabled = true,
                    token_rotation_enabled = false
                }
            }, _Indented);
            string compact = JsonSerializer.Serialize(JsonSerializer.Deserialize<object>(content));
            return new ChatAppManifest { Provider = ChatProviderEnum.Slack, Content = content, CreateUrl = "https://api.slack.com/apps?new_app=1&manifest_json=" + Uri.EscapeDataString(compact) };
        }

        /// <summary>
        /// The manifest for Teams, with the package that Teams takes.
        /// </summary>
        /// <param name="name">Name of the app, or null.</param>
        /// <param name="appId">Application (client) id of the app registration.</param>
        /// <param name="address">Public address of the Admiral, or null.</param>
        /// <param name="connection">The connection, or null before there is one.</param>
        /// <returns>The manifest.</returns>
        /// <exception cref="ArgumentException">Thrown when the name is too long, the app id is missing or the address is none.</exception>
        public static ChatAppManifest Teams(string? name, string? appId, string? address, ChatConnection? connection)
        {
            string app = NameOf(name);
            string id = (connection?.AppId ?? appId ?? String.Empty).Trim();
            if (!Guid.TryParseExact(id, "D", out Guid _)) throw new ArgumentException("The manifest for Teams needs appId, the application (client) id of the app registration, or connectionId, a connection that has it.", nameof(appId));
            Uri? home = null;
            if (!String.IsNullOrWhiteSpace(address) && (!Uri.TryCreate(address.Trim(), UriKind.Absolute, out home) || (home.Scheme != "https" && home.Scheme != "http")))
                throw new ArgumentException("address is the public address of this Admiral, for example https://armada.example.com.", nameof(address));
            bool https = connection?.Delivery != ChatDeliveryEnum.Socket;
            bool open = home != null && home.Scheme == "https" && !home.IsLoopback;
            string content = JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["$schema"] = "https://developer.microsoft.com/json-schemas/teams/v1.19/MicrosoftTeams.schema.json",
                ["manifestVersion"] = "1.19",
                ["version"] = "1.0.0",
                ["id"] = id,
                ["developer"] = new { name = app, websiteUrl = _Site, privacyUrl = _Site, termsOfUseUrl = _Site },
                ["name"] = new { @short = app, full = app },
                ["description"] = new { @short = _About, full = _About + " Write to the app in a channel or directly; what you write goes to the Armada of your organization." },
                ["icons"] = new { color = "color.png", outline = "outline.png" },
                ["accentColor"] = "#1F2937",
                ["bots"] = new[] { new { botId = id, scopes = new[] { "personal", "team", "groupChat" }, supportsFiles = false, isNotificationOnly = false } },
                ["permissions"] = new[] { "identity", "messageTeamMembers" },
                ["validDomains"] = Array.Empty<string>(),
                ["webApplicationInfo"] = new { id = id, resource = "https://RscBasedStoreApp" },
                ["authorization"] = new { permissions = new { resourceSpecific = new[] { new { name = "ChannelMessage.Read.Group", type = "Application" }, new { name = "ChatMessage.Read.Chat", type = "Application" } } } }
            }, _Indented);
            return new ChatAppManifest
            {
                Provider = ChatProviderEnum.Teams, Content = content, CreateUrl = "https://dev.teams.microsoft.com/apps", Package = Convert.ToBase64String(Zip(content)), PackageFileName = "armada-teams.zip",
                MessagingEndpoint = https && open && connection?.InboundPath != null ? home!.AbsoluteUri.TrimEnd('/') + connection.InboundPath : null,
                Note = !https ? "Choose Socket mode for the bot in the Teams Developer Portal. Microsoft calls no address then."
                    : home == null ? "Microsoft has to reach this Admiral over https, and its public address is not known. Give it here, or set a2a.publicBaseUrl."
                    : !open ? "Microsoft calls only a public https address, and " + home.AbsoluteUri.TrimEnd('/') + " is none."
                    : connection == null ? "Create the connection first: its id is part of the messaging endpoint." : null
            };
        }

        private static string NameOf(string? name)
        {
            string app = String.IsNullOrWhiteSpace(name) ? DefaultName : name.Trim();
            if (app.Length > MaxNameLength) throw new ArgumentException("The name of the app has at most " + MaxNameLength + " characters.", nameof(name));
            return app;
        }

        private static byte[] Zip(string manifest)
        {
            using MemoryStream stream = new MemoryStream();
            using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                Add(zip, "manifest.json", Encoding.UTF8.GetBytes(manifest));
                Add(zip, "color.png", Icon("color.png"));
                Add(zip, "outline.png", Icon("outline.png"));
            }

            return stream.ToArray();
        }

        private static void Add(ZipArchive zip, string name, byte[] content)
        {
            ZipArchiveEntry entry = zip.CreateEntry(name);
            // The same manifest gives the same package.
            entry.LastWriteTime = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
            using Stream target = entry.Open();
            target.Write(content, 0, content.Length);
        }

        private static byte[] Icon(string name)
        {
            using Stream source = typeof(ChatManifests).Assembly.GetManifestResourceStream("Armada.Core.Chat." + name) ?? throw new InvalidOperationException("The icon " + name + " is not in the build.");
            using MemoryStream copy = new MemoryStream();
            source.CopyTo(copy);
            return copy.ToArray();
        }
    }
}
