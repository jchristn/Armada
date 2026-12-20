namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Registers a peer, changes it, pauses it and removes it. Each confirmation names the employees it reaches, and nothing is
    /// sent before it. Use on the UI loop thread.
    /// </summary>
    public class PeerDialogs
    {
        #region Private-Members

        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public PeerDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Every active peer of the tenant.
        /// </summary>
        /// <param name="client">Client.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Peers.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="client"/> is null.</exception>
        public static Task<List<A2APeer>> ActivePeersAsync(ArmadaClient client, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(client);
            return ArmadaPaging.ReadAllAsync(new A2APeerEnumerateRequest { State = A2APeerStateEnum.Active }, (q, ct) => client.A2AManagement.EnumeratePeersAsync(q, ct), 20, token);
        }

        /// <summary>
        /// Every employee of the tenant that is not retired. Unlike a picker's list a failure is raised, because what a
        /// confirmation says about who is reachable depends on it.
        /// </summary>
        /// <param name="client">Client.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Employees.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="client"/> is null.</exception>
        public static Task<List<Employee>> EmployeesAsync(ArmadaClient client, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(client);
            return ArmadaPaging.ReadAllAsync(new EmployeeEnumerateRequest { ExcludeRetired = true }, (q, ct) => client.Employees.EnumerateAsync(q, ct), 20, token);
        }

        /// <summary>
        /// Register a peer, or change one: the form, the confirmation, and for a new peer its credential, which is shown once.
        /// </summary>
        /// <param name="peer">Peer to change, or null to register one.</param>
        /// <param name="saved">Called after the change.</param>
        public void Open(A2APeer? peer = null, Action? saved = null)
        {
            ScreenOps.Run(_Context, () => EmployeesAsync(_Context.Client), everyone => Open(peer, everyone, saved), "The list could not be loaded.");
        }

        /// <summary>
        /// The form of <see cref="Open(A2APeer, Action)"/> with the employees already read.
        /// </summary>
        /// <param name="peer">Peer to change, or null to register one.</param>
        /// <param name="everyone">The tenant's employees.</param>
        /// <param name="saved">Called after the change.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="everyone"/> is null.</exception>
        public FormModal Open(A2APeer? peer, IReadOnlyList<Employee> everyone, Action? saved = null)
        {
            ArgumentNullException.ThrowIfNull(everyone);
            FormView form = new FormView();
            InputField name = form.AddField("Name", new InputField { Value = peer?.Name ?? "" });
            InputField description = form.AddField("What it is (optional)", new InputField { Value = peer?.Description ?? "" });
            MultiSelectField<string> employees = form.AddField("Employees it may ask", new MultiSelectField<string>());
            employees.ModalHost = _Context.Modals;
            employees.PickerTitle = "Employees it may ask";
            employees.Placeholder = "None";
            employees.Options = everyone.Where(e => e.Status != EmployeeStatusEnum.Retired).OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
                .Select(e => new SelectOption<string>(e.Id, e.Name, _Context.Loc.T("Open to") + ": " + _Context.Loc.T(ExposureText.Name(e.Exposure)))).ToList();
            employees.SetValues(peer?.Employees, false);
            MultiSelectField<DutyEnum> duties = form.AddField("Or anyone by duty", new MultiSelectField<DutyEnum>());
            duties.ModalHost = _Context.Modals;
            duties.PickerTitle = "Duties";
            duties.Placeholder = "None";
            duties.Options = Enum.GetValues<DutyEnum>().Select(d => new SelectOption<DutyEnum>(d, DutyText.Name(d, _Context.Loc.T))).ToList();
            duties.SetValues(peer?.Duties, false);
            InputField hour = form.AddField("Tasks an hour", new InputField { Value = Text(peer?.TasksPerHour ?? 60) });
            InputField once = form.AddField("Unfinished tasks at once", new InputField { Value = Text(peer?.TasksAtOnce ?? 5) });
            InputField day = form.AddField("Tasks a day", new InputField { Value = Text(peer?.TasksPerDay ?? 500) });
            InputField reason = form.AddField("Reason (optional)", new InputField());
            form.MarkClean();
            form.Scope.FocusFirst();
            A2APeerRequest request = new A2APeerRequest();
            FormModal modal = new FormModal(peer == null ? "Register a peer" : "Change the peer", form, _Context, "Continue")
            {
                Intro = _Context.Loc.T("A peer is an agent system of somebody else. It may send tasks to the employees you name here, once they are open to the outside.")
            };
            modal.Submit = () =>
            {
                if (String.IsNullOrWhiteSpace(name.Value)) return "Enter a name.";
                if (employees.Values.Count + duties.Values.Count == 0) return "Choose at least one employee or one duty.";
                int? perHour = Number(hour.Value, 10000);
                int? atOnce = Number(once.Value, 1000);
                int? perDay = Number(day.Value, 100000);
                if (perHour == null) return _Context.Loc.T("Tasks an hour is a whole number from 1 to {{max}}.", LocalizationArgs.Of("max", 10000));
                if (atOnce == null) return _Context.Loc.T("Unfinished tasks at once is a whole number from 1 to {{max}}.", LocalizationArgs.Of("max", 1000));
                if (perDay == null) return _Context.Loc.T("Tasks a day is a whole number from 1 to {{max}}.", LocalizationArgs.Of("max", 100000));
                request = new A2APeerRequest
                {
                    Name = name.Value.Trim(),
                    Description = peer == null && String.IsNullOrWhiteSpace(description.Value) ? null : description.Value.Trim(),
                    Employees = employees.Values.ToList(),
                    Duties = duties.Values.ToList(),
                    TasksPerHour = perHour,
                    TasksAtOnce = atOnce,
                    TasksPerDay = perDay,
                    Reason = String.IsNullOrWhiteSpace(reason.Value) ? null : reason.Value.Trim()
                };
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                List<string> lines = PeerText.Reach(_Context.Loc, request.Name!, request.Employees!, request.Duties!, everyone);
                lines.Add(PeerText.Rates(_Context.Loc, request.TasksPerHour!.Value, request.TasksAtOnce!.Value, request.TasksPerDay!.Value));
                if (peer != null)
                {
                    _Context.Confirm("Change this peer?", String.Join("\n", lines), () => Update(peer.Id, request, "Saved.", saved), "Change|verb");
                    return;
                }

                lines.Add("");
                lines.Add(_Context.Loc.T("It gets a credential, which is shown once. Whoever holds it can send these tasks."));
                _Context.Confirm("Register this peer?", String.Join("\n", lines), () => ScreenOps.Run(_Context, () => _Context.Client.A2AManagement.RegisterPeerAsync(request), registered =>
                {
                    saved?.Invoke();
                    if (registered != null) ShowCredential(registered);
                }, "The peer could not be registered."), "Register");
            });
            return modal;
        }

        /// <summary>
        /// Pause a peer, or let a paused one call again.
        /// </summary>
        /// <param name="peer">Peer.</param>
        /// <param name="saved">Called after the change.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="peer"/> is null.</exception>
        public void Pause(A2APeer peer, Action? saved = null)
        {
            ArgumentNullException.ThrowIfNull(peer);
            if (peer.State == A2APeerStateEnum.Active)
            {
                _Context.Confirm("Pause this peer?", _Context.Loc.T("{{name}} is refused until you let it call again. Tasks it already sent go on.", LocalizationArgs.Of("name", peer.Name)), () =>
                    Update(peer.Id, new A2APeerRequest { State = A2APeerStateEnum.Suspended }, "The peer is paused.", saved), "Pause");
                return;
            }

            ScreenOps.Run(_Context, () => EmployeesAsync(_Context.Client), everyone =>
            {
                List<string> lines = PeerText.Reach(_Context.Loc, peer.Name, peer.Employees, peer.Duties, everyone);
                lines.Add(PeerText.Rates(_Context.Loc, peer.TasksPerHour, peer.TasksAtOnce, peer.TasksPerDay));
                _Context.Confirm("Let this peer call again?", String.Join("\n", lines), () => Update(peer.Id, new A2APeerRequest { State = A2APeerStateEnum.Active }, "The peer can call again.", saved), "Let it call");
            }, "The list could not be loaded.");
        }

        /// <summary>
        /// Remove a peer for good.
        /// </summary>
        /// <param name="peer">Peer.</param>
        /// <param name="removed">Called after the removal.</param>
        /// <returns>The confirmation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="peer"/> is null.</exception>
        public ConfirmDialog Remove(A2APeer peer, Action? removed = null)
        {
            ArgumentNullException.ThrowIfNull(peer);
            ConfirmDialog confirm = _Context.Confirm("Remove this peer?", _Context.Loc.T("The credential of {{name}} stops working at once, and a removed peer does not come back. The record of its tasks stays.", LocalizationArgs.Of("name", peer.Name)), () =>
                ScreenOps.Run(_Context, () => _Context.Client.A2AManagement.RemovePeerAsync(peer.Id), _ =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Warning, "The peer is removed.");
                    removed?.Invoke();
                }, "The peer could not be removed."), "Remove");
            confirm.Destructive = true;
            return confirm;
        }

        #endregion

        #region Private-Methods

        private void Update(string id, A2APeerRequest request, string said, Action? saved)
        {
            ScreenOps.Run(_Context, () => _Context.Client.A2AManagement.UpdatePeerAsync(id, request), _ =>
            {
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, said);
                saved?.Invoke();
            }, "The change could not be saved.");
        }

        // Stays open until the person closes it: the server never shows the credential again.
        private void ShowCredential(A2APeerRegistration registered)
        {
            string text = _Context.Loc.T("Give this credential to {{name}} over a safe channel. It is not shown again. Press y to copy it.", LocalizationArgs.Of("name", registered.Peer.Name)) + "\n\n" + registered.Credential;
            ScreenOps.ShowViewer(_Context, "Credential of the peer", new JsonOrTextViewer(text), registered.Credential, "Credential");
        }

        private static int? Number(string text, int max)
        {
            return Int32.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int value) && value >= 1 && value <= max ? value : null;
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        #endregion
    }
}
