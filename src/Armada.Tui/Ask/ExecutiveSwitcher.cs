namespace Armada.Tui.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Socket;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The executives a person can talk to and the one they chose, which is remembered between runs. Without a choice the
    /// conversations of every executive are listed and a new one is with the built-in executive. Use on the UI loop thread.
    /// </summary>
    public class ExecutiveSwitcher
    {
        #region Public-Members

        /// <summary>
        /// The executives that are not retired. Never null; empty until the first read finished.
        /// </summary>
        public List<Employee> All { get; private set; } = new List<Employee>();

        /// <summary>
        /// Employee id of the chosen executive, or null for every executive.
        /// </summary>
        public string? ActiveId { get; private set; } = null;

        /// <summary>
        /// Address of the chosen executive.
        /// </summary>
        public string Route
        {
            get { return ActiveId == null ? TabLinks.ExecutivesPath : TabLinks.ExecutivesPath + "/" + Uri.EscapeDataString(ActiveId); }
        }

        /// <summary>
        /// Raised when another executive was chosen.
        /// </summary>
        public event EventHandler? Switched;

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with the executive chosen last.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public ExecutiveSwitcher(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            ActiveId = context.Prefs.Current.LastExecutiveId;
            context.Events.SubscribeCoalesced(ArmadaEventTypes.EmployeeChanged, () => { if (_Context.Session.IsSignedIn) Load(); });
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the executives. An executive that is gone is no longer the chosen one.
        /// </summary>
        public void Load()
        {
            ArmadaClient client = _Context.Client;
            _ = Task.Run(async () =>
            {
                try
                {
                    EmployeeEnumerateRequest query = new EmployeeEnumerateRequest { MaxResults = 250, ExcludeRetired = true };
                    EnumerationResult<Employee>? page = await ArmadaPaging.ReadWholeAsync(query, client.Executives.EnumerateAsync).ConfigureAwait(false);
                    List<Employee> found = (page?.Objects ?? new List<Employee>()).OrderByDescending(e => e.IsBuiltIn).ThenBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
                    _Context.Dispatcher.Post(() =>
                    {
                        All = found;
                        if (ActiveId != null && !found.Any(e => e.Id == ActiveId)) Choose(null);
                    });
                }
                catch (ArmadaApiException)
                {
                    // The list read before stays; the conversations work without it.
                }
            });
        }

        /// <summary>
        /// Choose an executive and remember it.
        /// </summary>
        /// <param name="id">Employee id, or null for every executive.</param>
        public void Choose(string? id)
        {
            if (String.Equals(ActiveId, id, StringComparison.Ordinal)) return;
            ActiveId = id;
            _Context.Prefs.Current.LastExecutiveId = id;
            _Context.Prefs.Save();
            Switched?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Name of an executive.
        /// </summary>
        /// <param name="id">Employee id, or null for the built-in executive.</param>
        /// <returns>The name, or null when it is not known.</returns>
        public string? NameOf(string? id)
        {
            return All.FirstOrDefault(e => id == null ? e.IsBuiltIn : e.Id == id)?.Name;
        }

        /// <summary>
        /// What to call the executive of a conversation: its name, its id while the name is not known, or the general word.
        /// </summary>
        /// <param name="id">Employee id, or null for the built-in executive.</param>
        /// <returns>Label, translated where it is not a name.</returns>
        public string Label(string? id)
        {
            return NameOf(id) ?? id ?? _Context.Loc.T("Executive");
        }

        /// <summary>
        /// Show the picker: every executive, one of them, or a new one.
        /// </summary>
        /// <param name="chosen">Called with the employee id, or null for every executive.</param>
        /// <returns>The picker.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="chosen"/> is null.</exception>
        public PickerModal<string> Pick(Action<string?> chosen)
        {
            ArgumentNullException.ThrowIfNull(chosen);
            const string everyone = "*";
            const string create = "+";
            List<SelectOption<string>> options = new List<SelectOption<string>>();
            options.Add(new SelectOption<string>(everyone, _Context.Loc.T("All executives")));
            foreach (Employee executive in All) options.Add(new SelectOption<string>(executive.Id, executive.Name, EmployeeLabel.JobTitle(executive.Name, executive.Title) ?? ""));
            options.Add(new SelectOption<string>(create, _Context.Loc.T("New executive")));
            PickerModal<string> picker = new PickerModal<string>("Switch executive", options, _Context.Loc, _Context.Theme.Current);
            picker.List.SelectValue(ActiveId ?? everyone);
            _Context.Modals.Show(picker, result =>
            {
                if (!(result is SelectOption<string> option)) return;
                if (option.Value == create) _Context.Navigate(TabLinks.ExecutivesPath + "/new");
                else chosen(option.Value == everyone ? null : option.Value);
            });
            return picker;
        }

        #endregion
    }
}
