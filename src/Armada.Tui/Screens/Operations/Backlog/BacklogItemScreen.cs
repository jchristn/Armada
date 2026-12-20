namespace Armada.Tui.Screens.Operations
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Localization;
    using Armada.Client.Socket;
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;
    using TUIKit.Input;

    /// <summary>
    /// Backlog item (W3.6, <c>/backlog/:id</c>, <c>/objectives/:id</c>, and <c>/backlog/new</c>), the dashboard's
    /// ObjectiveDetail page: header actions (View JSON, History, Refresh GitHub, Plan This, Open In Dispatch,
    /// Draft Release, Duplicate, Delete), the full edit form (every field, long text in <c>$EDITOR</c> with
    /// <c>Ctrl+E</c>, Save and Back with dirty tracking), an overview with the info cards, readiness notes, and the
    /// GitHub source, the linked records (fleets, vessels, conversations, voyages, missions, checks,
    /// releases, deployments, incidents; <c>Enter</c> opens). Plan This opens a conversation on the item's vessel. Live on
    /// <c>objective.changed</c> and <c>captain.changed</c>. Not thread-safe.
    /// </summary>
    public class BacklogItemScreen : OpsDetailScreen
    {
        #region Public-Members

        /// <summary>
        /// True for <c>/backlog/new</c>.
        /// </summary>
        public bool CreateMode { get; }

        /// <summary>
        /// The loaded item, or null.
        /// </summary>
        public Objective? Item { get; private set; } = null;

        /// <summary>
        /// The edit form.
        /// </summary>
        public FormView Form { get; } = new FormView();

        /// <summary>
        /// Title field.
        /// </summary>
        public InputField TitleField { get; } = new InputField();

        /// <summary>
        /// Primary vessel field.
        /// </summary>
        public SelectField<string> VesselField { get; }

        /// <summary>
        /// Description field.
        /// </summary>
        public OpsTextArea DescriptionField { get; } = new OpsTextArea();

        /// <summary>
        /// Links grid.
        /// </summary>
        public ArmadaGrid<BacklogLink> Links { get; } = new ArmadaGrid<BacklogLink>(l => l.Key);

        /// <summary>
        /// True for tenant and global admins.
        /// </summary>
        public bool CanManage
        {
            get { return IsTenantAdmin; }
        }

        #endregion

        #region Private-Members

        private readonly string _Id;
        private readonly SelectField<string> _Status;
        private readonly InputField _Owner = new InputField();
        private readonly OpsTextArea _Tags = new OpsTextArea();
        private readonly OpsTextArea _RefinementSummary = new OpsTextArea();
        private readonly OpsTextArea _Acceptance = new OpsTextArea();
        private readonly OpsTextArea _NonGoals = new OpsTextArea();
        private readonly OpsTextArea _Rollout = new OpsTextArea();
        private readonly OpsTextArea _Evidence = new OpsTextArea();
        private readonly SelectField<string> _Kind;
        private readonly InputField _Category = new InputField();
        private readonly SelectField<string> _Priority;
        private readonly SelectField<string> _BacklogState;
        private readonly SelectField<string> _Effort;
        private readonly InputField _Rank = new InputField();
        private readonly InputField _TargetVersion = new InputField();
        private readonly DateField _Due = new DateField();
        private readonly SelectField<string> _Parent;
        private readonly SelectField<string> _Pipeline;
        private readonly MultiSelectField<string> _BlockedBy = new MultiSelectField<string>();
        private readonly OpsTextArea _Playbooks = new OpsTextArea();
        private readonly OpsDocumentView _Overview = new OpsDocumentView();
        private bool _Busy = false;
        private List<Objective> _Available = new List<Objective>();
        private List<string> _VesselIds = new List<string>();
        private List<string> _FleetIds = new List<string>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public BacklogItemScreen(RouteMatch route, TuiContext context)
            : base(route, context, "BacklogItemScreen", "Backlog Item")
        {
            _Id = route.Param("id") ?? "";
            CreateMode = _Id == "new";
            VesselField = NewSelect("Vessel", new List<SelectOption<string>> { new SelectOption<string>("", Tr("No vessel selected")) });
            _Status = NewSelect("Status", Values(BacklogLogic.Statuses));
            _Kind = NewSelect("Kind", Values(BacklogLogic.Kinds));
            _Priority = NewSelect("Priority", Values(BacklogLogic.Priorities));
            _BacklogState = NewSelect("Backlog State", Values(BacklogLogic.BacklogStates));
            _Effort = NewSelect("Effort", Values(BacklogLogic.Efforts));
            _Parent = NewSelect("Parent Objective", new List<SelectOption<string>> { new SelectOption<string>("", Tr("No parent objective")) });
            _Pipeline = NewSelect("Suggested Pipeline", new List<SelectOption<string>> { new SelectOption<string>("", Tr("None")) });
            _BlockedBy.ModalHost = context.Modals;
            _BlockedBy.PickerTitle = "Blocked By Objectives";
            _BlockedBy.Placeholder = "None";

            BuildForm();
            Heading = CreateMode ? Tr("Create Backlog Item") : null;
            AddPanel("item", "Backlog Item", Form);
            if (!CreateMode)
            {
                _Overview.Builder = BuildOverview;
                AddPanel("overview", "Overview", _Overview);
                BuildLinks();
                AddPanel("links", "Links", Links);
            }

            BuildActions();
            Reference.Changed += (s, name) => ReferenceArrived(name);
            Reference.Ensure("vessels", "fleets", "captains", "pipelines");
            Subscribe("objective.changed", OnObjectiveChanged);
            Subscribe("captain.changed", OnCaptainChanged);
            LoadAvailable();
            Load();
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override int DefaultRefreshSeconds()
        {
            return 0;
        }

        /// <inheritdoc />
        public override void Load()
        {
            if (CreateMode)
            {
                Loaded = true;
                string? vessel = OpsHandoff.Get(Route, "vesselId");
                if (vessel != null && _VesselIds.Count == 0)
                {
                    _VesselIds = BacklogLogic.ReplacePrimary(_VesselIds, vessel);
                    SyncPrimaryVessel();
                    Form.MarkClean();
                }

                return;
            }

            Call((c, t) => c.Objectives.GetAsync(_Id, t), item =>
            {
                if (item == null)
                {
                    LoadError = Tr("Failed to load backlog item.");
                    return;
                }

                LoadError = null;
                bool first = Item == null;
                if (first || !Form.IsDirty) Hydrate(item);
                else
                {
                    Item = item;
                    _Overview.Invalidate();
                    RebuildLinks();
                }

                Loaded = true;
            }, null, ex => LoadError = String.IsNullOrEmpty(ex.Message) ? Tr("Failed to load backlog item.") : ex.Message);
        }

        /// <summary>
        /// Save the form (create or update), as the dashboard's Save Changes / Create Backlog Item.
        /// </summary>
        public void Save()
        {
            if (!CanManage)
            {
                ShowMessage(Tr("You can view backlog items, but only tenant administrators can create or change them."));
                return;
            }

            if (_Busy) return;
            if (TitleField.Value.Trim().Length == 0)
            {
                ShowMessage(Tr("Backlog item title is required."));
                return;
            }

            if (!Form.ValidateAll()) return;
            ObjectiveUpsertRequest payload = BuildPayload();
            _Busy = true;
            if (CreateMode)
            {
                Call((c, t) => c.Objectives.CreateAsync(payload, t), created =>
                {
                    _Busy = false;
                    if (created == null) return;
                    Form.MarkClean();
                    Toast(NotificationSeverityEnum.Success, Tr("Backlog item \"{{title}}\" created.", LocalizationArgs.Of("title", created.Title)));
                    Context.Navigate("/backlog/" + Uri.EscapeDataString(created.Id));
                }, null, ex => { _Busy = false; ShowMessage(String.IsNullOrEmpty(ex.Message) ? Tr("Save failed.") : ex.Message); });
                return;
            }

            Call((c, t) => c.Objectives.UpdateAsync(_Id, payload, t), updated =>
            {
                _Busy = false;
                if (updated == null) return;
                Hydrate(updated);
                Toast(NotificationSeverityEnum.Success, Tr("Backlog item \"{{title}}\" saved.", LocalizationArgs.Of("title", updated.Title)));
            }, null, ex => { _Busy = false; ShowMessage(String.IsNullOrEmpty(ex.Message) ? Tr("Save failed.") : ex.Message); });
        }

        /// <summary>
        /// Return to the backlog (asks first when there are unsaved changes).
        /// </summary>
        public void Back()
        {
            if (Form.IsDirty && CanManage)
            {
                Confirm("Discard changes", Tr("Discard unsaved changes to this backlog item?"), () => Context.Navigate("/backlog"), "Discard");
                return;
            }

            Context.Navigate("/backlog");
        }

        /// <summary>
        /// The update payload built from the form (the dashboard's <c>buildPayload</c>).
        /// </summary>
        /// <returns>Request.</returns>
        public ObjectiveUpsertRequest BuildPayload()
        {
            ObjectiveUpsertRequest r = new ObjectiveUpsertRequest();
            r.Title = Null(TitleField.Value);
            r.Description = Null(DescriptionField.Text);
            r.Status = Enum.TryParse(_Status.Value, out ObjectiveStatusEnum st) ? st : ObjectiveStatusEnum.Draft;
            r.Kind = Enum.TryParse(_Kind.Value, out ObjectiveKindEnum k) ? k : ObjectiveKindEnum.Feature;
            r.Category = Null(_Category.Value);
            r.Priority = Enum.TryParse(_Priority.Value, out ObjectivePriorityEnum p) ? p : ObjectivePriorityEnum.P2;
            r.Rank = Int32.TryParse(_Rank.Value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int rank) ? rank : (int?)null;
            r.BacklogState = Enum.TryParse(_BacklogState.Value, out ObjectiveBacklogStateEnum bs) ? bs : ObjectiveBacklogStateEnum.Inbox;
            r.Effort = Enum.TryParse(_Effort.Value, out ObjectiveEffortEnum e) ? e : ObjectiveEffortEnum.M;
            r.Owner = Null(_Owner.Value);
            r.TargetVersion = Null(_TargetVersion.Value);
            r.DueUtc = _Due.ValueUtc;
            r.ParentObjectiveId = Null(_Parent.Value);
            r.BlockedByObjectiveIds = _BlockedBy.Values.ToList();
            r.RefinementSummary = Null(_RefinementSummary.Text);
            r.SuggestedPipelineId = Null(_Pipeline.Value);
            r.SuggestedPlaybooks = BacklogLogic.ParsePlaybooks(_Playbooks.Text);
            r.Tags = BacklogLogic.ParseTags(_Tags.Text);
            r.AcceptanceCriteria = BacklogLogic.SplitList(_Acceptance.Text);
            r.NonGoals = BacklogLogic.SplitList(_NonGoals.Text);
            r.RolloutConstraints = BacklogLogic.SplitList(_Rollout.Text);
            r.EvidenceLinks = BacklogLogic.SplitList(_Evidence.Text);
            r.FleetIds = _FleetIds.ToList();
            r.VesselIds = _VesselIds.ToList();
            Objective? o = Item;
            r.ConversationIds = (o?.ConversationIds ?? new List<string>()).ToList();
            r.VoyageIds = (o?.VoyageIds ?? new List<string>()).ToList();
            r.MissionIds = (o?.MissionIds ?? new List<string>()).ToList();
            r.CheckRunIds = (o?.CheckRunIds ?? new List<string>()).ToList();
            r.ReleaseIds = (o?.ReleaseIds ?? new List<string>()).ToList();
            r.DeploymentIds = (o?.DeploymentIds ?? new List<string>()).ToList();
            r.IncidentIds = (o?.IncidentIds ?? new List<string>()).ToList();
            return r;
        }

        #endregion

        #region Private-Methods

        private static string? Null(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value!.Trim();
        }

        private static List<SelectOption<string>> Values(string[] values)
        {
            return values.Select(v => new SelectOption<string>(v, v)).ToList();
        }

        private string PrimaryVesselId()
        {
            return _VesselIds.FirstOrDefault() ?? Item?.VesselIds?.FirstOrDefault() ?? "";
        }

        private string PrimaryFleetId()
        {
            return _FleetIds.FirstOrDefault() ?? Item?.FleetIds?.FirstOrDefault() ?? "";
        }

        private int? GitHubNumber()
        {
            return Item?.SourceNumber;
        }

        private void BuildForm()
        {
            Form.Localizer = Localizer;
            Form.SaveButton.Label = CreateMode ? "Create Backlog Item" : "Save Changes";
            Form.DiscardButton.Label = "Back";
            Form.ShowButtons = true;
            Form.SaveRequested += (s, e) => Save();
            Form.DiscardRequested += (s, e) => Back();
            TitleField.Placeholder = "Add feature to improve login";
            TitleField.Validator = v => String.IsNullOrWhiteSpace(v) ? "Backlog item title is required." : null;
            _Rank.Validator = v => String.IsNullOrWhiteSpace(v) || Int32.TryParse(v.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int r) ? null : "Enter a number.";
            _Tags.Placeholder = "key:value (one per line)";
            _Playbooks.Placeholder = "playbook-id:InstructionWithReference";
            foreach (OpsTextArea area in new OpsTextArea[] { DescriptionField, _Tags, _RefinementSummary, _Acceptance, _NonGoals, _Rollout, _Evidence, _Playbooks })
            {
                area.ExternalEditor = (text, done) => EditExternally(text, done);
            }

            VesselField.ValueChanged += (s, e) =>
            {
                string next = e.NewValue ?? "";
                _VesselIds = BacklogLogic.ReplacePrimary(_VesselIds, next);
                if (next.Length == 0) _FleetIds = new List<string>();
                else
                {
                    Vessel? v = Reference.Vessels.FirstOrDefault(x => x.Id == next);
                    _FleetIds = !String.IsNullOrEmpty(v?.FleetId) ? BacklogLogic.ReplacePrimary(_FleetIds, v!.FleetId) : new List<string>();
                }
            };

            Form.AddSection("Backlog Item");
            Form.AddField("Title", TitleField);
            Form.AddField("Vessel", VesselField);
            Form.AddField("Status", _Status);
            Form.AddField("Owner", _Owner);
            Form.AddField("Description", DescriptionField, null, 5);
            Form.AddField("Tags", _Tags, "One tag per line as key:value (or just a key).", 3);
            Form.AddSection("Scope");
            Form.AddField("Refinement Summary", _RefinementSummary, null, 4);
            Form.AddField("Acceptance Criteria", _Acceptance, null, 5);
            Form.AddField("Non-Goals", _NonGoals, null, 5);
            Form.AddField("Rollout Constraints", _Rollout, null, 4);
            Form.AddField("Evidence Links", _Evidence, null, 4);
            Form.AddSection("Workflow Metadata");
            Form.AddField("Kind", _Kind);
            Form.AddField("Category", _Category);
            Form.AddField("Priority", _Priority);
            Form.AddField("Backlog State", _BacklogState);
            Form.AddField("Effort", _Effort);
            Form.AddField("Rank", _Rank);
            Form.AddField("Target Version", _TargetVersion);
            Form.AddField("Due UTC", _Due);
            Form.AddField("Parent Objective", _Parent);
            Form.AddField("Suggested Pipeline", _Pipeline);
            Form.AddField("Blocked By Objectives", _BlockedBy);
            Form.AddField("Suggested Playbooks", _Playbooks, null, 3);
            _Status.SetValue("Draft");
            _Kind.SetValue("Feature");
            _Priority.SetValue("P2");
            _BacklogState.SetValue("Inbox");
            _Effort.SetValue("M");
            VesselField.SetValue("");
            _Parent.SetValue("");
            _Pipeline.SetValue("");
            Form.MarkClean();
        }

        private void BuildLinks()
        {
            Links.MultiSelect = false;
            Links.Dispatcher = Context.Dispatcher;
            Links.ModalHost = Context.Modals;
            Links.EmptyText = "None";
            Links.AddColumn(new GridColumn<BacklogLink>("kind", "Kind", l => Tr(l.Kind)) { Width = 22 });
            Links.AddColumn(new GridColumn<BacklogLink>("name", "Name", l => l.Name) { Weight = 3 });
            Links.AddColumn(new GridColumn<BacklogLink>("id", "ID", l => l.Id) { Weight = 2 });
            Links.Activated += (s, l) => Context.Navigate(l.Route);
        }

        private void BuildActions()
        {
            bool loaded() => !CreateMode && Item != null;
            Action("save", "Save Changes", Save, null, () => CanManage);
            Action("back", "Back", Back, "b");
            Action("json", "View JSON", () => ShowJson(TitleField.Value, Item), "j", loaded, true);
            Action("history", "History", () => Context.Navigate("/history?objectiveId=" + Uri.EscapeDataString(Item!.Id)), "H", loaded, true);
            Action("refresh-github", "Refresh GitHub", RefreshGitHub, "F", () => loaded() && Item!.SourceProvider == Objective.GitHubSourceProvider && PrimaryVesselId().Length > 0 && GitHubNumber().HasValue, true);
            Action("planning", "Plan This", StartPlanning, "P", () => loaded() && PrimaryVesselId().Length > 0, true);
            Action("dispatch", "Open In Dispatch", OpenInDispatch, "D", () => loaded() && PrimaryVesselId().Length > 0, true);
            Action("release", "Draft Release", DraftRelease, "R", () => loaded() && PrimaryVesselId().Length > 0, true);
            Action("duplicate", "Duplicate|verb", Duplicate, "u", () => loaded() && CanManage, true);
            Action("delete", "Delete", Delete, "del", () => loaded() && CanManage, true, true);
        }

        private void Hydrate(Objective next)
        {
            Item = next;
            Heading = next.Title;
            Status = next.Status.ToString();
            SubtitleText = Tr(next.Kind.ToString()) + "  " + Tr(next.Priority.ToString()) + "  " + Tr(next.Effort.ToString()) + "  " + Tr(next.BacklogState.ToString()) + "   " + next.Id
                + (CanManage ? "" : "   " + Tr("You can view backlog items, but only tenant administrators can create or change them."));
            TitleField.Value = next.Title ?? "";
            DescriptionField.Text = next.Description ?? "";
            _Status.SetValue(next.Status.ToString());
            _Kind.SetValue(next.Kind.ToString());
            _Category.Value = next.Category ?? "";
            _Priority.SetValue(next.Priority.ToString());
            _Rank.Value = next.Rank.ToString(CultureInfo.InvariantCulture);
            _BacklogState.SetValue(next.BacklogState.ToString());
            _Effort.SetValue(next.Effort.ToString());
            _Owner.Value = next.Owner ?? "";
            _TargetVersion.Value = next.TargetVersion ?? "";
            _Due.SetDate(next.DueUtc.HasValue ? DateTime.SpecifyKind(next.DueUtc.Value, DateTimeKind.Utc).ToLocalTime() : (DateTime?)null);
            _RefinementSummary.Text = next.RefinementSummary ?? "";
            _Tags.Text = BacklogLogic.JoinList(next.Tags);
            _Acceptance.Text = BacklogLogic.JoinList(next.AcceptanceCriteria);
            _NonGoals.Text = BacklogLogic.JoinList(next.NonGoals);
            _Rollout.Text = BacklogLogic.JoinList(next.RolloutConstraints);
            _Evidence.Text = BacklogLogic.JoinList(next.EvidenceLinks);
            _Playbooks.Text = BacklogLogic.JoinPlaybooks(next.SuggestedPlaybooks);
            _VesselIds = (next.VesselIds ?? new List<string>()).ToList();
            _FleetIds = (next.FleetIds ?? new List<string>()).ToList();
            RebuildObjectiveOptions();
            _Parent.SetValue(next.ParentObjectiveId ?? "");
            _BlockedBy.SetValues(next.BlockedByObjectiveIds ?? new List<string>(), false);
            RebuildPipelineOptions();
            _Pipeline.SetValue(next.SuggestedPipelineId ?? "");
            SyncPrimaryVessel();
            Form.MarkClean();
            _Overview.Invalidate();
            RebuildLinks();
        }

        private void SyncPrimaryVessel()
        {
            List<string> keep = _VesselIds.ToList();
            List<string> keepFleets = _FleetIds.ToList();
            RebuildVesselOptions();
            string primary = keep.FirstOrDefault() ?? "";
            if (primary.Length > 0 && !VesselField.Options.Any(o => o.Value == primary)) VesselField.Options.Add(new SelectOption<string>(primary, primary));
            VesselField.SetValue(primary);
            _VesselIds = keep;
            _FleetIds = keepFleets;
            if (CreateMode && _FleetIds.Count == 0 && primary.Length > 0)
            {
                Vessel? v = Reference.Vessels.FirstOrDefault(x => x.Id == primary);
                if (!String.IsNullOrEmpty(v?.FleetId)) _FleetIds = new List<string> { v!.FleetId! };
            }
        }

        private void RebuildVesselOptions()
        {
            List<SelectOption<string>> options = new List<SelectOption<string>> { new SelectOption<string>("", Tr("No vessel selected")) };
            options.AddRange(Reference.Vessels.Select(v => new SelectOption<string>(v.Id, String.IsNullOrEmpty(v.FleetId) ? v.Name : v.Name + " (" + Reference.FleetName(v.FleetId) + ")")));
            VesselField.Options = options;
        }

        private void RebuildPipelineOptions()
        {
            string? current = _Pipeline.Value;
            _Pipeline.Options = Reference.PipelineOptions("None");
            if (current != null) _Pipeline.SetValue(current);
        }

        private void RebuildObjectiveOptions()
        {
            string self = Item?.Id ?? "";
            List<Objective> selectable = _Available.Where(o => o.Id != self).OrderBy(o => o.Rank).ThenBy(o => o.Title, StringComparer.Ordinal).ToList();
            string? parent = _Parent.Value ?? Item?.ParentObjectiveId;
            List<SelectOption<string>> parents = new List<SelectOption<string>> { new SelectOption<string>("", Tr("No parent objective")) };
            if (!String.IsNullOrEmpty(parent) && !selectable.Any(o => o.Id == parent))
                parents.Add(new SelectOption<string>(parent!, Tr("Unavailable backlog item ({{id}})", LocalizationArgs.Of("id", parent))));
            parents.AddRange(selectable.Select(o => new SelectOption<string>(o.Id, ObjectiveLabel(o))));
            _Parent.Options = parents;
            if (parent != null) _Parent.SetValue(parent);
            List<string> blocked = _BlockedBy.Values.Count > 0 ? _BlockedBy.Values.ToList() : (Item?.BlockedByObjectiveIds ?? new List<string>()).ToList();
            List<SelectOption<string>> blockers = blocked.Where(b => !selectable.Any(o => o.Id == b))
                .Select(b => new SelectOption<string>(b, Tr("Unavailable backlog item ({{id}})", LocalizationArgs.Of("id", b)))).ToList();
            blockers.AddRange(selectable.Select(o => new SelectOption<string>(o.Id, ObjectiveLabel(o))));
            _BlockedBy.Options = blockers;
            _BlockedBy.SetValues(blocked, false);
        }

        private string ObjectiveLabel(Objective o)
        {
            string vessel = o.VesselIds?.FirstOrDefault() ?? "";
            return vessel.Length > 0 ? o.Title + " - " + Reference.VesselName(vessel) + " (" + o.Id + ")" : o.Title + " (" + o.Id + ")";
        }

        private void ReferenceArrived(string name)
        {
            bool dirty = Form.IsDirty;
            if (name == "vessels" || name == "fleets")
            {
                SyncPrimaryVessel();
                RebuildLinks();
            }
            else if (name == "pipelines")
            {
                RebuildPipelineOptions();
            }

            if (!dirty) Form.MarkClean();
            _Overview.Invalidate();
        }

        private void LoadAvailable()
        {
            ObjectiveQuery q = new ObjectiveQuery();
            q.MaxResults = 1000;
            Call((c, t) => ArmadaPaging.ReadWholeAsync(q, c.Objectives.ListAsync, t), result =>
            {
                bool dirty = Form.IsDirty;
                _Available = result?.Objects ?? new List<Objective>();
                RebuildObjectiveOptions();
                if (!dirty) Form.MarkClean();
            }, null, ex => { });
        }

        private void RebuildLinks()
        {
            Objective? o = Item;
            List<BacklogLink> rows = new List<BacklogLink>();
            if (o != null)
            {
                foreach (string id in _FleetIds) rows.Add(new BacklogLink("Linked Fleets", id, Reference.FleetName(id), "/fleets/" + Uri.EscapeDataString(id)));
                foreach (string id in _VesselIds) rows.Add(new BacklogLink("Linked Vessels", id, Reference.VesselName(id), "/vessels/" + Uri.EscapeDataString(id)));
                Add(rows, "Conversations", o.ConversationIds, id => "/conversations/" + Uri.EscapeDataString(id));
                Add(rows, "Voyages", o.VoyageIds, id => "/voyages/" + Uri.EscapeDataString(id));
                Add(rows, "Missions", o.MissionIds, id => "/missions/" + Uri.EscapeDataString(id));
                Add(rows, "Checks", o.CheckRunIds, id => "/checks/" + Uri.EscapeDataString(id));
                Add(rows, "Releases", o.ReleaseIds, id => "/releases/" + Uri.EscapeDataString(id));
                Add(rows, "Deployments", o.DeploymentIds, id => "/deployments/" + Uri.EscapeDataString(id));
                Add(rows, "Incidents", o.IncidentIds, id => "/incidents/" + Uri.EscapeDataString(id));
            }

            Links.SetLocalRows(rows);
        }

        private static void Add(List<BacklogLink> rows, string kind, List<string>? ids, Func<string, string> route)
        {
            foreach (string id in ids ?? new List<string>()) rows.Add(new BacklogLink(kind, id, id, route(id)));
        }

        private OpsDocument BuildOverview(OpsDocument doc)
        {
            Objective? o = Item;
            if (o == null) return doc;
            DateTime now = Context.Clock.UtcNow;
            if (!CanManage) doc.Note("You can view backlog items, but only tenant administrators can create or change them.", Theme.Warning);
            doc.Section("Overview");
            doc.Field("Rank", o.Rank.ToString(CultureInfo.InvariantCulture));
            doc.Field("Owner", String.IsNullOrEmpty(o.Owner) ? Tr("Unassigned") : o.Owner);
            doc.Field("Linked Releases", (o.ReleaseIds?.Count ?? 0).ToString(CultureInfo.InvariantCulture));
            doc.Field("Linked Incidents", (o.IncidentIds?.Count ?? 0).ToString(CultureInfo.InvariantCulture));
            doc.Time("Last Updated", o.LastUpdateUtc, now);
            doc.Blank();
            string primary = PrimaryVesselId();
            if (primary.Length > 0)
                doc.Add(TUIKit.StyledText.From(Tr("Primary vessel {{vessel}} is linked, so planning, dispatch, and release drafting can start from this backlog item.", LocalizationArgs.Of("vessel", Reference.VesselName(primary))), Theme.Success));
            else
                doc.Note("This backlog item can be refined now, but it still needs a vessel before repository-aware planning or dispatch can start.", Theme.Warning);
            if (o.SourceProvider == Objective.GitHubSourceProvider)
            {
                doc.Section("GitHub Source", "  " + (String.IsNullOrEmpty(o.SourceType) ? Tr("Unknown source") : o.SourceType));
                doc.Field("Provider", o.SourceProvider);
                doc.Field("Source", o.SourceId);
                doc.Field("Last Source Update", o.SourceUpdatedUtc.HasValue ? Context.Loc.FormatDateTime(o.SourceUpdatedUtc.Value) : "-");
                doc.Field("Source Link", o.SourceUrl, Theme.Link);
            }

            return doc;
        }

        private static void List(OpsDocument doc, string title, List<string>? items)
        {
            doc.Section(title);
            foreach (string item in items ?? new List<string>()) doc.Text("- " + item);
        }

        private void OnObjectiveChanged(ArmadaSocketMessage message)
        {
            Objective? payload = message.GetData<Objective>();
            if (payload == null || Item == null || payload.Id != Item.Id) return;
            if (!Form.IsDirty) Hydrate(payload);
            else
            {
                Item = payload;
                _Overview.Invalidate();
                RebuildLinks();
            }
        }

        private void OnCaptainChanged(ArmadaSocketMessage message)
        {
            EntityChangedEvent? payload = message.GetData<EntityChangedEvent>();
            if (payload == null || String.IsNullOrEmpty(payload.Id) || String.IsNullOrEmpty(payload.State)) return;
            CaptainStateEnum? typed = payload.CaptainState;
            if (typed == null) return;
            CaptainStateEnum state = typed.Value;
            foreach (Captain c in Reference.Captains.Where(c => c.Id == payload.Id))
            {
                c.State = state;
                if (!String.IsNullOrEmpty(payload.Name)) c.Name = payload.Name!;
            }
        }

        private void RefreshGitHub()
        {
            Objective? o = Item;
            int? number = GitHubNumber();
            string vessel = PrimaryVesselId();
            if (o == null || !number.HasValue || vessel.Length == 0) return;
            GitHubObjectiveImportRequest req = new GitHubObjectiveImportRequest();
            req.ObjectiveId = o.Id;
            req.VesselId = vessel;
            req.SourceType = EnumNames.ParseOrNull<GitHubObjectiveSourceTypeEnum>(o.SourceType) ?? GitHubObjectiveSourceTypeEnum.Issue;
            req.Number = number.Value;
            Call((c, t) => c.Objectives.ImportFromGitHubAsync(req, t), refreshed =>
            {
                if (refreshed == null) return;
                Hydrate(refreshed);
                Toast(NotificationSeverityEnum.Success, Tr("Backlog item \"{{title}}\" refreshed from GitHub.", LocalizationArgs.Of("title", refreshed.Title)));
            }, null, ex => ShowMessage(String.IsNullOrEmpty(ex.Message) ? Tr("GitHub refresh failed.") : ex.Message));
        }

        private void StartPlanning()
        {
            Objective? o = Item;
            if (o == null) return;
            PlanConversation.Open(Context, o.Title + " Planning", PrimaryVesselId(), o.Id, BacklogLogic.PlanningPrompt(o));
        }

        private void OpenInDispatch()
        {
            Objective? o = Item;
            if (o == null) return;
            string? pipelineName = Reference.Pipelines.FirstOrDefault(p => p.Id == o.SuggestedPipelineId)?.Name;
            Context.Navigate(OpsHandoff.Dispatch(OpsHandoff.FromObjective, PrimaryVesselId(), pipelineName, BacklogLogic.DispatchPrompt(o), o.Title, o.Id, o.SuggestedPlaybooks));
        }

        private void DraftRelease()
        {
            Objective? o = Item;
            if (o == null) return;
            Dictionary<string, string> q = new Dictionary<string, string>(StringComparer.Ordinal);
            q["prefill"] = "1";
            q["objectiveIds"] = o.Id;
            q["vesselId"] = PrimaryVesselId();
            q["title"] = o.Title + " Release";
            if (!String.IsNullOrEmpty(o.Description)) q["summary"] = o.Description!;
            q["notes"] = BacklogLogic.ReleaseNotes(o);
            q["status"] = "Draft";
            Context.Navigate("/releases/new" + RouteMatch.BuildQuery(q));
        }

        private void Duplicate()
        {
            Objective? o = Item;
            if (o == null || !CanManage) return;
            ObjectiveUpsertRequest payload = BacklogLogic.DuplicatePayload(o);
            Call((c, t) => c.Objectives.CreateAsync(payload, t), created =>
            {
                if (created == null) return;
                Toast(NotificationSeverityEnum.Success, Tr("Backlog item \"{{title}}\" duplicated.", LocalizationArgs.Of("title", created.Title)));
                Context.Navigate("/backlog/" + Uri.EscapeDataString(created.Id));
            }, null, ex => ShowMessage(String.IsNullOrEmpty(ex.Message) ? Tr("Duplicate failed.") : ex.Message));
        }

        private void Delete()
        {
            Objective? o = Item;
            if (o == null || !CanManage) return;
            Confirm("Delete Backlog Item", Tr("Delete \"{{title}}\"? This removes the backlog item and its objective snapshot history only.", LocalizationArgs.Of("title", o.Title)), () =>
            {
                DeleteProgress.RunVoid(Context, "Deleting backlog item", t => Context.Client.Objectives.DeleteAsync(o.Id, t), () =>
                {
                    Toast(NotificationSeverityEnum.Warning, Tr("Backlog item \"{{title}}\" deleted.", LocalizationArgs.Of("title", o.Title)));
                    Form.MarkClean();
                    Context.Navigate("/backlog");
                }, "Delete failed.");
            }, "Delete");
        }

        #endregion
    }
}
