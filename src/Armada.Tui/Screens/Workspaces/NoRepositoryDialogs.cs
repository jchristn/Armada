namespace Armada.Tui.Screens.Workspaces
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Dispatches work that needs no repository: a question, a report, a comparison of files. The form asks for nothing that has to
    /// do with a repository. Use on the UI loop thread.
    /// </summary>
    public class NoRepositoryDialogs
    {
        #region Public-Members

        /// <summary>
        /// Most artifacts offered to start with.
        /// </summary>
        public const int MaxSeedChoices = 100;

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
        public NoRepositoryDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The form. Opens the mission once it is dispatched.
        /// </summary>
        /// <param name="text">Text to start with.</param>
        /// <returns>The form.</returns>
        public FormModal Open(string text = "")
        {
            bool open = true;
            FormView form = new FormView();
            MultilineField what = form.AddField("What to do", new MultilineField(text ?? "") { Dispatcher = _Context.Dispatcher, WordWrap = true }, null, 5);
            what.ExternalEditor = value => _Context.External.EditTextAsync(value);
            InputField title = form.AddField("Title", new InputField { Placeholder = "Optional. The first line is used when empty" });
            SelectField<string> employee = form.AddField("Who does it", new SelectField<string>());
            employee.ModalHost = _Context.Modals;
            employee.PickerTitle = "Who does it";
            employee.Options = new List<SelectOption<string>> { new SelectOption<string>("", _Context.Loc.T("Let Armada choose")) };
            employee.SetValue("");
            SelectField<WorkspaceKindEnum> kind = form.AddField("Needs files?", new SelectField<WorkspaceKindEnum>());
            kind.ModalHost = _Context.Modals;
            kind.PickerTitle = "Needs files?";
            kind.Options = new List<SelectOption<WorkspaceKindEnum>>
            {
                new SelectOption<WorkspaceKindEnum>(WorkspaceKindEnum.Scratch, _Context.Loc.T("Yes, give it an empty directory"), _Context.Loc.T("To read and write files, such as a report from a table.")),
                new SelectOption<WorkspaceKindEnum>(WorkspaceKindEnum.None, _Context.Loc.T("No, the answer is text"), _Context.Loc.T("For a question that needs no files."))
            };
            kind.SetValue(WorkspaceKindEnum.Scratch);
            MultiSelectField<string> seeds = form.AddField("Start with files", new MultiSelectField<string>());
            seeds.ModalHost = _Context.Modals;
            seeds.PickerTitle = "Start with files";
            seeds.Placeholder = "None (optional)";
            InputField template = form.AddField("Folder template", new InputField { Placeholder = "Optional. A folder under scratch-templates" });
            CheckField persistent = form.AddField("", new CheckField("Use the directory this employee keeps between missions"));
            Action shown = () =>
            {
                bool files = kind.Value == WorkspaceKindEnum.Scratch;
                seeds.Visible = files;
                template.Visible = files;
                persistent.Visible = files && !String.IsNullOrEmpty(employee.Value);
            };
            kind.ValueChanged += (s, e) => shown();
            employee.ValueChanged += (s, e) => shown();
            shown();
            form.MarkClean();
            form.Scope.FocusFirst();
            Mission? created = null;
            FormModal modal = new FormModal("Work without a repository", form, _Context, "Dispatch")
            {
                Intro = _Context.Loc.T("For a question, a report or a comparison. Nothing is committed or landed, and the answer comes back as an artifact.")
            };
            modal.SubmitAsync = async () =>
            {
                string description = what.Value.Trim();
                if (description.Length == 0) return "Say what should be done.";
                Mission mission = new Mission(title.Value.Trim().Length > 0 ? title.Value.Trim() : FirstLine(description), description) { WorkspaceKind = kind.Value };
                if (!String.IsNullOrEmpty(employee.Value))
                {
                    mission.EmployeeId = employee.Value;
                    mission.EmployeeName = employee.Selected?.Label;
                }

                if (kind.Value == WorkspaceKindEnum.Scratch && (seeds.Values.Count > 0 || template.Value.Trim().Length > 0 || (persistent.Visible && persistent.Value)))
                    mission.Workspace = new ScratchWorkspaceRequest { SeedArtifactIds = seeds.Values.ToList(), Template = template.Value.Trim().Length > 0 ? template.Value.Trim() : null, Persistent = persistent.Visible && persistent.Value };
                created = await _Context.Client.Missions.CreateAsync(mission).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                open = false;
                if (!(result is bool ok) || !ok || created == null) return;
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "Dispatched. The answer will be on this page.");
                _Context.Navigate("/missions/" + Uri.EscapeDataString(created.Id));
            });
            ScreenOps.Quiet(_Context, () => EntityLookups.EmployeesAsync(_Context.Client), everyone =>
            {
                if (!open) return;
                employee.Options = new List<SelectOption<string>> { employee.Options[0] };
                employee.Options.AddRange(everyone.Where(e => e.Status == EmployeeStatusEnum.Active && e.RuntimeKind != EmployeeRuntimeKindEnum.Remote).OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(e => new SelectOption<string>(e.Id, e.Name, DutyText.Names(e.Duties, _Context.Loc.T))));
            });
            ScreenOps.Quiet(_Context, () => _Context.Client.Artifacts.EnumerateAsync(new EnumerationQuery { MaxResults = MaxSeedChoices }), page =>
            {
                if (open && page != null) seeds.Options = page.Objects.Select(a => new SelectOption<string>(a.Id, ArtifactWords.Printable(a.Name), ArtifactWords.Line(_Context, a))).ToList();
            });
            return modal;
        }

        #endregion

        #region Private-Methods

        private static string FirstLine(string text)
        {
            string line = text.Split('\n')[0].Trim();
            return line.Length <= 100 ? line : line.Substring(0, 97) + "...";
        }

        #endregion
    }
}
