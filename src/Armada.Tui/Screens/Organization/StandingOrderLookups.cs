namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Entities;

    /// <summary>
    /// Lists the standing order, wake and trigger screens choose from. Thread-safe: no state.
    /// </summary>
    public static class StandingOrderLookups
    {
        #region Public-Methods

        /// <summary>
        /// Every standing order the person may see.
        /// </summary>
        /// <param name="client">Client.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Orders.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="client"/> is null.</exception>
        public static Task<List<StandingOrder>> OrdersAsync(ArmadaClient client, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(client);
            return ArmadaPaging.ReadAllAsync(new StandingOrderEnumerateRequest(), (q, ct) => client.StandingOrders.EnumerateAsync(q, ct), 20, token);
        }

        /// <summary>
        /// Titles of every standing order the person may see, by id; empty when the list cannot be read.
        /// </summary>
        /// <param name="client">Client.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Titles by id.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="client"/> is null.</exception>
        public static async Task<Dictionary<string, string>> TitlesAsync(ArmadaClient client, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(client);
            try
            {
                List<StandingOrder> orders = await OrdersAsync(client, token).ConfigureAwait(false);
                return orders.GroupBy(o => o.Id).ToDictionary(g => g.Key, g => g.First().Definition.Title, StringComparer.Ordinal);
            }
            catch (ArmadaApiException)
            {
                // Ids stand in for the titles.
                return new Dictionary<string, string>(StringComparer.Ordinal);
            }
        }

        /// <summary>
        /// Employees that can be woken: neither retired nor running somewhere else.
        /// </summary>
        /// <param name="client">Client.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Employees, by name.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="client"/> is null.</exception>
        public static async Task<List<Employee>> EmployeesAsync(ArmadaClient client, CancellationToken token = default)
        {
            List<Employee> everyone = await PeerDialogs.EmployeesAsync(client, token).ConfigureAwait(false);
            return everyone.Where(e => e.Status != EmployeeStatusEnum.Retired && e.RuntimeKind != EmployeeRuntimeKindEnum.Remote)
                .OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>
        /// The linked chat channels where people talk to an executive, whose messages can fire a trigger; empty when the list
        /// cannot be read.
        /// </summary>
        /// <param name="client">Client.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Links.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="client"/> is null.</exception>
        public static async Task<List<ChatLink>> ChannelsAsync(ArmadaClient client, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(client);
            try
            {
                List<ChatLink> links = await ArmadaPaging.ReadAllAsync(new ChatLinkEnumerateRequest(), (q, ct) => client.Chat.EnumerateLinksAsync(q, ct), 20, token).ConfigureAwait(false);
                return links.Where(ChatSetup.ChatWords.Listens).ToList();
            }
            catch (ArmadaApiException)
            {
                // The other kinds of triggers need no channel.
                return new List<ChatLink>();
            }
        }

        /// <summary>
        /// What the order and trigger forms choose from: employees, vessels, pipelines and orders.
        /// </summary>
        /// <param name="client">Client.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Choices.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="client"/> is null.</exception>
        public static async Task<WorkChoices> ChoicesAsync(ArmadaClient client, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(client);
            Task<List<Employee>> employees = EmployeesAsync(client, token);
            Task<List<Vessel>> vessels = EntityLookups.VesselsAsync(client, token);
            Task<List<Pipeline>> pipelines = EntityLookups.PipelinesAsync(client, token);
            Task<List<StandingOrder>> orders = OrdersAsync(client, token);
            Task<List<ChatLink>> channels = ChannelsAsync(client, token);
            await Task.WhenAll(employees, vessels, pipelines, orders, channels).ConfigureAwait(false);
            return new WorkChoices { Employees = employees.Result, Vessels = vessels.Result, Pipelines = pipelines.Result, Orders = orders.Result, Channels = channels.Result };
        }

        #endregion
    }
}
