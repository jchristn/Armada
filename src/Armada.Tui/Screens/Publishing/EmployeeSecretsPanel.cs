namespace Armada.Tui.Screens.Publishing
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The secrets an employee may use, on its Authority tab.
    /// </summary>
    public class EmployeeSecretsPanel
    {
        #region Public-Members

        /// <summary>
        /// Its grants. Never null.
        /// </summary>
        public ArmadaGrid<SecretGrant> Grid { get; } = new ArmadaGrid<SecretGrant>(g => g.Id);

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;
        private readonly SecretGrantDialogs _Dialogs;
        private readonly PublishingNames _Names = new PublishingNames();
        private Employee? _Employee = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public EmployeeSecretsPanel(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Dialogs = new SecretGrantDialogs(context);
            Grid.Dispatcher = context.Dispatcher;
            Grid.ModalHost = context.Modals;
            Grid.MultiSelect = false;
            Grid.ShowPagingBar = false;
            Grid.EmptyText = "It may use no secret.";
            SecretGrantColumns.AddTo(Grid, context, _Names, false);
            Grid.Activated += (s, g) => _Dialogs.Show(g, _Names);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Show the secrets of an employee.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employee"/> is null.</exception>
        public void Show(Employee employee)
        {
            _Employee = employee ?? throw new ArgumentNullException(nameof(employee));
            string id = employee.Id;
            Grid.Loader = async (query, token) =>
            {
                SecretGrantQuery request = new SecretGrantQuery { EmployeeId = id };
                request.CopyPagingFrom(query.Paging);
                EnumerationResult<SecretGrant>? page = await _Context.Client.SecretGrants.EnumerateAsync(request, token).ConfigureAwait(false);
                if (page == null || page.Objects.Count == 0) return new GridPage<SecretGrant>();
                await _Names.ReadAsync(_Context.Client, token).ConfigureAwait(false);
                return new GridPage<SecretGrant>(page.Objects, page.TotalRecords);
            };
            Grid.Reload();
        }

        /// <summary>
        /// Whether the signed-in person may give this employee a secret.
        /// </summary>
        /// <returns>True when they may.</returns>
        public bool CanChange()
        {
            return _Employee != null && _Employee.Status != EmployeeStatusEnum.Retired && _Employee.RuntimeKind != EmployeeRuntimeKindEnum.Remote && SecretGrantDialogs.CanManage(_Context);
        }

        /// <summary>
        /// Ask which secret it may use.
        /// </summary>
        public void Give()
        {
            if (_Employee != null && CanChange()) _Dialogs.Open(null, _Employee.Id, () => Grid.Reload());
        }

        /// <summary>
        /// Take the marked secret back after a question.
        /// </summary>
        public void TakeBack()
        {
            if (Grid.Current != null && CanChange()) _Dialogs.TakeBack(Grid.Current, () => Grid.Reload());
        }

        #endregion
    }
}
