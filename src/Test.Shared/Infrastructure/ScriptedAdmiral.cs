namespace Test.Shared.Infrastructure
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// An Admiral of its own for a story: its own data directory and database, scripted captains, and the client of a signed-in
    /// person. Dispose it to stop the server and drop the database.
    /// </summary>
    public sealed class ScriptedAdmiral : IDisposable
    {
        private const int _TimeoutMs = 120000;

        private readonly IsolatedTestDatabase _Database;

        /// <summary>
        /// The server.
        /// </summary>
        public InProcessArmadaServer Server { get; }

        /// <summary>
        /// Its data directory.
        /// </summary>
        public string DataDirectory { get; }

        /// <summary>
        /// The scripted captains.
        /// </summary>
        public ScriptedOrganization Organization { get; } = new ScriptedOrganization();

        /// <summary>
        /// The client of a signed-in person who may grant authority.
        /// </summary>
        public ArmadaClient Person { get; }

        /// <summary>
        /// Runtime login of the captains added from now on, or null for the login of the host.
        /// </summary>
        public string? LoginId { get; set; } = null;

        private ScriptedAdmiral(InProcessArmadaServer server, IsolatedTestDatabase database, string dataDirectory)
        {
            Server = server;
            _Database = database;
            DataDirectory = dataDirectory;
            Organization.Install(server.Server!);
            Person = new ArmadaClient(new ArmadaClientOptions(server.BaseUrl) { Token = server.Admin.Session, Elevation = server.Admin.Elevation });
        }

        /// <summary>
        /// Start an Admiral on the provider under test.
        /// </summary>
        /// <param name="label">Label for its directory and its database.</param>
        /// <param name="configure">Changes the settings before it starts, or null.</param>
        /// <param name="time">The clock of its schedules, or null for the system clock.</param>
        /// <returns>The running Admiral.</returns>
        public static async Task<ScriptedAdmiral> StartAsync(string label, Action<ArmadaSettings>? configure = null, TimeProvider? time = null)
        {
            string dataDirectory = TestTemp.NewDirectory(label);
            IsolatedTestDatabase database = await IsolatedTestDatabase.CreateAsync(label.Replace('-', '_'), dataDirectory).ConfigureAwait(false);
            try
            {
                // A busy test machine must not hold a launch back for memory.
                InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDirectory, database.Settings, s =>
                {
                    s.MinAvailableMemoryBytesForLaunch = 0;
                    configure?.Invoke(s);
                }, time).ConfigureAwait(false);
                return new ScriptedAdmiral(server, database, dataDirectory);
            }
            catch
            {
                database.Dispose();
                throw;
            }
        }

        /// <summary>
        /// Create a captain with exactly this name.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <returns>The captain.</returns>
        public async Task<Captain> AddCaptainAsync(string name)
        {
            return (await Person.Captains.CreateAsync(new Captain { Name = name, Runtime = AgentRuntimeEnum.ClaudeCode, LoginId = LoginId }).ConfigureAwait(false))!;
        }

        /// <summary>
        /// Say something in a conversation and wait for the answer a script gives.
        /// </summary>
        /// <param name="conversationId">Conversation.</param>
        /// <param name="question">What the person says.</param>
        /// <param name="answer">The last line the script says.</param>
        /// <returns>A task that ends when the answer is there.</returns>
        public async Task AskAsync(string conversationId, string question, string answer)
        {
            await Person.Conversations.SendMessageAsync(conversationId, question).ConfigureAwait(false);
            bool replied = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                ConversationMessagePage? page = await Person.Conversations.EnumerateMessagesAsync(conversationId).ConfigureAwait(false);
                return page != null && page.Messages.Any(m => m.Role == ConversationMessageRoleEnum.Assistant && (m.ContentText ?? "").Contains(answer, StringComparison.Ordinal));
            }, _TimeoutMs).ConfigureAwait(false);
            AssertTrue(replied, "no answer '" + answer + "' to '" + question + "'. Scripts: " + String.Join("; ", Organization.Errors));
        }

        /// <summary>
        /// Stop the server and drop its database.
        /// </summary>
        public void Dispose()
        {
            Person.Dispose();
            Server.Dispose();
            _Database.Dispose();
        }
    }
}
