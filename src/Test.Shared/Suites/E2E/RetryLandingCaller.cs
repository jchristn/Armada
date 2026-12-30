namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Models;
    using Armada.Server.Ask;
    using Test.Shared.Infrastructure;
    using Voltaic.Core;

    /// <summary>
    /// An executive in a private conversation with its person, which calls retry_landing through the gate of the Admiral.
    /// </summary>
    internal sealed class RetryLandingCaller
    {
        /// <summary>The person, a tenant admin.</summary>
        internal AuthContext Person { get; private set; } = null!;

        /// <summary>The executive of the person.</summary>
        internal Employee Executive { get; private set; } = null!;

        /// <summary>The employee the calls are made as.</summary>
        internal Employee Employee { get; set; } = null!;

        /// <summary>The last answer of the tool.</summary>
        internal string LastAnswer { get; private set; } = "";

        /// <summary>The gated tool.</summary>
        internal Func<JsonElement?, Task<object>> Tool { get; set; } = null!;

        private Conversation _Conversation = null!;

        internal static async Task<RetryLandingCaller> CreateAsync(LandingScenario s, AskActionService actions, string name, CancellationToken token)
        {
            UserMaster user = await s.Database.Users.CreateAsync(new UserMaster(Constants.DefaultTenantId, name + "@example.com", "password") { IsTenantAdmin = true }, token).ConfigureAwait(false);
            AuthContext person = AuthContext.Authenticated(Constants.DefaultTenantId, user.Id, false, true, "Session");
            Employee executive = await s.Database.Employees.CreateAsync(new Employee("Executive " + name, "ask.system") { TenantId = Constants.DefaultTenantId, OwnerUserId = user.Id, HasOffice = true }, token).ConfigureAwait(false);
            Conversation conversation = await actions.Conversations.CreateConversationAsync(person, new ConversationCreateRequest { EmployeeId = executive.Id }, token).ConfigureAwait(false);
            return new RetryLandingCaller { Person = person, Executive = executive, Employee = executive, Tool = actions.WrapTool("retry_landing", _ => throw new InvalidOperationException("The landing service lands it.")), _Conversation = conversation };
        }

        internal async Task<string> RetryAsync(string missionId)
        {
            AuthContext run = AuthContext.Authenticated(Person.TenantId!, Person.UserId!, false, true, "RunToken");
            run.EmployeeId = Employee.Id;
            run.ConversationId = _Conversation.Id;
            string answer = await CallAsync(Tool, run, missionId).ConfigureAwait(false);
            LastAnswer = answer;
            return answer;
        }

        internal static async Task<string> CallAsync(Func<JsonElement?, Task<object>> tool, AuthContext caller, string missionId)
        {
            JsonElement arguments = JsonSerializer.SerializeToElement(new { missionId });
            using (RpcCallContext.Push(McpCaller.Context(caller)))
            {
                object answer = await tool(arguments).ConfigureAwait(false);
                return answer as string ?? JsonSerializer.Serialize(answer);
            }
        }
    }
}
