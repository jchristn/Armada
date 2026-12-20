namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Models;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// What an employee may do without asking, what it asks for first, and what its authority cannot stop, in words. Every form
    /// that gives authority shows it. Thread-safe (stateless).
    /// </summary>
    public static class AuthorityPreviewText
    {
        #region Public-Methods

        /// <summary>
        /// Write the preview into a detail view.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <param name="view">View; rows are added at its end.</param>
        /// <param name="preview">Preview.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Fill(TuiContext context, LinkDetailView view, AuthorityPreview preview)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(view);
            ArgumentNullException.ThrowIfNull(preview);
            ITextLocalizer loc = context.Loc;
            ExecutiveCaptains? captains = (preview as ExecutivePreview)?.Captains;
            if (captains != null && captains.SupportApproval == 0)
            {
                view.Row("", loc.T(captains.Allowed == 0 ? "No captain can run this executive yet." : "None of these captains can wait for your approval, so they cannot run an executive.") + " "
                    + loc.T("Add a captain that uses one of these: {{runtimes}}.", LocalizationArgs.Of("runtimes", String.Join(", ", captains.SupportedRuntimes))), t => t.Warning);
            }

            List<AuthorityPreviewLine> allowed = preview.Lines.Where(l => l.WithoutAsking).ToList();
            view.Section("Without asking you");
            if (allowed.Count == 0) view.Row("", loc.T("Nothing. It can read and suggest, and it asks before anything else."));
            Lines(loc, view, allowed);
            List<AuthorityPreviewLine> asks = preview.Lines.Where(l => !l.WithoutAsking && !l.CaptainsCanAnyway && l.CanBeGranted).ToList();
            if (asks.Count > 0) view.Section("Asks you first");
            Lines(loc, view, asks);
            List<AuthorityPreviewLine> anyway = preview.Lines.Where(l => !l.WithoutAsking && l.CaptainsCanAnyway).ToList();
            if (anyway.Count > 0)
            {
                view.Section("Asks first, but a captain can get around it");
                view.Row("", loc.T("You have a captain that runs every command without asking. Such a captain can do this on its own computer whatever you choose here."), t => t.Muted);
                Lines(loc, view, anyway);
            }

            ContainmentStatement? containment = preview.Containment;
            if (containment != null)
            {
                view.Section("What protects your computer");
                view.Row("", ServerWords.Say(loc, containment.ProtectsKey, null, containment.Protects));
                view.Row("", ServerWords.Say(loc, containment.ReasonKey, containment.ReasonParams, containment.Reason), t => t.Muted);
                if (!String.IsNullOrEmpty(containment.Recommendation)) view.Row("", ServerWords.Say(loc, containment.RecommendationKey, null, containment.Recommendation));
            }

            if (preview.NotCovered.Count > 0) view.Section("What these choices do not cover");
            foreach (string text in preview.NotCovered) view.Row("", loc.T(text), t => t.Muted);
        }

        /// <summary>
        /// The limits of a line, for example where and how many.
        /// </summary>
        /// <param name="loc">Localizer, or null for English.</param>
        /// <param name="line">Line.</param>
        /// <returns>Text, empty without limits.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="line"/> is null.</exception>
        public static string Limits(ITextLocalizer? loc, AuthorityPreviewLine line)
        {
            ArgumentNullException.ThrowIfNull(line);
            return String.Join(" ", line.Grants.SelectMany(g => g.Limits).Select(l => ServerWords.Say(loc, l.TextKey, l.TextParams, l.Text)));
        }

        #endregion

        #region Private-Methods

        private static void Lines(ITextLocalizer loc, LinkDetailView view, List<AuthorityPreviewLine> lines)
        {
            foreach (AuthorityPreviewLine line in lines)
            {
                string limits = Limits(loc, line);
                string name = loc.T(PermissionText.Name(line.Kind));
                view.Row("", "- " + (limits.Length > 0 ? name + ": " + limits : name));
            }
        }

        #endregion
    }
}
