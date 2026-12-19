namespace Armada.Tui.Screens.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Releases;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Admin;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Widgets;

    /// <summary>
    /// One registry: its address, how its key stands and which releases that blocks, and the packages vessels publish there.
    /// </summary>
    public class RegistryScreen : EntityDetailScreen<PackageRegistry>
    {
        #region Public-Members

        /// <inheritdoc/>
        public override string EntityLabel
        {
            get { return "Registry"; }
        }

        /// <summary>
        /// The registry and its key. Never null.
        /// </summary>
        public LinkDetailView Overview { get; } = new LinkDetailView();

        /// <summary>
        /// The packages published there. Never null.
        /// </summary>
        public ArmadaGrid<RegistryPackage> Packages { get; } = new ArmadaGrid<RegistryPackage>(p => p.VesselId + "|" + p.Package);

        #endregion

        #region Private-Members

        private readonly RegistryDialogs _Dialogs;
        private readonly PublishingNames _Names = new PublishingNames();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route match.</param>
        /// <param name="context">TUI context.</param>
        public RegistryScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
            _Dialogs = new RegistryDialogs(context);
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc/>
        protected override Task<PackageRegistry?> FetchAsync(CancellationToken token)
        {
            return Context.Client.Registries.GetAsync(EntityId, token);
        }

        /// <inheritdoc/>
        protected override Task FetchRelatedAsync(PackageRegistry entity, CancellationToken token)
        {
            return _Names.ReadAsync(Context.Client, token);
        }

        /// <inheritdoc/>
        protected override void BuildActions()
        {
            AddAction("probe", "Ask About a Version", () => _Dialogs.Probe(Entity!), () => Entity != null, "k");
            AddAction("package", "Add a Package", () => _Dialogs.Package(Entity!, null, _Names.Vessels, _ => Reload()), Changeable, "n");
            AddAction("change-package", "Change Package", () => _Dialogs.Package(Entity!, Packages.Current, _Names.Vessels, _ => Reload()), () => Changeable() && ActivePanel == "packages" && Packages.Current != null, "w");
            AddAction("remove-package", "Remove Package", () => _Dialogs.RemovePackage(Entity!, Packages.Current!, _ => Reload()), () => Changeable() && ActivePanel == "packages" && Packages.Current != null, "x");
            AddAction("replace-key", "Replace the Key", () => new SecretDialogs(Context).Replace(new Secret { Id = Entity!.Key!.SecretId, Name = Entity.Key.SecretName ?? Entity.Key.SecretId }, Reload), () => Changeable() && Entity?.Key != null, "r");
            AddAction("key-page", "Open the Key Page", () => Context.External.OpenUrl(KeyPage()!), () => KeyPage() != null, "o");
            AddAction("edit", "Edit", () => _Dialogs.Open(Entity, _ => Reload()), Changeable, "e");
            AddAction("remove", "Remove", () => _Dialogs.Remove(Entity!, () => Context.Navigate(TabLinks.RegistriesPath)), Changeable, "delete");
            AddJsonAction();
        }

        /// <inheritdoc/>
        protected override void BuildPanels()
        {
            Overview.CopyRequested += (s, v) => Context.Clipboard.Copy(v, "Value");
            AddPanel("overview", "Overview", Overview);
            Packages.Dispatcher = Context.Dispatcher;
            Packages.ModalHost = Context.Modals;
            Packages.MultiSelect = false;
            Packages.EmptyText = "No vessel publishes here yet. Press n to add a package.";
            Packages.AddColumn(new GridColumn<RegistryPackage>("package", "Package", p => p.Package) { Weight = 3, MinWidth = 14, Primary = true, Style = (p, t) => t.Link });
            Packages.AddColumn(new GridColumn<RegistryPackage>("vessel", "Vessel", p => _Names.Vessels.TryGetValue(p.VesselId, out string? name) ? name : p.VesselId) { Weight = 2, MinWidth = 12 });
            Packages.AddColumn(new GridColumn<RegistryPackage>("files", "Files to publish", p => p.ArtifactPattern) { Weight = 2, MinWidth = 12 });
            Packages.Activated += (s, p) => Context.Navigate("/vessels/" + Uri.EscapeDataString(p.VesselId));
            AddPanel("packages", "Packages", Packages);
        }

        /// <inheritdoc/>
        protected override string HeaderTitle(PackageRegistry entity)
        {
            return entity.Name;
        }

        /// <inheritdoc/>
        protected override void Populate(PackageRegistry registry)
        {
            Overview.Reset();
            Overview.Row("Kind", PublishingText.Kind(Context.Loc, registry.Kind));
            Overview.Row("Address", registry.Url, t => t.Code);
            if (!String.IsNullOrEmpty(registry.PublishUrl)) Overview.Row("Address to publish to", registry.PublishUrl, t => t.Code);
            Overview.Row("In use", T(registry.Enabled ? "Yes" : "No"), t => registry.Enabled ? t.Text : t.Warning);
            Overview.Row("Who pushes", T(registry.Brokered ? "Armada pushes by itself. The agent never has the key." : "The agent pushes, and its run has the key."));
            Overview.Row("What cannot be undone", T(RegistryKindRules.For(registry.Kind).Permanence), t => t.Warning);
            Overview.Section("Key");
            RegistryKeyStatus? key = registry.Key;
            string state = PublishingText.Key(Context.Loc, registry, Context.Clock.UtcNow, out StatusSeverityEnum severity);
            Overview.Row("State", state, PublishingText.Style(severity));
            if (key != null)
            {
                string secretId = key.SecretId;
                Overview.Link("Secret", key.SecretName ?? secretId, () => Context.Navigate(TabLinks.Secret(secretId)));
                if (!String.IsNullOrEmpty(key.SuspectReason)) Overview.Row("What the registry said", key.SuspectReason, t => t.Error);
                if (key.ExpiresUtc.HasValue) Overview.Row("Expires", EntityUi.Date(Context, key.ExpiresUtc));
                Overview.Row("What the key can do", EntityUi.Dash(registry.KeyReach));
                foreach (string blocked in key.BlockedReleaseIds)
                {
                    string release = blocked;
                    Overview.Link(severity == StatusSeverityEnum.Error ? "Stops this release" : "Will stop this release", release, () => Context.Navigate("/releases/" + Uri.EscapeDataString(release)));
                }
            }

            Overview.Section("Details");
            Overview.Row("Created", EntityUi.Date(Context, registry.CreatedUtc));
            Overview.Row("Last Updated", EntityUi.Date(Context, registry.LastUpdateUtc));
            Overview.Row("ID", registry.Id, t => t.Code);
            Packages.SetLocalRows(registry.Packages);
        }

        #endregion

        #region Private-Methods

        private bool Changeable()
        {
            return Entity != null && SecretGrantDialogs.CanManage(Context);
        }

        private string? KeyPage()
        {
            string? page = Entity?.Key?.KeyPageUrl;
            return String.IsNullOrEmpty(page) ? null : page;
        }

        #endregion
    }
}
