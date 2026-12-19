namespace Test.Shared.Suites.A2A
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Server.A2A;
    using Test.Shared.Infrastructure;
    using Voltaic.A2A;
    using Voltaic.Core;

    /// <summary>
    /// One Admiral for the A2A suites: a scripted captain behind the built-in executive, the executive exposed to its tenant,
    /// a person who is not an approver, and loopback push notifications allowed. Runs on the provider the run names.
    /// </summary>
    internal sealed class A2AWorld : IDisposable
    {
        internal const int TimeoutMs = 60000;

        private TestDatabase? _SharedDatabase = null;
        private string? _OwnDatabase = null;

        internal InProcessArmadaServer Server { get; private set; } = null!;

        internal ArmadaClient Client { get; private set; } = null!;

        // The admin signed in to the dashboard, with the password given: what only a person may do.
        internal ArmadaClient Person { get; private set; } = null!;

        internal DatabaseDriver Db { get; private set; } = null!;

        internal ScriptedOrganization Organization { get; } = new ScriptedOrganization();

        internal Captain Captain { get; private set; } = null!;

        internal Employee Executive { get; private set; } = null!;

        // A personal token of a person of the tenant who approves nothing.
        internal string OutsiderToken { get; private set; } = "";

        internal string OutsiderId { get; private set; } = "";

        internal string TenantUrl => Server.BaseUrl + "/a2a/" + Constants.DefaultTenantId;

        internal string AgentUrl => TenantUrl + "/" + Executive.Handle;

        internal static async Task<A2AWorld> StartAsync(string label, Action<ArmadaSettings>? configure = null, string? ownDatabase = null)
        {
            A2AWorld world = new A2AWorld();
            string dataDirectory = TestTemp.NewDirectory(label);
            DatabaseSettings database;
            if (TestDatabaseConfig.IsSqlite)
            {
                database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDirectory, "armada.db") };
            }
            else if (ownDatabase != null)
            {
                // A second Admiral of one test: it shares nothing with the first.
                world._OwnDatabase = TestDatabaseConfig.BaseDatabaseName + "_" + ownDatabase;
                await TestDatabaseProvisioner.DropDatabaseAsync(world._OwnDatabase).ConfigureAwait(false);
                await TestDatabaseProvisioner.CreateDatabaseAsync(world._OwnDatabase).ConfigureAwait(false);
                database = TestDatabaseConfig.BuildSettings(world._OwnDatabase);
            }
            else
            {
                world._SharedDatabase = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                world._SharedDatabase.Dispose();
                database = TestDatabaseConfig.BuildSettings(TestDatabaseConfig.BaseDatabaseName + "_shared");
            }

            world.Server = await InProcessArmadaServer.StartAsync(dataDirectory, database, configure).ConfigureAwait(false);
            world.Client = new ArmadaClient(new ArmadaClientOptions(world.Server.BaseUrl) { BearerToken = world.Server.AdminToken });
            world.Person = new ArmadaClient(new ArmadaClientOptions(world.Server.BaseUrl) { Token = world.Server.Admin.Session, Elevation = world.Server.Admin.Elevation });
            world.Db = world.Server.Server!.Components.Database;
            world.Organization.Install(world.Server.Server!);
            world.Server.Server!.Components.A2A!.UsePushPolicy(new Voltaic.Core.OutboundAddressPolicy().Allow("127.0.0.0/8"));
            world.Captain = await LiveServerSetup.CreateCaptainAsync(world.Client, "a2a-" + Guid.NewGuid().ToString("N").Substring(0, 6)).ConfigureAwait(false);
            Conversation thread = (await world.Client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "a2a", CaptainId = world.Captain.Id }).ConfigureAwait(false))!;
            world.Executive = (await world.Db.Employees.ReadAsync(thread.EmployeeId!).ConfigureAwait(false))!;
            await world.ExposeAsync(world.Executive, EmployeeExposureEnum.Tenant).ConfigureAwait(false);

            UserMaster outsider = await world.Db.Users.CreateAsync(new UserMaster(Constants.DefaultTenantId, "a2a-" + Guid.NewGuid().ToString("N").Substring(0, 6) + "@example.com", "password")).ConfigureAwait(false);
            Credential credential = await world.Server.Server!.Components.Credentials.CreateAsync(Constants.DefaultTenantId, outsider.Id, CredentialKindEnum.Personal, "a2a outsider").ConfigureAwait(false);
            world.OutsiderToken = credential.BearerToken!;
            world.OutsiderId = outsider.Id;
            return world;
        }

        internal async Task ExposeAsync(Employee employee, EmployeeExposureEnum exposure)
        {
            Employee stored = (await Db.Employees.ReadAsync(employee.Id).ConfigureAwait(false))!;
            stored.Exposure = exposure;
            if (String.IsNullOrEmpty(stored.Handle)) stored.Handle = EmployeeHandles.FromName(stored.Name);

            // The captain belongs to the admin; a turn that runs as another person of the tenant uses it as the owner's.
            stored.OwnerUserId ??= Constants.DefaultUserId;
            await Db.Employees.UpdateAsync(stored, null, null).ConfigureAwait(false);
            employee.Exposure = exposure;
            employee.Handle = stored.Handle;
        }

        internal HttpClient Http(string? token)
        {
            HttpClient http = new HttpClient { Timeout = TimeSpan.FromMilliseconds(TimeoutMs) };
            if (token != null) http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return http;
        }

        internal A2AClient Rpc(string? token)
        {
            return new A2AClient(AgentUrl, Http(token));
        }

        internal static SendMessageRequest Ask(string text, string? taskId = null, bool returnImmediately = false, string? messageId = null)
        {
            return new SendMessageRequest
            {
                Message = new Message { Role = Role.User, MessageId = messageId ?? Guid.NewGuid().ToString("N"), TaskId = taskId, Parts = new System.Collections.Generic.List<Part> { Part.FromText(text) } },
                Configuration = new SendMessageConfiguration { ReturnImmediately = returnImmediately }
            };
        }

        // Waits until the task reaches the state, reading it over the protocol.
        internal async Task<Voltaic.A2A.AgentTask> WaitForAsync(A2AClient client, string taskId, TaskState state)
        {
            Voltaic.A2A.AgentTask? last = null;
            bool reached = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                last = await client.GetTaskAsync(new GetTaskRequest { Id = taskId }).ConfigureAwait(false);
                return last.Status.State == state;
            }, TimeoutMs).ConfigureAwait(false);
            Asserts.AssertTrue(reached, "task " + taskId + " reached " + state + ", is " + last?.Status.State + "; " + String.Join("; ", Organization.Errors));
            return last!;
        }

        internal async Task<Armada.Core.Models.AgentTask> RecordOfAsync(string protocolTaskId)
        {
            A2ATaskBinding binding = (await Db.A2A.ReadBindingAsync(Constants.DefaultTenantId + "/" + Executive.Handle, protocolTaskId).ConfigureAwait(false))!;
            return (await Db.AgentTasks.ReadAsync(binding.TaskId).ConfigureAwait(false))!;
        }

        public void Dispose()
        {
            Client?.Dispose();
            Person?.Dispose();
            Server?.Dispose();
            if (_OwnDatabase != null) TestDatabaseProvisioner.DropDatabaseAsync(_OwnDatabase).GetAwaiter().GetResult();
        }
    }
}
