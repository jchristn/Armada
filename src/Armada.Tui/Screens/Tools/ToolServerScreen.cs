namespace Armada.Tui.Screens.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Widgets;

    /// <summary>
    /// One tool server (<c>/tool-servers/{id}</c>): what it starts or calls, what its tools may do, and what its last check found.
    /// Not thread-safe.
    /// </summary>
    public class ToolServerScreen : EntityDetailScreen<ToolServer>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Tool server"; }
        }

        /// <summary>
        /// Overview panel.
        /// </summary>
        public LinkDetailView Overview { get; } = new LinkDetailView();

        #endregion

        #region Private-Members

        private readonly ToolServerDialogs _Dialogs;
        private Dictionary<string, string> _Harbors = new Dictionary<string, string>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public ToolServerScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
            _Dialogs = new ToolServerDialogs(context);
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override Task<ToolServer?> FetchAsync(CancellationToken token)
        {
            return Context.Client.ToolServers.GetAsync(EntityId, token);
        }

        /// <inheritdoc />
        protected override async Task FetchRelatedAsync(ToolServer entity, CancellationToken token)
        {
            if (entity.Hosts.All(h => h == ToolServer.AdmiralHost)) return;
            try
            {
                _Harbors = (await Context.Client.Harbors.ListAsync(token).ConfigureAwait(false) ?? new List<Harbor>()).GroupBy(h => h.Id).ToDictionary(g => g.Key, g => g.First().Name, StringComparer.Ordinal);
            }
            catch (ArmadaApiException)
            {
                // The hosts are shown by id.
            }
        }

        /// <inheritdoc />
        protected override void BuildActions()
        {
            AddAction("give", "Give to an Employee", () => _Dialogs.GiveTo(Entity!), Changeable, "g");
            AddAction("probe", "Check It Now", () => _Dialogs.Probe(Entity!, Reload), Changeable, "k");
            AddAction("edit", "Edit", () => _Dialogs.Open(Entity, _ => Reload()), Changeable, "e");
            AddAction("remove", "Remove", () => _Dialogs.Remove(Entity!, () => Context.Navigate(TabLinks.ToolServersPath)), Changeable, "delete");
            AddJsonAction();
        }

        /// <inheritdoc />
        protected override void BuildPanels()
        {
            Overview.CopyRequested += (s, v) => Context.Clipboard.Copy(v, "Value");
            AddPanel("overview", "Overview", Overview);
        }

        /// <inheritdoc />
        protected override string HeaderTitle(ToolServer entity)
        {
            return entity.Name;
        }

        /// <inheritdoc />
        protected override IEnumerable<string> HeaderStatuses(ToolServer entity)
        {
            return new[] { ToolServerText.Health(entity.Health) };
        }

        /// <inheritdoc />
        protected override void Populate(ToolServer server)
        {
            Overview.Reset();
            Overview.Row("What it is for", EntityUi.Dash(server.Description));
            Overview.Row("Its tools", T(ToolServerText.Effect(server.EffectClass)) + ". " + T(ToolServerText.EffectMeaning(server.EffectClass)), t => server.EffectClass == ToolServerEffectClassEnum.ReadOnly ? t.Text : t.Warning);
            if (server.EffectClass != ToolServerEffectClassEnum.ReadOnly) Overview.Row("Shadow runs", T("Refused this server, because a shadow run may only read."));
            foreach (string line in ToolServerText.LeftOut(Context.Loc, server)) Overview.Row("Not used yet", line, t => t.Warning);
            Overview.Row(server.Transport == ToolServerTransportEnum.Http ? "Address" : "Command", ToolServerText.Target(server), t => t.Code);
            Overview.Row("Where it may run", ToolServerText.Hosts(Context.Loc, server.Hosts, _Harbors));
            Overview.Row("Tools employees may use", server.AllowedTools.Count == 0 ? T("Every tool") : String.Join(", ", server.AllowedTools));
            if (ToolServerText.NeedsSecret(server)) Overview.Row("Secrets", String.Join(", ", server.Environment.Concat(server.Headers).Select(s => s.Name)));
            Overview.Section("Last check");
            StatusSeverityEnum severity = ToolServerText.Severity(server.Health);
            Overview.Row("Result", T(ToolServerText.Health(server.Health)), t => StatusBadge.Style(severity, t));
            if (!String.IsNullOrEmpty(server.HealthMessage)) Overview.Row("Details", server.HealthMessage);
            if (server.LastProbeUtc.HasValue) Overview.Row("Checked", EntityUi.Date(Context, server.LastProbeUtc));
            if (server.ProbedTools.Count > 0) Overview.Row("Tools it has", String.Join(", ", server.ProbedTools));
            Overview.Section("Details");
            Overview.Row("Added by", Context.Names.Person(server.CreatedByUserId) ?? "-");
            Overview.Row("Created", EntityUi.Date(Context, server.CreatedUtc));
            Overview.Row("Last Updated", EntityUi.Date(Context, server.LastUpdateUtc));
            Overview.Row("ID", server.Id, t => t.Code);
        }

        #endregion

        #region Private-Methods

        private bool Changeable()
        {
            return Entity != null && ToolServerDialogs.CanManage(Context);
        }

        #endregion
    }
}
