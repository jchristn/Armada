namespace Armada.Tui.Screens.Configuration
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Ordered persona matching-class editor, including availability and exhaustion controls, the persona's selection
    /// strategy (1.6.0; empty keeps the server setting), and the escalation ladder (RS-5.6), which uses the same
    /// matcher. A matcher may name a captain and a runtime login (1.6.0), combined with AND with the runtime, model,
    /// endpoint and tier fields. Each priority row says what it matches now ("2 captains, 1 can run now"), from the
    /// Admiral's persona priority preview of the unsaved list; it refreshes whenever the list changes.
    /// </summary>
    public sealed class PersonaPriorityEditor
    {
        private readonly RecordListField<PersonaCaptainPriority> _Priorities;
        private readonly SelectField<string> _Availability;
        private readonly SelectField<string> _Exhaustion;
        private readonly SelectField<string> _Strategy;
        private readonly RecordListField<PersonaCaptainPriority> _Ladder;
        private readonly Dictionary<string, string> _Names = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, PersonaPriorityMatch> _Matches = new Dictionary<string, PersonaPriorityMatch>(StringComparer.Ordinal);
        private readonly TuiContext _Context;
        private readonly string? _Persona;
        private int _PreviewGeneration = 0;

        /// <summary>Attach localized fields to a persona form. The existing persona is never mutated.</summary>
        /// <exception cref="ArgumentNullException">The context or form is null.</exception>
        public PersonaPriorityEditor(TuiContext context, EntityForm form, Persona? persona)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (form == null) throw new ArgumentNullException(nameof(form));
            _Context = context;
            _Persona = persona?.Name;
            _Priorities = form.List<PersonaCaptainPriority>("Captain priorities", p => DescribeWithMatches(p),
                persona?.CaptainPriorities.Select(Copy).ToList(), 5,
                "a adds a priority; Enter edits; Del removes; Alt+Up/Down reorders.");
            _Priorities.EmptyText = "None (default routing)";
            _Priorities.Fingerprint = Describe;
            _Priorities.Editor = (priority, done) => Edit(context, "Captain priorities", priority, done);
            _Availability = form.Select("When a priority is unavailable", Enum.GetNames<PersonaPriorityAvailabilityEnum>()
                .Select(v => new SelectOption<string>(v, context.Loc.T(v == "FallThrough" ? "Try lower priorities" : "Wait for the first priority"))).ToList(),
                (persona?.PriorityAvailability ?? PersonaPriorityAvailabilityEnum.FallThrough).ToString(), null, true);
            _Exhaustion = form.Select("When all priorities are unavailable", Enum.GetNames<PersonaPriorityExhaustionEnum>()
                .Select(v => new SelectOption<string>(v, context.Loc.T(v == "Wait" ? "Wait" : "Use any eligible captain"))).ToList(),
                (persona?.PriorityExhaustion ?? PersonaPriorityExhaustionEnum.Wait).ToString(), null, true,
                "Wait for the first priority always waits, regardless of the exhaustion setting.");
            _Strategy = form.Select("Selection strategy", Enum.GetValues<CaptainSelectionStrategyEnum>()
                .Select(v => new SelectOption<string>(v.ToString(), context.Loc.T(CaptainTargetText.Strategy(v)))).ToList(),
                persona?.SelectionStrategy?.ToString(), context.Loc.T(CaptainTargetText.Strategy(null)), false,
                "Lowest usage picks the captain whose login has the most allowance left; Drain one login first uses one login before the next.");
            _Ladder = form.List<PersonaCaptainPriority>("Escalation ladder", p => Describe(p),
                persona?.EscalationLadder.Select(Copy).ToList(), 4,
                "Lowest rung first. A work stage whose captain cannot finish moves to the next rung. a adds a rung; Enter edits; Del removes; Alt+Up/Down reorders.");
            _Ladder.EmptyText = "None (higher tier only)";
            _Ladder.Fingerprint = Describe;
            _Ladder.Editor = (rung, done) => Edit(context, "Escalation ladder", rung, done);
            _Priorities.Changed += (sender, args) => RefreshMatches();
            _Availability.ValueChanged += (sender, args) => RefreshMatches();
            RefreshMatches();
            bool named = (persona?.CaptainPriorities.Concat(persona.EscalationLadder) ?? Enumerable.Empty<PersonaCaptainPriority>()).Any(p => p.CaptainId != null || p.LoginId != null);
            if (named) _ = EntityUi.Run(context, ct => PersonaPriorityChoices.LoadAsync(context.Client, ct), Remember, "Failed to load captains and logins.", ex => { });
        }

        /// <summary>
        /// The selection strategy field (empty keeps the server setting).
        /// </summary>
        public SelectField<string> Strategy
        {
            get { return _Strategy; }
        }

        /// <summary>Copy form values into a save payload.</summary>
        /// <exception cref="ArgumentNullException">The target persona is null.</exception>
        public void Apply(Persona persona)
        {
            if (persona == null) throw new ArgumentNullException(nameof(persona));
            persona.CaptainPriorities = _Priorities.Items.Select(Copy).ToList();
            persona.PriorityAvailability = EntityForm.EnumValue(_Availability, PersonaPriorityAvailabilityEnum.FallThrough);
            persona.PriorityExhaustion = EntityForm.EnumValue(_Exhaustion, PersonaPriorityExhaustionEnum.Wait);
            persona.SelectionStrategy = Enum.TryParse(_Strategy.Value, out CaptainSelectionStrategyEnum strategy) ? strategy : null;
            persona.EscalationLadder = _Ladder.Items.Select(Copy).ToList();
        }

        /// <summary>
        /// One-line summary of a matcher ("captain claude-1 / login personal / ClaudeCode / opus").
        /// </summary>
        /// <param name="priority">Matcher.</param>
        /// <param name="names">Display names by captain or login id, or null.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="priority"/> is null.</exception>
        public static string Describe(PersonaCaptainPriority priority, IReadOnlyDictionary<string, string>? names)
        {
            if (priority == null) throw new ArgumentNullException(nameof(priority));
            string? captain = priority.CaptainId == null ? null : "captain " + Lookup(priority.CaptainId, names);
            string? login = priority.LoginId == null ? null : "login " + Lookup(priority.LoginId, names);
            return String.Join(" / ", new[] { captain, login, priority.Runtime?.ToString(), priority.Model, priority.Endpoint, priority.MinimumTier?.ToString() }.Where(v => !String.IsNullOrEmpty(v)));
        }

        /// <summary>
        /// A copy of a matcher with every field, including the captain and login.
        /// </summary>
        /// <param name="priority">Matcher.</param>
        /// <returns>Copy.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="priority"/> is null.</exception>
        public static PersonaCaptainPriority Copy(PersonaCaptainPriority priority)
        {
            if (priority == null) throw new ArgumentNullException(nameof(priority));
            return new PersonaCaptainPriority { CaptainId = priority.CaptainId, LoginId = priority.LoginId, Runtime = priority.Runtime, Model = priority.Model, Endpoint = priority.Endpoint, MinimumTier = priority.MinimumTier };
        }

        /// <summary>
        /// What a priority row matches now, from the last preview, or null before it arrives (tests).
        /// </summary>
        /// <param name="priority">Row.</param>
        /// <returns>Match counts, or null.</returns>
        public PersonaPriorityMatch? MatchesNow(PersonaCaptainPriority priority)
        {
            if (priority == null) return null;
            return _Matches.TryGetValue(Describe(priority, null), out PersonaPriorityMatch? match) ? match : null;
        }

        private string Describe(PersonaCaptainPriority priority)
        {
            return Describe(priority, _Names);
        }

        private string DescribeWithMatches(PersonaCaptainPriority priority)
        {
            string text = Describe(priority);
            PersonaPriorityMatch? match = MatchesNow(priority);
            if (match == null) return text;
            if (match.MatchCount == 0) return text + "   " + _Context.Loc.T("(no captain matches)");
            return text + "   (" + EntityUi.T(_Context, "{{count}} captain(s), {{eligible}} can run now", "count", match.MatchCount, "eligible", match.FreeCount) + ")";
        }

        private void RefreshMatches()
        {
            int generation = ++_PreviewGeneration;
            PersonaPriorityPreviewRequest request = new PersonaPriorityPreviewRequest
            {
                Persona = _Persona,
                CaptainPriorities = _Priorities.Items.Select(Copy).ToList(),
                PriorityAvailability = EntityForm.EnumValue(_Availability, PersonaPriorityAvailabilityEnum.FallThrough)
            };
            // Matches now is context, never a blocker: a failed preview (an older Admiral, a viewer) leaves the rows as
            // they are, without an error dialog.
            TuiContext context = _Context;
            _ = Task.Run(async () =>
            {
                try
                {
                    PersonaPriorityPreview? preview = await context.Client.CaptainSelection.PreviewPersonaPrioritiesAsync(request, CancellationToken.None).ConfigureAwait(false);
                    context.Dispatcher.Post(() =>
                    {
                        if (generation != _PreviewGeneration || preview == null) return;
                        _Matches.Clear();
                        foreach (PersonaPriorityMatch match in preview.Priorities) _Matches[Describe(match.Priority, null)] = match;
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

        private void Remember(PersonaPriorityChoices choices)
        {
            foreach (Captain c in choices.Captains) _Names[c.Id] = c.Name;
            foreach (RuntimeLogin l in choices.Logins) _Names[l.Id] = l.Name;
        }

        private void Edit(TuiContext context, string title, PersonaCaptainPriority? priority, Action<PersonaCaptainPriority> done)
        {
            EntityUi.Run(context, ct => PersonaPriorityChoices.LoadAsync(context.Client, ct), choices =>
            {
                Remember(choices);
                EditLoaded(context, title, priority, done, choices);
            }, "Failed to load endpoints.");
        }

        private static void EditLoaded(TuiContext context, string title, PersonaCaptainPriority? priority, Action<PersonaCaptainPriority> done, PersonaPriorityChoices choices)
        {
            EntityForm form = new EntityForm(context);
            List<SelectOption<string>> captainOptions = choices.Captains.Select(c => new SelectOption<string>(c.Id, c.Name + " (" + c.Runtime + ")", c.Id)).ToList();
            if (priority?.CaptainId != null && !captainOptions.Any(o => o.Value == priority.CaptainId)) captainOptions.Add(new SelectOption<string>(priority.CaptainId, priority.CaptainId));
            SelectField<string> captain = form.Select("Captain", captainOptions, priority?.CaptainId, "Any", false, "Match one captain.");
            List<SelectOption<string>> loginOptions = choices.Logins.Select(l => new SelectOption<string>(l.Id, l.Name + (String.IsNullOrEmpty(l.AccountEmail) ? "" : " - " + l.AccountEmail), l.Runtime.ToString())).ToList();
            if (priority?.LoginId != null && !loginOptions.Any(o => o.Value == priority.LoginId)) loginOptions.Add(new SelectOption<string>(priority.LoginId, priority.LoginId));
            SelectField<string> login = form.Select("Login", loginOptions, priority?.LoginId, "Any", false, "Match any captain bound to this runtime login.");
            List<SelectOption<string>> targets = Enum.GetNames<AgentRuntimeEnum>().Where(v => v != "ApiEndpoint").Select(v => new SelectOption<string>(v, v)).ToList();
            targets.AddRange(choices.Endpoints.Where(e => e.Kind == ModelEndpointKindEnum.Inference).Select(e => new SelectOption<string>("endpoint:" + e.Id, "API Endpoint: " + e.Name + " (" + e.Provider + " / " + e.Model + ")")));
            string? selected = priority?.Runtime == AgentRuntimeEnum.ApiEndpoint && priority.Endpoint != null ? "endpoint:" + priority.Endpoint : priority?.Runtime?.ToString();
            if (selected != null && !targets.Any(t => t.Value == selected)) targets.Add(new SelectOption<string>(selected, "API Endpoint: " + (priority?.Endpoint ?? "Any")));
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
            PersonaCaptainPriority? result = null;
            EntityUi.ShowForm(context, title, form, "Save", token =>
            {
                token.ThrowIfCancellationRequested();
                PersonaCaptainPriority candidate = new PersonaCaptainPriority
                {
                    CaptainId = EntityUi.Blank(captain.Value),
                    LoginId = EntityUi.Blank(login.Value),
                    Runtime = runtime.Value?.StartsWith("endpoint:", StringComparison.Ordinal) == true ? AgentRuntimeEnum.ApiEndpoint : Enum.TryParse(runtime.Value, out AgentRuntimeEnum parsedRuntime) ? parsedRuntime : null,
                    Model = EntityUi.Blank(model.Value),
                    Endpoint = runtime.Value?.StartsWith("endpoint:", StringComparison.Ordinal) == true ? runtime.Value.Substring("endpoint:".Length) : runtime.Value == "Mux" ? EntityUi.Blank(endpoint.Value) : null,
                    MinimumTier = Enum.TryParse(tier.Value, out CaptainTierEnum parsedTier) ? parsedTier : null
                };
                Persona validation = new Persona();
                validation.CaptainPriorities.Add(candidate);
                string? error = PersonaCaptainPrioritySelector.Validate(validation);
                if (error == null) result = candidate;
                return Task.FromResult(error);
            }, () => { if (result != null) done(result); });
        }
    }
}
