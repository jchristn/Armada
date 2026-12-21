namespace Armada.Tui.Screens.Configuration
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Pipeline forms shared by the Pipelines tab and the pipeline detail screen (dashboard <c>Pipelines.tsx</c> and
    /// <c>PipelineDetail.tsx</c>): the create/edit modal with its stage list (employee, optional, review gate, on deny,
    /// description; add, edit, remove, and reorder with <c>Alt+Up</c>/<c>Alt+Down</c>), Duplicate, and the Run Pipeline
    /// modal that launches a voyage. Use on the UI loop thread.
    /// </summary>
    public static class PipelineForms
    {
        #region Public-Methods

        /// <summary>
        /// Load employees and open the create (null) or edit form.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="existing">Pipeline to edit, or null to create.</param>
        /// <param name="detailMode">Detail edit (description and stages only), as on the pipeline page.</param>
        /// <param name="onSaved">Runs on the UI loop with the pipeline name after a save.</param>
        public static void Open(TuiContext context, Pipeline? existing, bool detailMode, Action<string> onSaved)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            EntityUi.Run(context, ct => EntityLookups.EmployeesAsync(context.Client, ct), employees => Show(context, existing, detailMode, employees, onSaved), "Failed to load pipelines.");
        }

        /// <summary>
        /// Open the create or edit form with employees loaded.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="existing">Pipeline to edit, or null.</param>
        /// <param name="detailMode">Detail edit.</param>
        /// <param name="employees">Employees.</param>
        /// <param name="onSaved">Saved callback.</param>
        /// <returns>The dialog.</returns>
        public static Modals.FormDialog Show(TuiContext context, Pipeline? existing, bool detailMode, List<Employee> employees, Action<string> onSaved)
        {
            EntityForm form = new EntityForm(context);
            InputField? name = null;
            if (existing == null) name = form.Text("Name", "", "", true);
            TextAreaField description = form.Area("Description", existing?.Description, 3);
            SelectField<string>? scope = null;
            if (!detailMode) scope = form.Scope(existing?.Scope ?? ScopeRules.ResolveCreateScope(context.Session, null));
            JudgeStrengthPolicyEnum judgeDefault = existing != null ? (existing.JudgeStrength ?? JudgeStrengthPolicyEnum.Off) : JudgeStrengthPolicyEnum.Wait;
            SelectField<string> judge = form.Select("Judge strength", JudgeStrengthOptions(context), judgeDefault.ToString(), null, true,
                "When the only captain free to review is not stronger than the one that did the work: Off reviews anyway, Wait blocks until a stronger one is available, Proceed and flag reviews and flags the result");
            InputField sliceCap = form.Number(SliceCapLabel, existing?.MaxArchitectSlices, Pipeline.MinMaxArchitectSlices, Pipeline.MaxMaxArchitectSlices, false, SliceCapHint);
            InputField parallelSlices = form.Number(ParallelSlicesLabel, existing?.MaxParallelSlices, Pipeline.MinMaxParallelSlices, Pipeline.MaxMaxParallelSlices, false, ParallelSlicesHint);
            List<PipelineStage> stages = existing != null ? existing.Stages.OrderBy(s => s.Order).Select(CopyStage).ToList() : new List<PipelineStage>();
            RecordListField<PipelineStage> stageList = form.List<PipelineStage>("Stages", s => Describe(context, s), stages, 7, "a adds a stage; Enter edits; Del removes; Alt+Up/Down reorders.");
            stageList.Fingerprint = s => s.EmployeeName + "|" + s.IsOptional + "|" + s.RequiresReview + "|" + s.ReviewDenyAction + "|" + s.Description + "|" + s.FirstResponseTimeoutMs + "|" + s.StageBudgetMinutes + "|" + s.OverrunAction;
            stageList.EmptyText = "No stages defined.";
            stageList.Editor = (stage, done) => EditStage(context, stage, employees, done);
            form.MarkClean();
            string savedName = existing?.Name ?? "";
            string title = existing != null ? "Edit Pipeline" : "Create Pipeline";
            return EntityUi.ShowForm(context, title, form, "Save", async ct =>
            {
                List<PipelineStage> payloadStages = new List<PipelineStage>();
                int order = 1;
                foreach (PipelineStage s in stageList.Items.Where(x => !String.IsNullOrWhiteSpace(x.EmployeeName)))
                {
                    PipelineStage copy = CopyStage(s);
                    copy.Order = order++;
                    payloadStages.Add(copy);
                }

                Pipeline body = new Pipeline();
                body.Name = existing != null ? existing.Name : name!.Value.Trim();
                body.Description = EntityUi.Blank(description.Value);
                body.Stages = payloadStages;
                body.JudgeStrength = EntityForm.EnumValue(judge, judgeDefault);
                body.MaxArchitectSlices = EntityForm.IntValue(sliceCap);
                body.MaxParallelSlices = EntityForm.IntValue(parallelSlices);
                if (existing != null)
                {
                    body.Id = existing.Id;
                    body.Scope = scope != null ? EntityForm.EnumValue(scope, existing.Scope) : existing.Scope;
                    body.TenantId = existing.TenantId;
                    body.UserId = existing.UserId;
                    body.IsBuiltIn = existing.IsBuiltIn;
                    body.Active = existing.Active;
                    await context.Client.Pipelines.UpdateAsync(existing.Name, body, ct).ConfigureAwait(false);
                }
                else
                {
                    body.Scope = ScopeRules.ResolveCreateScope(context.Session, scope != null ? EntityForm.EnumValue(scope, ScopeEnum.TenantWide) : (ScopeEnum?)null);
                    await context.Client.Pipelines.CreateAsync(body, ct).ConfigureAwait(false);
                }

                savedName = body.Name;
                return null;
            }, () =>
            {
                string text = existing != null
                    ? EntityUi.T(context, "Pipeline \"{{name}}\" saved.", "name", savedName)
                    : EntityUi.T(context, "Pipeline \"{{name}}\" created.", "name", savedName);
                EntityUi.Toast(context, NotificationSeverityEnum.Success, text);
                onSaved?.Invoke(savedName);
            });
        }

        /// <summary>
        /// Open the stage editor (employee, optional, review gate, on deny, description).
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="stage">Stage to edit, or null to add.</param>
        /// <param name="employees">Employees.</param>
        /// <param name="done">Receives the edited stage.</param>
        /// <returns>The dialog.</returns>
        public static Modals.FormDialog EditStage(TuiContext context, PipelineStage? stage, List<Employee> employees, Action<PipelineStage> done)
        {
            EntityForm form = new EntityForm(context);
            SelectField<string> employee = EmployeeForms.RequiredSelect(form, "Employee", EntityLookups.Options(employees, p => p.Name, p => p.Name), stage?.EmployeeName, "Select employee...");
            CheckField optional = form.Check("Optional", stage?.IsOptional ?? false);
            CheckField review = form.Check("Review gate", stage?.RequiresReview ?? false);
            List<SelectOption<string>> denyOptions = new List<SelectOption<string>>
            {
                new SelectOption<string>(ReviewDenyActionEnum.RetryStage.ToString(), context.Loc.T("Retry stage")),
                new SelectOption<string>(ReviewDenyActionEnum.FailPipeline.ToString(), context.Loc.T("Fail pipeline"))
            };
            SelectField<string> deny = form.Select("On Deny", denyOptions, (stage?.ReviewDenyAction ?? ReviewDenyActionEnum.RetryStage).ToString(), null, true, "Action to take if the review gate is denied");
            TextAreaField description = form.Area("Description", stage?.Description, 3);
            CaptainTargetSelector target = new CaptainTargetSelector(context, null, false);
            target.AddTo(form.View, "Captain Target", "Pin this stage to a captain, a login or a runtime. A mission target or a voyage assignment wins over it; Default routing uses the employee.");
            target.SetTarget(stage?.CaptainTarget);
            target.LoadCaptains();
            target.LoadLogins();
            StageTimeInputs stageTime = new StageTimeInputs(context, stage?.FirstResponseTimeoutMs, stage?.StageBudgetMinutes, stage?.OverrunAction);
            form.View.AddField(StageTimeInputs.FirstResponseLabel, stageTime.FirstResponse, StageTimeInputs.FirstResponseHint);
            form.View.AddField(StageTimeInputs.BudgetLabel, stageTime.Budget, StageTimeInputs.BudgetHint);
            form.View.AddField(StageTimeInputs.ActionLabel, stageTime.Action, StageTimeInputs.ActionHint);
            form.MarkClean();
            PipelineStage? result = null;
            return EntityUi.ShowForm(context, stage == null ? "Add Stage" : "Edit Stage", form, "Save", ct =>
            {
                PipelineStage s = stage != null ? CopyStage(stage) : new PipelineStage();
                if (!String.Equals(s.EmployeeName, employee.Value, StringComparison.Ordinal))
                {
                    // The id and the duty belong to the employee the stage had.
                    s.EmployeeName = employee.Value ?? "";
                    s.EmployeeId = employees.FirstOrDefault(e => e.Name == employee.Value)?.Id;
                    s.Duty = null;
                }

                s.IsOptional = optional.Value;
                s.RequiresReview = review.Value;
                s.ReviewDenyAction = EntityForm.EnumValue(deny, ReviewDenyActionEnum.RetryStage);
                s.Description = EntityUi.Blank(description.Value);
                string? targetError = target.Validate();
                if (targetError != null) return Task.FromResult<string?>(targetError);
                s.CaptainTarget = target.Build();
                s.FirstResponseTimeoutMs = stageTime.FirstResponseTimeoutMs;
                s.StageBudgetMinutes = stageTime.StageBudgetMinutes;
                s.OverrunAction = stageTime.OverrunAction;
                result = s;
                return Task.FromResult<string?>(null);
            }, () =>
            {
                if (result != null) done(result);
            });
        }

        /// <summary>
        /// Duplicate a pipeline ("Name (Copy)") and open the copy.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="pipeline">Pipeline.</param>
        public static void Duplicate(TuiContext context, Pipeline pipeline)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (pipeline == null) throw new ArgumentNullException(nameof(pipeline));
            EntityUi.Run<Pipeline?>(context, ct =>
            {
                Pipeline body = new Pipeline();
                body.Name = EmployeeForms.DuplicateName(pipeline.Name);
                body.Description = pipeline.Description;
                body.JudgeStrength = pipeline.JudgeStrength;
                body.MaxArchitectSlices = pipeline.MaxArchitectSlices;
                body.MaxParallelSlices = pipeline.MaxParallelSlices;
                int order = 1;
                body.Stages = pipeline.Stages.OrderBy(s => s.Order).Select(s =>
                {
                    PipelineStage copy = new PipelineStage();
                    copy.EmployeeName = s.EmployeeName;
                    copy.EmployeeId = s.EmployeeId;
                    copy.Duty = s.Duty;
                    copy.IsOptional = s.IsOptional;
                    copy.Description = s.Description;
                    copy.RequiresReview = s.RequiresReview;
                    copy.ReviewDenyAction = s.ReviewDenyAction;
                    copy.CaptainTarget = s.CaptainTarget?.Copy();
                    copy.FirstResponseTimeoutMs = s.FirstResponseTimeoutMs;
                    copy.StageBudgetMinutes = s.StageBudgetMinutes;
                    copy.OverrunAction = s.OverrunAction;
                    copy.Order = order++;
                    return copy;
                }).ToList();
                return context.Client.Pipelines.CreateAsync(body, ct);
            }, created =>
            {
                if (created == null) return;
                EntityUi.Toast(context, NotificationSeverityEnum.Success, EntityUi.T(context, "Pipeline \"{{name}}\" duplicated.", "name", created.Name));
                context.Navigate("/pipelines/" + Uri.EscapeDataString(created.Name));
            }, "Duplicate failed.");
        }

        /// <summary>
        /// Open the Run Pipeline modal (vessel, title, objective) and launch a voyage.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="pipeline">Pipeline.</param>
        /// <param name="vessels">Vessels.</param>
        /// <returns>The dialog.</returns>
        public static Modals.FormDialog Run(TuiContext context, Pipeline pipeline, List<Vessel> vessels)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (pipeline == null) throw new ArgumentNullException(nameof(pipeline));
            EntityForm form = new EntityForm(context);
            form.Section("Dispatch a voyage that runs this pipeline's stages against a vessel.");
            SelectField<string> vessel = EmployeeForms.RequiredSelect(form, "Vessel", EntityLookups.Options(vessels, v => v.Id, v => v.Name), vessels.FirstOrDefault()?.Id, "Select a vessel...");
            InputField title = form.Text("Title", EntityUi.T(context, "Run: {{name}}", "name", pipeline.Name), "", true);
            TextAreaField objective = form.Area("Objective / Description", "", 4);
            form.MarkClean();
            Voyage? voyage = null;
            return EntityUi.ShowForm(context, "Run Pipeline", form, "Launch Voyage", async ct =>
            {
                string vesselId = vessel.Value ?? "";
                string runTitle = String.IsNullOrWhiteSpace(title.Value) ? EntityUi.T(context, "Run: {{name}}", "name", pipeline.Name) : title.Value.Trim();
                VoyageCreateRequest request = new VoyageCreateRequest();
                request.Title = runTitle;
                request.VesselId = vesselId;
                request.Pipeline = pipeline.Name;
                DispatchRequest mission = new DispatchRequest();
                mission.VesselId = vesselId;
                mission.Title = String.IsNullOrWhiteSpace(title.Value) ? pipeline.Name : title.Value.Trim();
                mission.Description = EntityUi.Blank(objective.Value);
                request.Missions.Add(mission);
                voyage = await context.Client.Voyages.CreateAsync(request, ct).ConfigureAwait(false);
                return null;
            }, () =>
            {
                EntityUi.Toast(context, NotificationSeverityEnum.Success, context.Loc.T("Voyage launched."));
                if (voyage != null) context.Navigate("/voyages/" + voyage.Id);
            });
        }

        /// <summary>
        /// One-line stage summary for lists.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="stage">Stage.</param>
        /// <returns>Text.</returns>
        public static string Describe(TuiContext context, PipelineStage stage)
        {
            List<string> parts = new List<string> { String.IsNullOrEmpty(stage.EmployeeName) ? context.Loc.T("(unset)") : stage.EmployeeName };
            if (stage.Duty.HasValue) parts.Add("[" + context.Loc.T("Duty") + ": " + DutyText.Name(stage.Duty.Value, context.Loc.T) + "]");
            if (stage.IsOptional) parts.Add("[" + context.Loc.T("Optional") + "]");
            if (stage.RequiresReview) parts.Add("[" + context.Loc.T("Review gate") + ": " + DenyLabel(context, stage.ReviewDenyAction) + "]");
            if (stage.CaptainTarget != null) parts.Add("[" + context.Loc.T("Target") + ": " + CaptainTargetText.Describe(context.Loc, stage.CaptainTarget) + "]");
            if (!String.IsNullOrEmpty(stage.Description)) parts.Add("- " + stage.Description);
            return String.Join(" ", parts);
        }

        /// <summary>
        /// The dashboard's stage chain ("Worker [review] -> Judge").
        /// </summary>
        /// <param name="stages">Stages.</param>
        /// <returns>Text.</returns>
        public static string Chain(IEnumerable<PipelineStage>? stages)
        {
            List<PipelineStage> list = stages != null ? stages.OrderBy(s => s.Order).ToList() : new List<PipelineStage>();
            if (list.Count == 0) return "-";
            return String.Join(" -> ", list.Select(s => s.EmployeeName + (s.RequiresReview ? " [review]" : "")));
        }

        /// <summary>
        /// Label of a deny action.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="action">Action.</param>
        /// <returns>Translated label.</returns>
        public static string DenyLabel(TuiContext context, ReviewDenyActionEnum action)
        {
            return context.Loc.T(action == ReviewDenyActionEnum.FailPipeline ? "Fail pipeline" : "Retry stage");
        }

        /// <summary>English label of the Architect slice cap field (R17-5.2).</summary>
        public const string SliceCapLabel = "Plan slice cap";

        /// <summary>English hint of the Architect slice cap field.</summary>
        public const string SliceCapHint = "Most slices the plan may have. Blank uses the size probe (1, 2 or 4 for a Small, Medium or Large request); 0 allows any number.";

        /// <summary>
        /// Translated text of a pipeline's Architect slice cap (R17-5.2).
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="maxArchitectSlices">Stored cap, or null.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when context is null.</exception>
        public static string SliceCapText(TuiContext context, int? maxArchitectSlices)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (!maxArchitectSlices.HasValue) return context.Loc.T("Size probe decides");
            if (maxArchitectSlices.Value == 0) return context.Loc.T("Unlimited");
            return maxArchitectSlices.Value == 1 ? context.Loc.T("1 slice")
                : context.Loc.T("{{count}} slices", new Dictionary<string, object?> { { "count", maxArchitectSlices.Value } });
        }

        /// <summary>English label of the parallel slice limit field (R17-5.14).</summary>
        public const string ParallelSlicesLabel = "Parallel slices";

        /// <summary>English hint of the parallel slice limit field.</summary>
        public const string ParallelSlicesHint = "Most slices of one plan that run at once, when they do not overlap. Blank uses the server setting (default 2); 0 is no slice limit; 1 runs them one at a time.";

        /// <summary>
        /// Translated text of a pipeline's parallel slice limit (R17-5.14).
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="maxParallelSlices">Stored limit, or null.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when context is null.</exception>
        public static string ParallelSlicesText(TuiContext context, int? maxParallelSlices)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (!maxParallelSlices.HasValue) return context.Loc.T("Server setting");
            if (maxParallelSlices.Value == 0) return context.Loc.T("No slice limit");
            return maxParallelSlices.Value == 1 ? context.Loc.T("One at a time")
                : context.Loc.T("{{count}} at once", new Dictionary<string, object?> { { "count", maxParallelSlices.Value } });
        }

        /// <summary>
        /// Options for the Judge strength rule.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <returns>Off, Wait and Proceed and flag.</returns>
        /// <exception cref="ArgumentNullException">When context is null.</exception>
        public static List<SelectOption<string>> JudgeStrengthOptions(TuiContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            return new List<SelectOption<string>>
            {
                new SelectOption<string>(JudgeStrengthPolicyEnum.Off.ToString(), context.Loc.T("Off")),
                new SelectOption<string>(JudgeStrengthPolicyEnum.Wait.ToString(), context.Loc.T("Wait")),
                new SelectOption<string>(JudgeStrengthPolicyEnum.ProceedAndFlag.ToString(), context.Loc.T("Proceed and flag"))
            };
        }

        /// <summary>
        /// A readable label for a Judge strength rule; a pipeline stored without one shows as Off.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="policy">Rule, or null.</param>
        /// <returns>The label.</returns>
        /// <exception cref="ArgumentNullException">When context is null.</exception>
        public static string JudgeStrengthLabel(TuiContext context, JudgeStrengthPolicyEnum? policy)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            JudgeStrengthPolicyEnum value = policy ?? JudgeStrengthPolicyEnum.Off;
            return context.Loc.T(value == JudgeStrengthPolicyEnum.ProceedAndFlag ? "Proceed and flag" : value.ToString());
        }

        #endregion

        #region Private-Methods

        private static PipelineStage CopyStage(PipelineStage s)
        {
            PipelineStage copy = new PipelineStage();
            copy.Id = s.Id;
            copy.PipelineId = s.PipelineId;
            copy.Order = s.Order;
            if (!String.IsNullOrEmpty(s.EmployeeName)) copy.EmployeeName = s.EmployeeName;
            copy.EmployeeId = s.EmployeeId;
            copy.Duty = s.Duty;
            copy.IsOptional = s.IsOptional;
            copy.Description = s.Description;
            copy.RequiresReview = s.RequiresReview;
            copy.ReviewDenyAction = s.ReviewDenyAction;
            copy.CaptainTarget = s.CaptainTarget?.Copy();
            copy.FirstResponseTimeoutMs = s.FirstResponseTimeoutMs;
            copy.StageBudgetMinutes = s.StageBudgetMinutes;
            copy.OverrunAction = s.OverrunAction;
            return copy;
        }

        #endregion
    }
}
