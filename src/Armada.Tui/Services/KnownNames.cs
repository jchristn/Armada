namespace Armada.Tui.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Socket;
    using Armada.Core.Models;

    /// <summary>
    /// The names of employees and people, so that a screen never shows somebody by id. Both lists are read once, when a name
    /// is first asked for, and the employees again after one of them changes. Until a name is known, the id stands in for it.
    /// </summary>
    public class KnownNames
    {
        #region Public-Members

        /// <summary>
        /// Raised when names arrived that stood as ids until then.
        /// </summary>
        public event Action? Changed;

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;
        private Dictionary<string, string> _Employees = new Dictionary<string, string>(StringComparer.Ordinal);
        private Dictionary<string, string> _People = new Dictionary<string, string>(StringComparer.Ordinal);
        private ArmadaClient? _EmployeesFrom = null;
        private ArmadaClient? _PeopleFrom = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <exception cref="ArgumentNullException">Thrown when the context is null.</exception>
        public KnownNames(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            context.Events.SubscribeCoalesced(ArmadaEventTypes.EmployeeChanged, () => _EmployeesFrom = null);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// An employee's name, or its id while the name is not known.
        /// </summary>
        /// <param name="id">Employee id.</param>
        /// <returns>Name, id, or null when there is no id.</returns>
        public string? Employee(string? id)
        {
            if (String.IsNullOrEmpty(id)) return null;
            ReadEmployees();
            return _Employees.TryGetValue(id, out string? name) ? name : id;
        }

        /// <summary>
        /// A person's email address, or the id when the signed-in person may not see it.
        /// </summary>
        /// <param name="id">User id.</param>
        /// <returns>Email address, id, or null when there is no id.</returns>
        public string? Person(string? id)
        {
            if (String.IsNullOrEmpty(id)) return null;
            UserMaster? own = _Context.Session.Identity?.User;
            if (own != null && own.Id == id && !String.IsNullOrEmpty(own.Email)) return own.Email;
            ReadPeople();
            return _People.TryGetValue(id, out string? email) ? email : id;
        }

        /// <summary>
        /// The employee a person typed, by id or by name.
        /// </summary>
        /// <param name="text">Id or name.</param>
        /// <returns>The id, or the text itself when no employee has that name.</returns>
        public string? EmployeeId(string? text)
        {
            if (String.IsNullOrWhiteSpace(text)) return null;
            ReadEmployees();
            string wanted = text.Trim();
            return _Employees.FirstOrDefault(e => String.Equals(e.Value, wanted, StringComparison.OrdinalIgnoreCase)).Key ?? wanted;
        }

        /// <summary>
        /// Read the employees now unless they are known already.
        /// </summary>
        public void ReadEmployees()
        {
            ArmadaClient client = _Context.Client;
            if (ReferenceEquals(_EmployeesFrom, client) || !_Context.Session.IsSignedIn) return;
            _EmployeesFrom = client;
            Read(() => ArmadaPaging.ReadAllAsync(new EmployeeEnumerateRequest(), (q, ct) => client.Employees.EnumerateAsync(q, ct)),
                rows => _Employees = rows.GroupBy(e => e.Id).ToDictionary(g => g.Key, g => g.First().Name, StringComparer.Ordinal));
        }

        #endregion

        #region Private-Methods

        private void ReadPeople()
        {
            ArmadaClient client = _Context.Client;
            if (ReferenceEquals(_PeopleFrom, client) || (!_Context.Session.IsGlobalAdmin && !_Context.Session.IsTenantAdmin)) return;
            _PeopleFrom = client;
            Read(async () => (await ArmadaPaging.ReadWholeAsync(new PagedQuery(), client.Users.ListAsync).ConfigureAwait(false))?.Objects ?? new List<UserMaster>(),
                rows => _People = rows.GroupBy(u => u.Id).ToDictionary(g => g.Key, g => g.First().Email, StringComparer.Ordinal));
        }

        private void Read<T>(Func<Task<List<T>>> read, Action<List<T>> keep)
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    List<T> rows = await read().ConfigureAwait(false);
                    _Context.Dispatcher.Post(() =>
                    {
                        keep(rows);
                        Changed?.Invoke();
                    });
                }
                catch (ArmadaApiException)
                {
                    // Ids stand in for the names.
                }
            });
        }

        #endregion
    }
}
