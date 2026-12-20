namespace Armada.Tui.Screens.Admin
{
    using System;
    using System.Threading.Tasks;
    using Armada.Client.Localization;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Shows a stored value again: asks why, shows it for a short time, and lists who looked before. Tokens and secrets share it.
    /// Use on the UI loop thread.
    /// </summary>
    public class RevealDialogs
    {
        #region Public-Members

        /// <summary>
        /// How long a shown value stays on the screen.
        /// </summary>
        public TimeSpan ShownFor { get; set; } = TimeSpan.FromSeconds(30);

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public RevealDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Ask why a value is shown again, then show it until it closes by itself. The value is kept nowhere else.
        /// </summary>
        /// <param name="act">English name of the act, such as "Show token".</param>
        /// <param name="kind">English name of what is shown, such as "Token".</param>
        /// <param name="name">Its name.</param>
        /// <param name="warning">English sentence shown above the value.</param>
        /// <param name="read">Reads the value for a reason.</param>
        /// <param name="before">Localized lines on who saw it before, shown under the value, or null.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> or <paramref name="read"/> is null.</exception>
        public FormModal Ask(string act, string kind, string name, string warning, Func<string, Task<string?>> read, Func<string?>? before = null)
        {
            ArgumentNullException.ThrowIfNull(name);
            ArgumentNullException.ThrowIfNull(read);
            FormView form = new FormView();
            InputField reason = form.AddField("Reason", new InputField());
            form.MarkClean();
            form.Scope.FocusFirst();
            string value = "";
            FormModal modal = new FormModal(act, form, _Context, act)
            {
                SubmitOnEnter = true,
                Intro = name + "\n" + _Context.Loc.T("The Admiral records who looked, when and why. Administrators see the list of reveals.")
            };
            modal.SubmitAsync = async () =>
            {
                if (String.IsNullOrWhiteSpace(reason.Value)) return "A reason is required.";
                value = await read(reason.Value.Trim()).ConfigureAwait(false) ?? "";
                return value.Length > 0 ? null : "The value could not be shown.";
            };
            _Context.Modals.Show(modal, result =>
            {
                if (result is bool ok && ok) ShowValue(kind, warning, value, before?.Invoke());
                value = "";
            });
            return modal;
        }

        /// <summary>
        /// List who saw which value again, newest first.
        /// </summary>
        /// <param name="userName">Name of a user by id.</param>
        /// <param name="subjectName">Name of what was shown.</param>
        /// <returns>The list.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ViewerModal List(Func<string, string> userName, Func<Reveal, string> subjectName)
        {
            ArgumentNullException.ThrowIfNull(userName);
            ArgumentNullException.ThrowIfNull(subjectName);
            ArmadaGrid<Reveal> grid = new ArmadaGrid<Reveal>(r => r.Id) { MultiSelect = false, Dispatcher = _Context.Dispatcher, ModalHost = _Context.Modals };
            grid.EmptyText = "Nothing was shown again yet.";
            grid.AddColumn(new GridColumn<Reveal>("createdUtc", "Time", r => ScreenOps.Relative(_Context, r.CreatedUtc)) { Width = 10 });
            grid.AddColumn(new GridColumn<Reveal>("by", "Shown to", r => userName(r.RevealedByUserId)) { Weight = 2, MinWidth = 12 });
            grid.AddColumn(new GridColumn<Reveal>("token", "What", subjectName) { Weight = 2, MinWidth = 12 });
            grid.AddColumn(new GridColumn<Reveal>("owner", "Owner", r => String.IsNullOrEmpty(r.OwnerUserId) ? "-" : userName(r.OwnerUserId)) { Weight = 2, MinWidth = 12 });
            grid.AddColumn(new GridColumn<Reveal>("reason", "Reason", r => r.Reason) { Weight = 3, MinWidth = 14, Primary = true });
            grid.Loader = async (query, token) =>
            {
                EnumerationQuery paging = new EnumerationQuery();
                paging.CopyPagingFrom(query.Paging);
                EnumerationResult<Reveal>? page = await _Context.Client.Credentials.EnumerateRevealsAsync(paging, token).ConfigureAwait(false);
                return page == null ? new GridPage<Reveal>() : new GridPage<Reveal>(page.Objects, page.TotalRecords);
            };
            ViewerModal modal = new ViewerModal("Reveals", grid, _Context.Loc, _Context.Theme.Current);
            _Context.Modals.Show(modal);
            grid.Reload();
            return modal;
        }

        #endregion

        #region Private-Methods

        private void ShowValue(string kind, string warning, string value, string? before)
        {
            string text = _Context.Loc.T(warning) + "\n\n" + value + "\n\n"
                + _Context.Loc.T("This closes by itself after {{seconds}} seconds.", LocalizationArgs.Of("seconds", (int)ShownFor.TotalSeconds));
            if (!String.IsNullOrEmpty(before)) text += "\n\n" + before;
            ViewerModal viewer = ScreenOps.ShowViewer(_Context, kind, new JsonOrTextViewer(text), value, kind);
            _ = Task.Run(async () =>
            {
                await Task.Delay(ShownFor).ConfigureAwait(false);
                _Context.Dispatcher.Post(() => {
                    viewer.RequestClose(null);
                    _Context.App.Modals.RemoveClosed();
                });
            });
        }

        #endregion
    }
}
