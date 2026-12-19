namespace Armada.Tui.Screens.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Entities;

    /// <summary>
    /// The names behind the ids on the screens of publishing: vessels, registries and Harbors. A list that cannot be read leaves the ids.
    /// </summary>
    public class PublishingNames
    {
        #region Public-Members

        /// <summary>
        /// Vessels by id. Never null.
        /// </summary>
        public Dictionary<string, string> Vessels { get; private set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Registries by id. Never null.
        /// </summary>
        public Dictionary<string, string> Registries { get; private set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Harbors by id. Never null.
        /// </summary>
        public Dictionary<string, string> Harbors { get; private set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Employees by id. Never null.
        /// </summary>
        public Dictionary<string, string> Employees { get; private set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read every page of the registries.
        /// </summary>
        /// <param name="client">Client.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The registries.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="client"/> is null.</exception>
        public static Task<List<PackageRegistry>> RegistriesAsync(ArmadaClient client, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(client);
            return ArmadaPaging.ReadAllAsync(new EnumerationQuery(), (q, ct) => client.Registries.EnumerateAsync(q, ct), 20, token);
        }

        /// <summary>
        /// Read every page of the secrets. They carry no value.
        /// </summary>
        /// <param name="client">Client.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secrets.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="client"/> is null.</exception>
        public static Task<List<Secret>> SecretsAsync(ArmadaClient client, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(client);
            return ArmadaPaging.ReadAllAsync(new EnumerationQuery(), (q, ct) => client.Secrets.EnumerateAsync(q, ct), 20, token);
        }

        /// <summary>
        /// Read the names.
        /// </summary>
        /// <param name="client">Client.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="client"/> is null.</exception>
        public async Task ReadAsync(ArmadaClient client, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(client);
            Vessels = await NamesAsync(() => EntityLookups.VesselsAsync(client, token), v => v.Id, v => v.Name).ConfigureAwait(false) ?? Vessels;
            Registries = await NamesAsync(() => RegistriesAsync(client, token), r => r.Id, r => r.Name).ConfigureAwait(false) ?? Registries;
            Harbors = await NamesAsync(async () => await client.Harbors.ListAsync(token).ConfigureAwait(false) ?? new List<Harbor>(), h => h.Id, h => h.Name).ConfigureAwait(false) ?? Harbors;
            Employees = await NamesAsync(() => ArmadaPaging.ReadAllAsync(new EmployeeEnumerateRequest(), (q, ct) => client.Employees.EnumerateAsync(q, ct), 20, token), e => e.Id, e => e.Name).ConfigureAwait(false) ?? Employees;
        }

        /// <summary>
        /// The name of an employee.
        /// </summary>
        /// <param name="id">Employee id, or null.</param>
        /// <returns>The name, the id when it is not known, or null without one.</returns>
        public string? Employee(string? id)
        {
            return String.IsNullOrEmpty(id) ? null : Employees.TryGetValue(id, out string? name) ? name : id;
        }

        #endregion

        #region Private-Methods

        private static async Task<Dictionary<string, string>?> NamesAsync<T>(Func<Task<List<T>>> read, Func<T, string> id, Func<T, string> name)
        {
            try
            {
                return (await read().ConfigureAwait(false)).GroupBy(id).ToDictionary(g => g.Key, g => name(g.First()), StringComparer.Ordinal);
            }
            catch (ArmadaApiException)
            {
                return null;
            }
        }

        #endregion
    }
}
