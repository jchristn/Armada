namespace Armada.Tui.Screens.Admin
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;
    using TUIKit.Input;

    /// <summary>
    /// What the last upgrade changed for this person (dashboard <c>pages/WhatChanged.tsx</c>): what moved, how to sign
    /// in, which Harbors to update, and the stored report. Marks itself seen. A finding comes from the server as a
    /// catalog key with its values.
    /// </summary>
    public sealed class WhatChangedScreen : StackScreen
    {
        /// <summary>
        /// Address of the page.
        /// </summary>
        public const string Path = "/server?tab=what-changed";

        /// <summary>
        /// Header with the links of the page.
        /// </summary>
        public ScreenHeader Header { get; } = new ScreenHeader("What Changed");

        /// <summary>
        /// The text of the page.
        /// </summary>
        public MarkdownView Body { get; } = new MarkdownView();

        private readonly Button _Grant;

        /// <summary>
        /// Instantiate and load.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public WhatChangedScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
            Header.AddButton("Open Conversations", () => Context.Navigate(TabLinks.ExecutivesPath));
            Header.AddButton("Open Employees", () => Context.Navigate("/organization?tab=employees"));
            Header.AddButton("Open Harbors", () => Context.Navigate("/configuration?tab=harbors"));
            _Grant = Header.AddButton("Give a permission", () => GrantStartWork(), "g");
            _Grant.Visible = false;
            AddFixed(Header, w => Header.HeightFor(w));
            AddFill(Body);
            Scope.Focus(Body);
            Body.Markdown = T("Loading...");
            Load();
        }

        /// <summary>
        /// Let the built-in executive start work without asking, as its conversations could before the update. The form is
        /// filled in, and the person still confirms.
        /// </summary>
        /// <returns>The form, or null while the executives are not loaded.</returns>
        public FormModal? GrantStartWork()
        {
            Employee? executive = Context.Ask?.Executives.All.FirstOrDefault(e => e.IsBuiltIn);
            return executive == null ? null : new AuthorityDialogs(Context).Grant(executive.Id, executive.Name, AuthorityKindEnum.Dispatch, true);
        }

        /// <inheritdoc />
        public override IEnumerable<ArmadaCommand> Commands()
        {
            return new List<ArmadaCommand> { new ArmadaCommand("what-changed.grant", "Give a permission", CommandMenuEnum.Actions, () => GrantStartWork(), "g") { Group = "What Changed", IsEnabled = () => _Grant.Visible } };
        }

        /// <inheritdoc />
        /// <remarks>The page is one text to read: PgUp, PgDn, Home and End scroll it also while a header button has the focus.</remarks>
        public override bool HandleKey(KeyEvent key)
        {
            bool page = key.Modifiers == KeyModifiers.None
                && (key.Code == KeyCode.PageUp || key.Code == KeyCode.PageDown || key.Code == KeyCode.Home || key.Code == KeyCode.End);
            if (page && !Body.IsFocused) return Body.HandleKey(key);
            return base.HandleKey(key);
        }

        /// <inheritdoc />
        public override Action? RefreshAction()
        {
            return Load;
        }

        /// <remarks>Only a conversation acted through an authority; the findings of captains and vessels are about commands.</remarks>
        private static bool AskedNobody(UpgradeFinding finding)
        {
            return finding.Kind == UpgradeFindingKindEnum.AutoApprove && finding.Subject.StartsWith("conversation ", StringComparison.Ordinal);
        }

        private static string Plain(string text)
        {
            return text.Replace("*", "\\*").Replace("_", "\\_").Replace("`", "\\`");
        }

        private void Load()
        {
            _ = Task.Run(async () =>
            {
                string text;
                bool grant = false;
                try
                {
                    UpgradeReportPage? page = await Context.Client.Status.GetUpgradeReportAsync(CredentialClientEnum.Tui).ConfigureAwait(false);
                    text = Build(page);
                    grant = page?.Report?.Detail.Findings.Any(AskedNobody) == true;
                    if (page != null && page.Show) _ = ScreenOps.Quiet(Context, () => Context.Client.Status.MarkUpgradeReportSeenAsync(CredentialClientEnum.Tui), _ => { });
                }
                catch (Exception ex)
                {
                    text = T("Failed to load what changed.") + " " + ex.Message;
                }

                Context.Dispatcher.Post(() =>
                {
                    Body.Markdown = text;
                    _Grant.Visible = grant;
                });
            });
        }

        private string Build(UpgradeReportPage? page)
        {
            UpgradeReport? report = page?.Report;
            if (page == null || report == null) return T("This server has not been updated from an older version.");

            StringBuilder text = new StringBuilder();
            text.Append(Context.Loc.T("Armada was updated to version {{version}} on {{date}}. This page opens by itself once. You can always find it under Settings.", LocalizationArgs.Of("version", report.ToProductVersion ?? "-", "date", ScreenOps.DateTimeText(Context, report.CompletedUtc)))).Append("\n");
            Section(text, "What moved", null, new List<string>
            {
                Item("Your executive", "You now talk to an executive: an agent that answers, plans and sends out work. Your old conversations are still there."),
                Item("Employees", "Roles are now employees of a company, with the same instructions: Ask Armada is the CEO, Worker the Software Engineer and Judge the Code Reviewer. Old names keep working. You find everyone under Organization, on the Employees tab."),
                Item("Planning sessions", "You plan in a conversation. Ask your executive for a plan, then say what to change or tell it to start.")
            });
            Section(text, "Sign in again in the terminal", "The command line and the terminal app now sign in as you. Run this once on each computer where you use them:", new List<string> { "`armada login`" });
            text.Append('\n').Append(T("If other tools, such as Claude Code, use Armada on that computer, connect them again:")).Append("\n\n- `armada mcp install`\n");
            Section(text, "Harbors to update", "These computers get no work until you install the new version of Harbor on them.", page.Harbors.Select(h => Plain(h.Name)).ToList());

            List<UpgradeFinding> approvals = report.Detail.Findings.Where(f => f.Kind == UpgradeFindingKindEnum.AutoApprove).ToList();
            List<UpgradeFinding> settings = report.Detail.Findings.Where(f => IsSetting(f.Kind)).ToList();
            // "Harbors to update" above lists them as they are now; the finding repeats how they were.
            List<UpgradeFinding> others = report.Detail.Findings.Except(approvals).Except(settings).Where(f => f.Kind != UpgradeFindingKindEnum.Client || f.Subject != "Harbors").ToList();
            Section(text, "Please check", "The update could not settle these by itself.", Lines(others.Where(f => f.Severity != UpgradeFindingSeverityEnum.Info)));
            Section(text, "Acting without asking", "Armada could act without asking you in these places. Check that each one still does what you want.", Lines(approvals));
            if (approvals.Any(AskedNobody)) text.Append('\n').Append(T("To let your executive start work without asking again, press g. The form is filled in, and you confirm it.")).Append('\n');
            Section(text, "Settings that moved", "These settings have a new name or a new place.", Lines(settings));
            Section(text, "Good to know", "You do not have to do anything about these.", Lines(others.Where(f => f.Severity == UpgradeFindingSeverityEnum.Info)));
            Section(text, "Numbers that do not match", "Fewer or more records than expected were carried over. Keep your backup until you know why.", report.Detail.Mismatches.Select(Plain).ToList());
            Section(text, "Files with readable secrets", "These older files still hold passwords or keys. Delete them when you no longer need them.", report.Detail.ClearTextFiles.Select(Plain).ToList());
            Section(text, "Removed", "This version no longer uses these parts of the database.", report.Detail.Dropped.Select(Plain).ToList());
            if (page.Restricted) text.Append('\n').Append(T("You see the part about your own organization. A server administrator sees the whole report.")).Append('\n');
            return text.ToString();
        }

        private static bool IsSetting(UpgradeFindingKindEnum kind)
        {
            return kind == UpgradeFindingKindEnum.Setting || kind == UpgradeFindingKindEnum.SettingsTemplate || kind == UpgradeFindingKindEnum.MuxDirectory || kind == UpgradeFindingKindEnum.ProjectProfile;
        }

        private List<string> Lines(IEnumerable<UpgradeFinding> findings)
        {
            return findings.Select(f => "**" + Plain(ServerWords.Say(Context.Loc, f.SubjectKey, f.MessageParams, f.Subject)) + "**: " + Plain(ServerWords.Say(Context.Loc, f.MessageKey, f.MessageParams, f.Message))).ToList();
        }

        private string Item(string title, string description)
        {
            return "**" + T(title) + "**: " + T(description);
        }

        private void Section(StringBuilder text, string title, string? intro, List<string> items)
        {
            if (items.Count == 0) return;
            text.Append("\n## ").Append(T(title)).Append("\n\n");
            if (intro != null) text.Append(T(intro)).Append("\n\n");
            foreach (string item in items) text.Append("- ").Append(item).Append('\n');
        }
    }
}
