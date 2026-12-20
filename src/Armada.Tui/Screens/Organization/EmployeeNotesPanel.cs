namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// What an employee remembers: its own notes and those it reads from above, which ones are in every prompt, who wrote
    /// each and whether it came from outside. A person writes, pins and removes them. Not thread-safe; use on the UI thread.
    /// </summary>
    public class EmployeeNotesPanel
    {
        #region Public-Members

        /// <summary>
        /// Notes, pinned ones marked.
        /// </summary>
        public ArmadaGrid<Memory> Grid { get; } = new ArmadaGrid<Memory>(m => m.Id);

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;
        private Employee? _Employee = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public EmployeeNotesPanel(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            Grid.Dispatcher = context.Dispatcher;
            Grid.ModalHost = context.Modals;
            Grid.MultiSelect = false;
            Grid.EmptyText = "It remembers nothing yet. Press n to write it a note.";
            Grid.AddColumn(new GridColumn<Memory>("pinned", "Pinned", m => T(m.Pinned ? "Yes" : "-")) { Width = 8, Style = (m, t) => m.Pinned ? t.Success : t.Muted });
            Grid.AddColumn(new GridColumn<Memory>("note", "Note", m => First(String.IsNullOrWhiteSpace(m.Summary) ? m.Content : m.Summary)) { Weight = 5, MinWidth = 20, Primary = true });
            Grid.AddColumn(new GridColumn<Memory>("by", "Written by", Writer) { Weight = 2, MinWidth = 13 });
            Grid.AddColumn(new GridColumn<Memory>("from", "Comes from", m => T(Origin(m))) { Width = 14, Style = (m, t) => m.FromUntrusted ? t.Warning : t.Text });
            Grid.AddColumn(new GridColumn<Memory>("scope", "Read by", m => T(Scope(m.MemoryScope))) { Width = 14 });
            Grid.AddColumn(new GridColumn<Memory>("updated", "Changed", m => ScreenOps.Relative(_Context, m.LastUpdateUtc)) { Width = 9, Style = (m, t) => t.Muted });
            Grid.Activated += (s, m) => Read();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Who reads a note.
        /// </summary>
        /// <param name="scope">Scope.</param>
        /// <returns>English label.</returns>
        public static string Scope(MemoryScopeEnum scope)
        {
            switch (scope)
            {
                case MemoryScopeEnum.Employee: return "Itself";
                case MemoryScopeEnum.Team: return "Its team";
                case MemoryScopeEnum.Organization: return "Everybody";
                default: return scope.ToString();
            }
        }

        /// <summary>
        /// Where a note came from.
        /// </summary>
        /// <param name="note">Note.</param>
        /// <returns>English label.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="note"/> is null.</exception>
        public static string Origin(Memory note)
        {
            ArgumentNullException.ThrowIfNull(note);
            if (note.FromUntrusted) return "Outside text";
            if (note.SourceKind == MemorySourceKindEnum.Lesson) return "Lesson";
            return !String.IsNullOrEmpty(note.WrittenByEmployeeId) ? "Its work" : "A person";
        }

        /// <summary>
        /// Load the notes of an employee.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employee"/> is null.</exception>
        public void Show(Employee employee)
        {
            _Employee = employee ?? throw new ArgumentNullException(nameof(employee));
            string id = employee.Id;
            Grid.Loader = async (query, token) =>
            {
                EmployeeMemoryEnumerateRequest request = new EmployeeMemoryEnumerateRequest { Reads = true };
                request.CopyPagingFrom(query.Paging);
                EnumerationResult<Memory>? page = await _Context.Client.Memories.ListEmployeeAsync(id, request, token).ConfigureAwait(false);
                return page == null ? new GridPage<Memory>() : new GridPage<Memory>(page.Objects, page.TotalRecords);
            };
            Grid.Reload();
        }

        /// <summary>
        /// Whether the note under the cursor belongs to this employee, so that it is changed here.
        /// </summary>
        /// <returns>True when it does.</returns>
        public bool IsOwn()
        {
            return Grid.Current != null && _Employee != null && Grid.Current.EmployeeId == _Employee.Id;
        }

        /// <summary>
        /// Show the whole note under the cursor and where it came from.
        /// </summary>
        public void Read()
        {
            Memory? row = Grid.Current;
            string? owner = row?.EmployeeId ?? _Employee?.Id;
            if (row == null || owner == null) return;
            ScreenOps.Run(_Context, () => _Context.Client.Memories.GetEmployeeNoteAsync(owner, row.Id), note =>
            {
                if (note != null) ScreenOps.ShowText(_Context, "Note", Describe(note));
            }, "The details could not be loaded.");
        }

        /// <summary>
        /// Write a note, or change the one given.
        /// </summary>
        /// <param name="note">Note, or null for a new one.</param>
        /// <returns>The dialog, or null when no employee is shown.</returns>
        public FormModal? Write(Memory? note = null)
        {
            Employee? employee = _Employee;
            if (employee == null) return null;
            FormFields fields = new FormFields(_Context);
            TextAreaField content = fields.Area("Note", note?.Content, 5);
            InputField summary = fields.Line("In one line (optional)", note?.Summary);
            List<MemoryScopeEnum> scopes = new List<MemoryScopeEnum> { MemoryScopeEnum.Employee, MemoryScopeEnum.Team };
            if (String.IsNullOrEmpty(employee.ParentEmployeeId)) scopes.Add(MemoryScopeEnum.Organization);
            SelectField<string>? scope = note != null ? null : fields.Choose("Who reads it?", nameof(MemoryScopeEnum.Employee), scopes.Select(s => fields.Option(s.ToString(), Scope(s))));
            ToggleField pinned = fields.Toggle("Pinned", note?.Pinned ?? false, "It is in every prompt of those who read it");
            FormModal modal = fields.Dialog(note == null ? "New note" : "Change the note", "Save", _Context.Loc.T("{{name}} reads its notes when it works.", LocalizationArgs.Of("name", employee.Name)));
            modal.SubmitAsync = async () =>
            {
                if (String.IsNullOrWhiteSpace(content.Value)) return "Enter the note.";
                MemoryNoteRequest request = new MemoryNoteRequest { Content = content.Value.Trim(), Summary = note == null ? EntityUi.Blank(summary.Value) : summary.Value.Trim(), Pinned = pinned.Value, ExpectedVersion = note?.Version };
                if (note == null)
                {
                    request.MemoryScope = Enum.Parse<MemoryScopeEnum>(scope!.Value ?? nameof(MemoryScopeEnum.Employee));
                    await _Context.Client.Memories.CreateEmployeeNoteAsync(employee.Id, request).ConfigureAwait(false);
                }
                else
                {
                    await _Context.Client.Memories.UpdateEmployeeNoteAsync(employee.Id, note.Id, request).ConfigureAwait(false);
                }

                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "The note is stored.");
                Grid.Reload();
            });
            return modal;
        }

        /// <summary>
        /// Load the whole note under the cursor, then change it.
        /// </summary>
        public void Edit()
        {
            Memory? row = Grid.Current;
            Employee? employee = _Employee;
            if (row == null || employee == null || !IsOwn()) return;
            ScreenOps.Run(_Context, () => _Context.Client.Memories.GetEmployeeNoteAsync(employee.Id, row.Id), note => { if (note != null) Write(note); }, "The details could not be loaded.");
        }

        /// <summary>
        /// Pin the note under the cursor, or take it out of the prompts. A note from outside is pinned after a question.
        /// </summary>
        public void Pin()
        {
            Memory? note = Grid.Current;
            if (note == null || !IsOwn()) return;
            if (!note.Pinned && note.FromUntrusted)
            {
                _Context.Confirm("Pin this note?", T("It came from outside text, so anybody could have written it. Pinned, it is in every prompt, marked as untrusted.") + "\n\n" + First(note.Summary ?? note.Content), () => SetPinned(note), "Pin");
                return;
            }

            SetPinned(note);
        }

        /// <summary>
        /// Remove the note under the cursor after a question.
        /// </summary>
        public void Remove()
        {
            Memory? note = Grid.Current;
            Employee? employee = _Employee;
            if (note == null || employee == null || !IsOwn()) return;
            ConfirmDialog confirm = _Context.Confirm("Remove this note?", First(note.Summary ?? note.Content) + "\n\n" + _Context.Loc.T("{{name}} forgets it. This cannot be undone.", LocalizationArgs.Of("name", employee.Name)), () =>
                ScreenOps.RunVoid(_Context, () => _Context.Client.Memories.DeleteEmployeeNoteAsync(employee.Id, note.Id), () =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Warning, "The note is removed.");
                    Grid.Reload();
                }, "The note could not be removed."), "Remove");
            confirm.Destructive = true;
        }

        #endregion

        #region Private-Methods

        private void SetPinned(Memory note)
        {
            ScreenOps.Run(_Context, () => _Context.Client.Memories.UpdateEmployeeNoteAsync(note.EmployeeId!, note.Id, new MemoryNoteRequest { Pinned = !note.Pinned, ExpectedVersion = note.Version }), _ =>
            {
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, note.Pinned ? "The note is no longer in every prompt." : "The note is in every prompt now.");
                Grid.Reload();
            }, "The change could not be saved.");
        }

        private string Describe(Memory note)
        {
            StringBuilder text = new StringBuilder();
            Line(text, "Written by", Writer(note));
            Line(text, "Comes from", T(Origin(note)));
            if (!String.IsNullOrEmpty(note.RequestedByUserId)) Line(text, "Asked for by", _Context.Names.Person(note.RequestedByUserId));
            if (!String.IsNullOrEmpty(note.SourceDetail)) Line(text, "Source", note.SourceDetail);
            if (!String.IsNullOrEmpty(note.SourceMissionId)) Line(text, "Mission", note.SourceMissionId);
            if (!String.IsNullOrEmpty(note.LineageId)) Line(text, "Lineage", note.LineageId);
            Line(text, "Belongs to", _Context.Names.Employee(note.EmployeeId));
            Line(text, "Read by", T(Scope(note.MemoryScope)));
            Line(text, "Pinned", T(note.Pinned ? "Yes" : "No"));
            Line(text, "Changed", EntityUi.Date(_Context, note.LastUpdateUtc) + ", " + _Context.Loc.T("version {{number}}", LocalizationArgs.Of("number", note.Version.ToString(CultureInfo.InvariantCulture))));
            if (!String.IsNullOrWhiteSpace(note.Summary)) text.Append('\n').Append(note.Summary.Trim()).Append('\n');
            text.Append('\n').Append(note.Content.Trim());
            return text.ToString();
        }

        private string Writer(Memory note)
        {
            return _Context.Names.Employee(note.WrittenByEmployeeId) ?? _Context.Names.Person(note.WrittenByUserId) ?? "-";
        }

        private static string First(string? text)
        {
            return (text ?? "").Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0) ?? "-";
        }

        private void Line(StringBuilder text, string label, string? value)
        {
            text.Append(T(label)).Append(": ").Append(EntityUi.Dash(value)).Append('\n');
        }

        private string T(string text)
        {
            return _Context.Loc.T(text);
        }

        #endregion
    }
}
