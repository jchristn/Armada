namespace Armada.Tui.Screens.Configuration
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Models;

    /// <summary>
    /// What a persona priority or escalation rung can match: inference endpoints, captains and runtime logins in the
    /// caller's scope. Captains and logins are optional (a failure leaves the list empty).
    /// </summary>
    public sealed class PersonaPriorityChoices
    {
        #region Public-Members

        /// <summary>
        /// Model endpoints.
        /// </summary>
        public List<ModelEndpoint> Endpoints { get; set; } = new List<ModelEndpoint>();

        /// <summary>
        /// Captains.
        /// </summary>
        public List<Captain> Captains { get; set; } = new List<Captain>();

        /// <summary>
        /// Runtime logins.
        /// </summary>
        public List<RuntimeLogin> Logins { get; set; } = new List<RuntimeLogin>();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Load the choices.
        /// </summary>
        /// <param name="client">Client.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Choices.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="client"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown when the endpoints cannot be read.</exception>
        public static async Task<PersonaPriorityChoices> LoadAsync(ArmadaClient client, CancellationToken token = default)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            PersonaPriorityChoices choices = new PersonaPriorityChoices();
            choices.Endpoints = await client.ModelEndpoints.ListAsync(token).ConfigureAwait(false) ?? new List<ModelEndpoint>();
            try
            {
                ArmadaPageQuery query = new ArmadaPageQuery(1, 1000);
                choices.Captains = (await client.Captains.ListAsync(query, token).ConfigureAwait(false))?.Objects ?? new List<Captain>();
            }
            catch (ArmadaApiException)
            {
                choices.Captains = new List<Captain>();
            }

            try
            {
                RuntimeLoginQuery query = new RuntimeLoginQuery();
                query.PageSize = 1000;
                choices.Logins = (await client.RuntimeLogins.ListAsync(query, token).ConfigureAwait(false))?.Objects ?? new List<RuntimeLogin>();
            }
            catch (ArmadaApiException)
            {
                choices.Logins = new List<RuntimeLogin>();
            }

            choices.Captains = choices.Captains.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToList();
            choices.Logins = choices.Logins.OrderBy(l => l.Name, StringComparer.OrdinalIgnoreCase).ToList();
            return choices;
        }

        #endregion
    }
}
