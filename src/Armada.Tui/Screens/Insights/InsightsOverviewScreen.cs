namespace Armada.Tui.Screens.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The first tab of Insights: five questions a person asks about the organization, answered in sentences, each with a link
    /// to the numbers behind it. Not thread-safe.
    /// </summary>
    public class InsightsOverviewScreen : StackScreen
    {
        #region Public-Members

        /// <summary>
        /// Range picker.
        /// </summary>
        public SelectField<string> RangeField { get; } = new SelectField<string>();

        /// <summary>
        /// The answers.
        /// </summary>
        public InsightAnswersView Answers { get; } = new InsightAnswersView();

        /// <inheritdoc />
        public override IReadOnlyList<KeyValuePair<string, string>> Hints
        {
            get { return new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("Enter", "Show the numbers") }; }
        }

        #endregion

        #region Private-Members

        private readonly ScreenHeader _Header;
        private readonly FilterStrip _Controls = new FilterStrip();
        private readonly TextBlock _Note = new TextBlock("", t => t.Muted);
        private InsightsReport? _Period = null;
        private int _Generation = 0;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public InsightsOverviewScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
            _Header = new ScreenHeader("Insights", "");
            AddFixed(_Header, w => _Header.HeightFor(w));
            RangeField.ModalHost = context.Modals;
            RangeField.PickerTitle = "Range";
            RangeField.Options = InsightRange.All.Select(r => new SelectOption<string>(r.Key, context.Loc.T(r.Value))).ToList();
            RangeField.SetValue(InsightRange.Of(route.Query.TryGetValue("range", out string? range) ? range : null));
            RangeField.ValueChanged += (s, e) =>
            {
                Dictionary<string, string> query = new Dictionary<string, string>(route.Query, StringComparer.Ordinal) { ["range"] = RangeField.Value ?? "" };
                context.Router.ReplaceQuietly(route.Path + RouteMatch.BuildQuery(query));
                Load();
            };
            _Controls.Add("Range", RangeField, 18);
            AddFixed(_Controls, w => _Controls.HeightFor(w));
            _Note.Translate = false;
            AddFixed(_Note, w => _Note.Text.Length > 0 ? Math.Min(2, _Note.Lines(Math.Max(1, w)).Count) : 0);
            Answers.Activated += (s, answer) => context.Navigate(answer.Route);
            AddFill(Answers);
            Scope.Focus(Answers);
            Load();
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override Action? RefreshAction()
        {
            return Load;
        }

        /// <inheritdoc />
        public override void OnActivated()
        {
            Context.Insights.Read();
        }

        /// <summary>
        /// Read the views the answers come from.
        /// </summary>
        public void Load()
        {
            int generation = ++_Generation;
            string range = RangeField.Value ?? InsightRange.All[0].Key;
            ArmadaClient client = Context.Client;
            if (Answers.Answers.Count == 0) _Note.Text = T("Loading...");
            _ = Task.Run(async () =>
            {
                string? problem = null;
                async Task<InsightsReport?> ReadAsync(InsightViewEnum view, string? table, string? over = null)
                {
                    try
                    {
                        return await client.Insights.GetAsync(view, new InsightsQuery { Range = over ?? range, Table = table, Limit = 200 }).ConfigureAwait(false);
                    }
                    catch (ArmadaApiException ex)
                    {
                        problem ??= ex.StatusCode == 404 ? "This Admiral has no Insights. It needs version 2.0 or later." : ex.Message;
                        return null;
                    }
                }

                InsightsReport? attention = await ReadAsync(InsightViewEnum.Attention, "trend").ConfigureAwait(false);
                InsightsReport? people = await ReadAsync(InsightViewEnum.People, "by_employee").ConfigureAwait(false);
                // A retune is rarer than a week: the last one of a month.
                InsightsReport? organization = await ReadAsync(InsightViewEnum.Organization, "retunes", "30d").ConfigureAwait(false);
                InsightsReport? capacity = await ReadAsync(InsightViewEnum.Capacity, null).ConfigureAwait(false);
                RevisionEffect? effect = null;
                InsightRow? retune = InsightAnswers.LastRetune(organization);
                if (retune != null)
                {
                    try
                    {
                        effect = await client.Employees.GetRevisionEffectAsync(retune.Group!, RevisionEffects.NumberOf(retune.Name)).ConfigureAwait(false);
                    }
                    catch (ArmadaApiException)
                    {
                        // The answer says that it could not be read.
                    }
                }

                Context.Dispatcher.Post(() =>
                {
                    if (generation != _Generation) return;
                    _Period = attention ?? people ?? capacity;
                    _Note.Text = problem != null ? T(problem) : String.Join(" ", (_Period?.Notes ?? new List<string>()).Select(n => InsightText.Note(Context.Loc, n)));
                    if (_Period == null) return;
                    Answers.SetAnswers(new[]
                    {
                        InsightAnswers.Attention(Context, attention, range), InsightAnswers.Struggling(Context, people), InsightAnswers.Retune(Context, organization, effect),
                        InsightAnswers.Waiting(Context, attention), InsightAnswers.Allowance(Context, capacity)
                    }.Select(Keep));
                });
            });
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override void BeforeRender(int width, int height)
        {
            _Header.Subtitle = _Period != null ? InsightRange.Describe(Context, _Period) : "";
        }

        #endregion

        #region Private-Methods

        // The evidence opens over the same range as the answer.
        private InsightAnswer Keep(InsightAnswer answer)
        {
            if (answer.Route.StartsWith(InsightLinks.Path, StringComparison.Ordinal) && RangeField.Value != InsightRange.All[0].Key && !answer.Route.Contains("&range=", StringComparison.Ordinal)) answer.Route += "&range=" + RangeField.Value;
            return answer;
        }

        #endregion
    }
}
