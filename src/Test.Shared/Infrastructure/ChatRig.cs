namespace Test.Shared.Infrastructure
{
    using System;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Chat;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// The services of chat over one test database and a clock the test sets, with the scripted connector.
    /// </summary>
    public sealed class ChatRig : IAsyncDisposable
    {
        /// <summary>Organization.</summary>
        public AuthorityFixture Fx { get; }

        /// <summary>Database.</summary>
        public DatabaseDriver Db => Fx.Db;

        /// <summary>Clock.</summary>
        public SettableTimeProvider Time { get; } = new SettableTimeProvider();

        /// <summary>Vault.</summary>
        public ISecretStore Vault { get; }

        /// <summary>Freezes.</summary>
        public StubFreezeGate Freezes { get; } = new StubFreezeGate();

        /// <summary>Connections.</summary>
        public ChatConnectionService Connections { get; }

        /// <summary>Links.</summary>
        public ChatLinkService Links { get; }

        /// <summary>People.</summary>
        public ChatPeopleService People { get; }

        /// <summary>Posts.</summary>
        public ChatOutbox Outbox { get; }

        /// <summary>Events.</summary>
        public ChatIntake Intake { get; }

        /// <summary>The service.</summary>
        public ScriptedChatConnector Service { get; } = new ScriptedChatConnector();

        /// <summary>Logging.</summary>
        public LoggingModule Logging { get; } = LocalLogging.Create(true);

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="fx">Organization.</param>
        public ChatRig(AuthorityFixture fx)
        {
            Fx = fx;
            Logging.Settings.EnableConsole = false;
            Vault = RemoteVault.Store(fx.Db);
            Connections = new ChatConnectionService(fx.Db, Vault);
            Links = new ChatLinkService(fx.Db);
            People = new ChatPeopleService(fx.Db, Time);
            Outbox = new ChatOutbox(fx.Db, Time, Logging) { Freezes = Freezes };
            Intake = new ChatIntake(fx.Db, People, Outbox, Time, Logging) { Freezes = Freezes };
        }

        /// <summary>
        /// A host over the same database, as another Admiral would be.
        /// </summary>
        /// <param name="service">Its chat service, or null for the rig's.</param>
        /// <returns>The host.</returns>
        public ChatHost Host(IChatConnectorFactory? service = null)
        {
            return new ChatHost(Db, Connections, service ?? Service, Intake, Outbox, Time, Logging);
        }

        /// <summary>
        /// Add a Slack connection.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <returns>The connection.</returns>
        public Task<ChatConnection> SlackAsync(string name = "workspace")
        {
            return Connections.CreateAsync(Fx.Admin, new ChatConnectionRequest { Name = name, Provider = ChatProviderEnum.Slack, BotToken = "xoxb-scripted-" + name, AppToken = "xapp-scripted-" + name });
        }

        /// <summary>
        /// Add a Microsoft Teams connection.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <returns>The connection.</returns>
        public Task<ChatConnection> TeamsAsync(string name = "teams")
        {
            return Connections.CreateAsync(Fx.Admin, new ChatConnectionRequest { Name = name, Provider = ChatProviderEnum.Teams, WorkspaceId = FakeTeams.Tenant, AppId = FakeTeams.App, ClientSecret = FakeTeams.Secret });
        }

        /// <summary>
        /// Give the VP an office and link it.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="channelId">Channel.</param>
        /// <param name="change">Changes the request, or null.</param>
        /// <returns>The link.</returns>
        public async Task<ChatLink> OfficeAsync(ChatConnection connection, string channelId = "C1", Action<ChatLinkRequest>? change = null)
        {
            if (!Fx.Vp.HasOffice)
            {
                Fx.Vp.HasOffice = true;
                await Db.Employees.UpdateAsync(Fx.Vp, null, null).ConfigureAwait(false);
            }

            ChatLinkRequest request = new ChatLinkRequest { ConnectionId = connection.Id, ChannelId = channelId, Kind = ChatLinkKindEnum.Office, Employee = Fx.Vp.Id };
            change?.Invoke(request);
            return await Links.CreateAsync(Fx.Admin, request).ConfigureAwait(false);
        }

        /// <summary>
        /// Link a chat account to a person with a one-time code.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="person">Person, signed in.</param>
        /// <param name="accountId">Account.</param>
        /// <returns>What the app answered.</returns>
        public async Task<string> LinkPersonAsync(ChatConnection connection, AuthContext person, string accountId)
        {
            ChatLinkCodeResult code = await People.CreateCodeAsync(AuthorityFixture.AsPerson(person), connection.Id).ConfigureAwait(false);
            return await People.ClaimAsync(connection, accountId, null, code.Code).ConfigureAwait(false);
        }

        /// <summary>
        /// A message in a channel that mentions the app.
        /// </summary>
        /// <param name="id">Message id.</param>
        /// <param name="text">Text.</param>
        /// <param name="account">Account.</param>
        /// <param name="channel">Channel.</param>
        /// <param name="thread">Thread, or null.</param>
        /// <returns>The event.</returns>
        public static ChatIncoming Says(string id, string text, string account = "U1", string channel = "C1", string? thread = null)
        {
            return new ChatIncoming { MessageId = id, Text = text, AccountId = account, ChannelId = channel, ThreadId = thread, Mentioned = true };
        }

        /// <summary>
        /// The texts of the posts of a connection, oldest first.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="state">State.</param>
        /// <returns>Texts joined with a bar.</returns>
        public async Task<string> PostsAsync(ChatConnection connection, ChatPostStateEnum state = ChatPostStateEnum.Waiting)
        {
            return String.Join("|", (await Db.ChatPosts.EnumerateByStateAsync(connection.Id, state, 100).ConfigureAwait(false)).Select(p => p.Text));
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            Fx.Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
