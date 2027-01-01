namespace Armada.Tui.Screens.Configuration
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Ordered employee matching-class editor, including availability and exhaustion controls, the employee's selection
    /// strategy (1.6.0; empty keeps the server setting), and the tier-up ladder (RS-5.6), which uses the same
    /// matcher. A matcher may name a captain and a runtime login (1.6.0), combined with AND with the runtime, model,
    /// endpoint and tier fields. Each priority row says what it matches now ("2 captains, 1 can run now"), from the
    /// Admiral's employee priority preview of the unsaved list; it refreshes whenever the list changes.
    /// </summary>
    public sealed class EmployeePriorityEditor
    {
        private readonly RecordListField<EmployeeCaptainPriority> _Priorities;
        private readonly SelectField<string> _Availability;
        private readonly SelectField<string> _Exhaustion;
        private readonly SelectField<string> _Strategy;
        private readonly RecordListField<EmployeeCaptainPriority> _Ladder;
        private readonly Dictionary<string, string> _Names = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, EmployeePriorityMatch> _Matches = new Dictionary<string, EmployeePriorityMatch>(StringComparer.Ordinal);
        private readonly TuiContext _Context;
        private readonly string? _Employee;
        private int _PreviewGeneration = 0;

        /// <summary>Attach localized fields to an employee form. The existing employee is never mutated.</summary>
        /// <exception cref="ArgumentNullException">The context or form is null.</exception>
        public EmployeePriorityEditor(TuiContext context, EntityForm form, Employee? employee)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (form == null) throw new ArgumentNullException(nameof(form));
            _Context = context;
            _Employee = employee?.Name;
            _Priorities = form.List<EmployeeCaptainPriority>("Captain priorities", p => DescribeWithMatches(p),
                employee?.CaptainPriorities.Select(Copy).ToList(), 5,
                "a adds a priority; Enter edits; Del removes; Alt+Up/Down reorders.");
            _Priorities.EmptyText = "None (default routing)";
            Attach(context, "Captain priorities", _Priorities, _Names);
            _Priorities.Describe = DescribeWithMatches;
            _Availability = form.Select("When a priority is unavailable", Enum.GetNames<EmployeePriorityAvailabilityEnum>()
                .Select(v => new SelectOption<string>(v, context.Loc.T(v == "FallThrough" ? "Try lower priorities" : "Wait for the first priority"))).ToList(),
                (employee?.PriorityAvailability ?? EmployeePriorityAvailabilityEnum.FallThrough).ToString(), null, true);
            _Exhaustion = form.Select("When all priorities are unavailable", Enum.GetNames<EmployeePriorityExhaustionEnum>()
                .Select(v => new SelectOption<string>(v, context.Loc.T(v == "Wait" ? "Wait" : "Use any eligible captain"))).ToList(),
                (employee?.PriorityExhaustion ?? EmployeePriorityExhaustionEnum.Wait).ToString(), null, true,
                "Wait for the first priority always waits, regardless of the exhaustion setting.");
            _Strategy = form.Select("Selection strategy", Enum.GetValues<CaptainSelectionStrategyEnum>()
                .Select(v => new SelectOption<string>(v.ToString(), context.Loc.T(CaptainTargetText.Strategy(v)))).ToList(),
                employee?.SelectionStrategy?.ToString(), context.Loc.T(CaptainTargetText.Strategy(null)), false,
                "Lowest usage picks the captain whose login has the most allowance left; Drain one login first uses one login before the next.");
            _Ladder = form.List<EmployeeCaptainPriority>("Tier-up ladder", p => Describe(p),
                employee?.Ladder.Select(Copy).ToList(), 4,
                "Lowest rung first. A work stage whose captain cannot finish moves to the next rung. a adds a rung; Enter edits; Del removes; Alt+Up/Down reorders.");
            _Ladder.EmptyText = "None (higher tier only)";
            Attach(context, "Tier-up ladder", _Ladder, _Names);
            _Priorities.Changed += (sender, args) => RefreshMatches();
            _Availability.ValueChanged += (sender, args) => RefreshMatches();
            RefreshMatches();
            LoadNames(context, employee?.CaptainPriorities.Concat(employee.Ladder) ?? Enumerable.Empty<EmployeeCaptainPriority>(), _Names);
        }

        /// <summary>
        /// Give a list field the matcher editor: how a row reads, when the list counts as changed, and the form that adds or
        /// edits a row. The server settings use it for the captains of conversations.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="title">English title of the form.</param>
        /// <param name="field">List field.</param>
        /// <param name="names">Names by captain or login id; filled when the form loads its choices.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Attach(TuiContext context, string title, RecordListField<EmployeeCaptainPriority> field, Dictionary<string, string> names)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(title);
            ArgumentNullException.ThrowIfNull(field);
            ArgumentNullException.ThrowIfNull(names);
            field.Describe = priority => Describe(priority, names, context.Loc);
            // By id: a name that arrives later is not a change.
            field.Fingerprint = priority => Describe(priority, null, context.Loc);
            field.Editor = (priority, done) => Edit(context, title, priority, done, names);
        }

        /// <summary>
        /// Load the names of the captains and logins that matchers name. Nothing is read when they name none.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="priorities">Matchers.</param>
        /// <param name="names">Names by captain or login id, to fill.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void LoadNames(TuiContext context, IEnumerable<EmployeeCaptainPriority> priorities, Dictionary<string, string> names)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(priorities);
            ArgumentNullException.ThrowIfNull(names);
            if (!priorities.Any(p => p.CaptainId != null || p.LoginId != null)) return;
            _ = EntityUi.Run(context, ct => EmployeePriorityChoices.LoadAsync(context.Client, ct), choices => Remember(choices, names), "Failed to load captains and logins.", ex => { });
        }

        /// <summary>
        /// The selection strategy field (empty keeps the server setting).
        /// </summary>
        public SelectField<string> Strategy
        {
            get { return _Strategy; }
        }

        /// <summary>Copy form values into a save payload.</summary>
        /// <exception cref="ArgumentNullException">The target employee is null.</exception>
        public void Apply(Employee employee)
        {
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            employee.CaptainPriorities = _Priorities.Items.Select(Copy).ToList();
            employee.PriorityAvailability = EntityForm.EnumValue(_Availability, EmployeePriorityAvailabilityEnum.FallThrough);
            employee.PriorityExhaustion = EntityForm.EnumValue(_Exhaustion, EmployeePriorityExhaustionEnum.Wait);
            employee.SelectionStrategy = Enum.TryParse(_Strategy.Value, out CaptainSelectionStrategyEnum strategy) ? strategy : null;
            employee.Ladder = _Ladder.Items.Select(Copy).ToList();
        }

        /// <summary>
        /// One-line summary of a matcher ("captain claude-1 / login personal / ClaudeCode / opus").
        /// </summary>
        /// <param name="priority">Matcher.</param>
        /// <param name="names">Display names by captain or login id, or null.</param>
        /// <param name="loc">Localizer.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="priority"/> is null.</exception>
        public static string Describe(EmployeeCaptainPriority priority, IReadOnlyDictionary<string, string>? names, ITextLocalizer loc)
        {
            if (priority == null) throw new ArgumentNullException(nameof(priority));
            string? captain = priority.CaptainId == null ? null : loc.T("captain {{name}}", LocalizationArgs.Of("name", Lookup(priority.CaptainId, names)));
            string? login = priority.LoginId == null ? null : loc.T("login {{name}}", LocalizationArgs.Of("name", Lookup(priority.LoginId, names)));
            return String.Join(" / ", new[] { captain, login, priority.Runtime?.ToString(), priority.Model, priority.Endpoint, priority.MinimumTier?.ToString() }.Where(v => !String.IsNullOrEmpty(v)));
        }

        /// <summary>
        /// A copy of a matcher with every field, including the captain and login.
        /// </summary>
        /// <param name="priority">Matcher.</param>
        /// <returns>Copy.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="priority"/> is null.</exception>
        public static EmployeeCaptainPriority Copy(EmployeeCaptainPriority priority)
        {
            if (priority == null) throw new ArgumentNullException(nameof(priority));
            return new EmployeeCaptainPriority { CaptainId = priority.CaptainId, LoginId = priority.LoginId, Runtime = priority.Runtime, Model = priority.Model, Endpoint = priority.Endpoint, MinimumTier = priority.MinimumTier };
        }

        /// <summary>
        /// What a priority row matches now, from the last preview, or null before it arrives (tests).
        /// </summary>
        /// <param name="priority">Row.</param>
        /// <returns>Match counts, or null.</returns>
        public EmployeePriorityMatch? MatchesNow(EmployeeCaptainPriority priority)
        {
            if (priority == null) return null;
            return _Matches.TryGetValue(Describe(priority, null, _Context.Loc), out EmployeePriorityMatch? match) ? match : null;
        }

        private string Describe(EmployeeCaptainPriority priority)
        {
            return Describe(priority, _Names, _Context.Loc);
        }

        private string DescribeWithMatches(EmployeeCaptainPriority priority)
        {
            string text = Describe(priority);
            EmployeePriorityMatch? match = MatchesNow(priority);
            if (match == null) return text;
            if (match.MatchCount == 0) return text + "   " + _Context.Loc.T("(no captain matches)");
            return text + "   (" + EntityUi.T(_Context, "{{count}} captain(s), {{eligible}} can run now", "count", match.MatchCount, "eligible", match.FreeCount) + ")";
        }

        private void RefreshMatches()
        {
            int generation = ++_PreviewGeneration;
            EmployeePriorityPreviewRequest request = new EmployeePriorityPreviewRequest
            {
                Employee = _Employee,
                CaptainPriorities = _Priorities.Items.Select(Copy).ToList(),
                PriorityAvailability = EntityForm.EnumValue(_Availability, EmployeePriorityAvailabilityEnum.FallThrough)
            };
            // Matches now is context, never a blocker: a failed preview (an older Admiral, a viewer) leaves the rows as
            // they are, without an error dialog.
            TuiContext context = _Context;
            _ = Task.Run(async () =>
            {
                try
                {
                    EmployeePriorityPreview? preview = await context.Client.CaptainSelection.PreviewEmployeePrioritiesAsync(request, CancellationToken.None).ConfigureAwait(false);
                    context.Dispatcher.Post(() =>
                    {
                        if (generation != _PreviewGeneration || preview == null) return;
                        _Matches.Clear();
                        foreach (EmployeePriorityMatch match in preview.Priorities) _Matches[Describe(match.Priority, null, _Context.Loc)] = match;
                    });
                }
                catch (Exception ex) when (ex is ArmadaApiException || ex is InvalidOperationException || ex is System.Net.Http.HttpRequestException || ex is TaskCanceledException)
                {
                }
            });
        }

        private static string Lookup(string id, IReadOnlyDictionary<string, string>? names)
        {
            return names != null && names.TryGetValue(id, out string? name) ? name : id;
        }

        private static void Remember(EmployeePriorityChoices choices, Dictionary<string, string> names)
        {
            foreach (Captain c in choices.Captains) names[c.Id] = c.Name;
            foreach (RuntimeLogin l in choices.Logins) names[l.Id] = l.Name;
        }

        private static void Edit(TuiContext context, string title, EmployeeCaptainPriority? priority, Action<EmployeeCaptainPriority> done, Dictionary<string, string> names)
        {
            EntityUi.Run(context, ct => EmployeePriorityChoices.LoadAsync(context.Client, ct), choices =>
            {
                Remember(choices, names);
                EditLoaded(context, title, priority, done, choices);
            }, "Failed to load endpoints.");
        }

        private static void EditLoaded(TuiContext context, string title, EmployeeCaptainPriority? priority, Action<EmployeeCaptainPriority> done, EmployeePriorityChoices choices)
        {
            EntityForm form = new EntityForm(context);
            List<SelectOption<string>> captainOptions = choices.Captains.Select(c => new SelectOption<string>(c.Id, c.Name + " (" + c.Runtime + ")", c.Id)).ToList();
            if (priority?.CaptainId != null && !captainOptions.Any(o => o.Value == priority.CaptainId)) captainOptions.Add(new SelectOption<string>(priority.CaptainId, priority.CaptainId));
            SelectField<string> captain = form.Select("Captain", captainOptions, priority?.CaptainId, "Any", false, "Match one captain.");
            List<SelectOption<string>> loginOptions = choices.Logins.Select(l => new SelectOption<string>(l.Id, l.Name + (String.IsNullOrEmpty(l.AccountEmail) ? "" : " - " + l.AccountEmail), l.Runtime.ToString())).ToList();
            if (priority?.LoginId != null && !loginOptions.Any(o => o.Value == priority.LoginId)) loginOptions.Add(new SelectOption<string>(priority.LoginId, priority.LoginId));
            SelectField<string> login = form.Select("Login", loginOptions, priority?.LoginId, "Any", false, "Match any captain bound to this runtime login.");
            List<SelectOption<string>> targets = Enum.GetNames<AgentRuntimeEnum>().Where(v => v != "ApiEndpoint").Select(v => new SelectOption<string>(v, v)).ToList();
            targets.AddRange(choices.Endpoints.Where(e => e.Kind == ModelEndpointKindEnum.Inference).Select(e => new SelectOption<string>("endpoint:" + e.Id, context.Loc.T("API Endpoint") + ": " + e.Name + " (" + e.Provider + " / " + e.Model + ")")));
            string? selected = priority?.Runtime == AgentRuntimeEnum.ApiEndpoint && priority.Endpoint != null ? "endpoint:" + priority.Endpoint : priority?.Runtime?.ToString();
            if (selected != null && !targets.Any(t => t.Value == selected)) targets.Add(new SelectOption<string>(selected, context.Loc.T("API Endpoint") + ": " + (priority?.Endpoint ?? context.Loc.T("Any"))));
            SelectField<string> runtime = form.Select("Runtime", targets, selected, "Any");
            InputField model = form.Text("Model", priority?.Model);
            InputField endpoint = form.Text("Endpoint", priority?.Endpoint, "", false, "Mux endpoint name, or choose a specific API endpoint in Runtime.");
            SelectField<string> tier = form.Select("Minimum tier", Enum.GetNames<CaptainTierEnum>().Select(v => new SelectOption<string>(v, context.Loc.T(v))).ToList(), priority?.MinimumTier?.ToString(), "Any");
            void SyncTarget()
            {
                endpoint.Visible = runtime.Value == "Mux";
            }
            runtime.ValueChanged += (s, e) => SyncTarget();
            SyncTarget();
            form.MarkClean();
            EmployeeCaptainPriority? result = null;
            EntityUi.ShowForm(context, title, form, "Save", token =>
            {
                token.ThrowIfCancellationRequested();
                EmployeeCaptainPriority candidate = new EmployeeCaptainPriority
                {
                    CaptainId = EntityUi.Blank(captain.Value),
                    LoginId = EntityUi.Blank(login.Value),
                    Runtime = runtime.Value?.StartsWith("endpoint:", StringComparison.Ordinal) == true ? AgentRuntimeEnum.ApiEndpoint : Enum.TryParse(runtime.Value, out AgentRuntimeEnum parsedRuntime) ? parsedRuntime : null,
                    Model = EntityUi.Blank(model.Value),
                    Endpoint = runtime.Value?.StartsWith("endpoint:", StringComparison.Ordinal) == true ? runtime.Value.Substring("endpoint:".Length) : runtime.Value == "Mux" ? EntityUi.Blank(endpoint.Value) : null,
                    MinimumTier = Enum.TryParse(tier.Value, out CaptainTierEnum parsedTier) ? parsedTier : null
                };
                Employee validation = new Employee();
                validation.CaptainPriorities.Add(candidate);
                string? error = EmployeeCaptainPrioritySelector.Validate(validation);
                if (error == null) result = candidate;
                return Task.FromResult(error);
            }, () => { if (result != null) done(result); });
        }
    }
}
