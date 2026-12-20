namespace Armada.Tui.Screens.Publishing
{
    using System;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;
    using TUIKit;
    using TUIKit.Input;

    /// <summary>
    /// What a release of a vessel would do, and what is still missing: the number, where it goes, what cannot be undone, the files, the keys and the
    /// commands. Reading it starts nothing; <c>s</c> goes on to the question whether to start.
    /// </summary>
    public class ReleasePlanModal : ViewerModal
    {
        #region Private-Members

        private readonly TuiContext _Context;
        private readonly Action _Start;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <param name="vesselName">Vessel.</param>
        /// <param name="preview">Plan.</param>
        /// <param name="start">Called when the person wants to start one.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ReleasePlanModal(TuiContext context, string vesselName, ReleasePreview preview, Action start)
            : base((context ?? throw new ArgumentNullException(nameof(context))).Loc.T("What would be published") + ": " + vesselName, new LinkDetailView(), context.Loc, context.Theme.Current)
        {
            ArgumentNullException.ThrowIfNull(preview);
            _Context = context;
            _Start = start ?? throw new ArgumentNullException(nameof(start));
            Fill((LinkDetailView)Viewer, preview);
            CopyRequested += (s, e) => context.Clipboard.Copy(((LinkDetailView)Viewer).CurrentValue() ?? "", "Value");
            FooterHint = " s " + T("Start a release") + "  Enter " + T("Open|verb") + "  Esc " + T("Close") + " ";
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc/>
        public override bool HandleKey(KeyEvent key)
        {
            if (key.Code != KeyCode.Character || key.Modifiers != KeyModifiers.None || key.Rune != 's') return base.HandleKey(key);
            RequestClose(null);
            _Context.Dispatcher.Post(_Start);
            return true;
        }

        #endregion

        #region Private-Methods

        private void Fill(LinkDetailView view, ReleasePreview preview)
        {
            int missing = preview.Conditions.Count(c => !c.Holds);
            bool unchanged = preview.Proposal?.TotalChanges == 0;
            view.Row("Ready to publish", preview.Ready ? T("Yes") : unchanged && missing == 0 ? T("Nothing changed since the last release, so there is nothing to release.") : _Context.Loc.T("Not yet. Still missing: {{count}}", LocalizationArgs.Of("count", missing)), t => preview.Ready ? t.Success : t.Warning);
            if (preview.Proposal != null)
            {
                view.Row("Version", (preview.Proposal.CurrentVersion ?? T("No release yet")) + " -> " + preview.Proposal.Version + "  (" + T(PublishingText.Bump(preview.Proposal.Bump)) + ")");
                view.Row("Why this number", preview.Proposal.Reason);
            }

            string forever = PublishingText.Permanence(_Context.Loc, preview.PermanenceNote);
            view.Row("What cannot be undone", forever.Length > 0 ? forever : "-", t => t.Warning);
            if (preview.FirstRelease) view.Row("First release", T("The name of the package is taken for good by this release."), t => t.Warning);
            view.Section("Where it goes");
            if (preview.Packages.Count == 0) view.Link("", T("No package is set up for this vessel. Add one at a registry."), () => Go(Routing.TabLinks.RegistriesPath));
            foreach (ReleaseApprovalLine package in preview.Packages) view.Row("", package.Label + (String.IsNullOrEmpty(package.Detail) ? "" : "  " + package.Detail));
            view.Section("What it needs");
            foreach (ReleaseConditionResult condition in preview.Conditions.OrderBy(c => c.Holds))
            {
                string? address = condition.Holds ? null : PublishingText.FixedAt(condition, preview.EmployeeId, preview.VesselId);
                string text = condition.Holds ? "+ " + T("Ready") : "! " + condition.Message;
                if (address == null) view.Row(PublishingText.Condition(condition.Condition), text, condition.Holds ? t => t.Success : t => t.Warning);
                else view.Link(PublishingText.Condition(condition.Condition), text + "  (Enter: " + T("put it right") + ")", () => Go(address));
            }

            if (preview.Secrets.Count > 0) view.Section("Keys");
            foreach (ReleaseSecretPreview secret in preview.Secrets)
                view.Row(secret.SecretName ?? T("No key"), T(secret.Granted ? "Granted" : "Not granted") + (secret.Variable == null ? ", " + T("Armada pushes by itself") : ", " + secret.Variable) + (String.IsNullOrEmpty(secret.KeyReach) ? "" : ". " + secret.KeyReach), secret.Granted ? null : t => t.Warning);
            if (preview.Files.Count > 0) view.Section("Files that change");
            foreach (ReleaseApprovalLine file in preview.Files) view.Row("", file.Label);
            if (preview.Commands.Count > 0) view.Section("Commands it runs");
            foreach (ReleaseCommandPreview command in preview.Commands) view.Row(PublishingText.Stage(command.Stage), command.Command, t => t.Code);
            if (preview.Dependents.Count > 0) view.Section("Repositories that use it");
            foreach (ReleaseDependent dependent in preview.Dependents) view.Row("", dependent.Name + (String.IsNullOrEmpty(dependent.Detail) ? "" : "  " + dependent.Detail));
        }

        private void Go(string address)
        {
            RequestClose(null);
            _Context.Dispatcher.Post(() => _Context.Navigate(address));
        }

        #endregion
    }
}
