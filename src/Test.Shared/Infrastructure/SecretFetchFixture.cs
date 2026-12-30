namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Secrets;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The vault of <see cref="SecretGrantFixture"/> with an employee at work in a conversation or a mission, which asks for a
    /// secret. Its values open nothing.
    /// </summary>
    internal sealed class SecretFetchFixture : IDisposable
    {
        /// <summary>The vault, the organization and the grants.</summary>
        internal SecretGrantFixture Vault { get; }

        /// <summary>Where the runs are.</summary>
        internal SecretRunHosts Hosts { get; } = new SecretRunHosts();

        /// <summary>What get_secret calls.</summary>
        internal SecretFetchService Fetch { get; }

        /// <summary>The conversation of the employee.</summary>
        internal Conversation Thread { get; private set; } = null!;

        /// <summary>The employee that asks.</summary>
        internal Employee Employee => Vault.Org.Director;

        private SecretFetchFixture(SecretGrantFixture vault)
        {
            Vault = vault;
            Fetch = new SecretFetchService(vault.Org.Db, vault.Planner, vault.Delivery, Hosts, LocalLogging.Create());
        }

        /// <summary>
        /// Create the fixture in a new test database.
        /// </summary>
        /// <returns>The fixture.</returns>
        internal static async Task<SecretFetchFixture> CreateAsync()
        {
            SecretFetchFixture fx = new SecretFetchFixture(await SecretGrantFixture.CreateAsync().ConfigureAwait(false));
            fx.Thread = await fx.Vault.Org.Db.Conversations.CreateAsync(new Conversation { TenantId = SecretGrantFixture.Tenant, UserId = fx.Vault.Org.Admin.UserId, EmployeeId = fx.Employee.Id, Title = "secrets" }).ConfigureAwait(false);
            return fx;
        }

        /// <summary>
        /// Store a secret and grant it to the employee for every vessel.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <param name="value">Value.</param>
        /// <param name="change">Changes to the grant, or null.</param>
        /// <returns>The grant.</returns>
        internal async Task<SecretGrant> GiveAsync(string name, string value, Action<SecretGrantRequest>? change = null)
        {
            await Vault.SecretAsync(name, SecretKindEnum.Token, value).ConfigureAwait(false);
            return await Vault.GrantAsync(name, Employee, r => { Everywhere(r); change?.Invoke(r); }).ConfigureAwait(false);
        }

        /// <summary>
        /// Widen a grant request to every vessel.
        /// </summary>
        /// <param name="request">Request.</param>
        internal static void Everywhere(SecretGrantRequest request)
        {
            request.Scopes.Clear();
            request.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Vessel, SecretGrantScope.Any));
        }

        /// <summary>
        /// A turn under way that holds one inbox item.
        /// </summary>
        /// <param name="kind">Kind of turn.</param>
        /// <param name="item">Changes to the item, which is a person's message by default.</param>
        /// <param name="place">Whether the host of the turn is known.</param>
        /// <param name="harborId">Its Harbor, or null.</param>
        /// <returns>The turn.</returns>
        internal async Task<Turn> TurnAsync(TurnKindEnum kind = TurnKindEnum.Message, Action<EmployeeInboxItem>? item = null, bool place = true, string? harborId = null)
        {
            Turn turn = await RunTokenFixture.StartTurnAsync(Vault.Org.Db, SecretGrantFixture.Tenant, Vault.Org.Admin.UserId!, Thread.Id, Employee.Id, kind).ConfigureAwait(false);
            await HoldAsync(turn, item).ConfigureAwait(false);
            if (place) Hosts.Place(turn.Id, harborId);
            return turn;
        }

        /// <summary>
        /// Give a turn one more item to answer.
        /// </summary>
        /// <param name="turn">Turn.</param>
        /// <param name="change">Changes to the item, which is a person's message by default.</param>
        /// <returns>The item.</returns>
        internal async Task<EmployeeInboxItem> HoldAsync(Turn turn, Action<EmployeeInboxItem>? change = null)
        {
            ConversationMessage message = await Vault.Org.Db.ConversationMessages.CreateAsync(new ConversationMessage
            {
                TenantId = turn.TenantId, UserId = turn.UserId, ConversationId = Thread.Id, Role = ConversationMessageRoleEnum.User, ContentText = "Use the secret."
            }, false).ConfigureAwait(false);
            EmployeeInboxItem item = new EmployeeInboxItem { TenantId = turn.TenantId, EmployeeId = Employee.Id, ConversationId = Thread.Id, Kind = InboxItemKindEnum.Message, MessageId = message.Id, SenderUserId = turn.UserId };
            change?.Invoke(item);
            AssertTrue(await Vault.Org.Db.EmployeeInbox.TryCreateAsync(item).ConfigureAwait(false), "the item was filed");
            AssertTrue(await Vault.Org.Db.EmployeeInbox.TryBindAsync(item.Id, turn.Id).ConfigureAwait(false), "the turn holds it");
            return item;
        }

        /// <summary>
        /// The caller that a turn's run token makes.
        /// </summary>
        /// <param name="turn">Turn.</param>
        /// <returns>The caller.</returns>
        internal AuthContext CallerOf(Turn turn)
        {
            AuthContext caller = Vault.Org.RunOf(Employee);
            caller.TurnId = turn.Id;
            caller.ConversationId = turn.ConversationId;
            caller.LineageId = turn.LineageId;
            return caller;
        }

        /// <summary>
        /// Ask for a secret in a turn.
        /// </summary>
        /// <param name="turn">Turn.</param>
        /// <param name="secret">Secret.</param>
        /// <returns>The answer.</returns>
        internal Task<AuthorityResult<FetchedSecret>> AskAsync(Turn turn, string secret)
        {
            return Fetch.GetAsync(CallerOf(turn), secret, "a test");
        }

        /// <summary>
        /// Ask for a secret that must be refused, and check that nothing is recorded.
        /// </summary>
        /// <param name="turn">Turn.</param>
        /// <param name="secret">Secret.</param>
        /// <param name="expected">What the refusal says.</param>
        /// <returns>Task.</returns>
        internal async Task RefusedAsync(Turn turn, string secret, params string[] expected)
        {
            int before = (await UsesAsync().ConfigureAwait(false)).Count;
            AuthorityResult<FetchedSecret> answer = await AskAsync(turn, secret).ConfigureAwait(false);
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, answer.Status, "refused: " + String.Join(", ", expected));
            AssertNull(answer.Value, "no value");
            foreach (string text in expected) AssertContains(text, answer.Message);
            AssertEqual(before, (await UsesAsync().ConfigureAwait(false)).Count, "a refusal is no use");
        }

        /// <summary>
        /// Every recorded use of a secret.
        /// </summary>
        /// <returns>The uses.</returns>
        internal async Task<List<SecretUse>> UsesAsync()
        {
            return (await Vault.Org.Db.SecretUses.EnumerateAsync(new SecretUseQuery { TenantId = SecretGrantFixture.Tenant }).ConfigureAwait(false)).Objects.ToList();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Vault.Dispose();
        }
    }
}
