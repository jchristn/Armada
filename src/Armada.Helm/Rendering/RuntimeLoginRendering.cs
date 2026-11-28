namespace Armada.Helm.Rendering
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Spectre.Console;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Console rendering for runtime logins: the list table, the detail view, usage windows and sign-in commands.
    /// Account emails are printed exactly as the server returns them (masked when the server's identity display
    /// setting masks them); no credential is ever part of a login response.
    /// </summary>
    public static class RuntimeLoginRendering
    {
        #region Public-Methods

        /// <summary>
        /// Where a login lives: "Admiral" for the Admiral host, otherwise the Harbor ID.
        /// </summary>
        /// <param name="harborId">Harbor ID, or null for the Admiral host.</param>
        /// <returns>Host label.</returns>
        public static string HostLabel(string? harborId)
        {
            return String.IsNullOrEmpty(harborId) ? "Admiral" : harborId;
        }

        /// <summary>
        /// Where a login lives: "Admiral" for the Admiral host, otherwise the Harbor's name when known, else its ID.
        /// </summary>
        /// <param name="harborId">Harbor ID, or null for the Admiral host.</param>
        /// <param name="harborNames">Harbor names by ID, or null.</param>
        /// <returns>Host label.</returns>
        public static string HostLabel(string? harborId, IReadOnlyDictionary<string, string>? harborNames)
        {
            if (String.IsNullOrEmpty(harborId)) return "Admiral";
            if (harborNames != null && harborNames.TryGetValue(harborId, out string? name) && !String.IsNullOrEmpty(name)) return name;
            return harborId;
        }

        /// <summary>
        /// Where a login lives: the Admiral's <see cref="RuntimeLogin.HostName"/> when present, otherwise
        /// <see cref="HostLabel(string, IReadOnlyDictionary{string, string})"/>.
        /// </summary>
        /// <param name="login">Login.</param>
        /// <param name="harborNames">Harbor names by ID, used when the Admiral sent no host name.</param>
        /// <returns>Host label.</returns>
        /// <exception cref="ArgumentNullException">When login is null.</exception>
        public static string HostLabel(RuntimeLogin login, IReadOnlyDictionary<string, string>? harborNames)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            return String.IsNullOrWhiteSpace(login.HostName) ? HostLabel(login.HarborId, harborNames) : login.HostName;
        }

        /// <summary>
        /// How to name a login in a follow-up command: its name, quoted when it has spaces or quotes.
        /// </summary>
        /// <param name="name">Login name.</param>
        /// <returns>Command argument text.</returns>
        public static string CommandArgument(string name)
        {
            if (String.IsNullOrEmpty(name)) return "\"\"";
            if (name.IndexOfAny(new[] { ' ', '\t', '"', '\'' }) < 0) return name;
            return "\"" + name.Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
        }

        /// <summary>
        /// Write a command on its own indented line, straight to the output, so the console never inserts line breaks
        /// into a command meant for copying however narrow the terminal is.
        /// </summary>
        /// <param name="command">Command text.</param>
        public static void WriteCommand(string command)
        {
            AnsiConsole.Profile.Out.Writer.WriteLine("    " + (command ?? ""));
            AnsiConsole.Profile.Out.Writer.Flush();
        }

        /// <summary>
        /// How to name a harness in a follow-up command (<c>--runtime claude</c>).
        /// </summary>
        /// <param name="runtime">Runtime.</param>
        /// <returns>Command argument text.</returns>
        public static string RuntimeArgument(AgentRuntimeEnum runtime)
        {
            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode: return "claude";
                case AgentRuntimeEnum.Antigravity: return "agy";
                default: return runtime.ToString().ToLowerInvariant();
            }
        }

        /// <summary>
        /// The identity a login runs as, as the dashboard shows it: the account email when the harness reported one,
        /// otherwise the login name.
        /// </summary>
        /// <param name="login">Login.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">When login is null.</exception>
        public static string Identity(RuntimeLogin login)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            return String.IsNullOrWhiteSpace(login.AccountEmail) ? login.Name : login.AccountEmail.Trim();
        }

        /// <summary>
        /// "account (name)" when the login name differs from the account, otherwise the account alone (or the name
        /// when no account was observed).
        /// </summary>
        /// <param name="login">Login.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">When login is null.</exception>
        public static string IdentityWithName(RuntimeLogin login)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            string identity = Identity(login);
            return String.Equals(identity, login.Name.Trim(), StringComparison.OrdinalIgnoreCase) ? identity : identity + " (" + login.Name + ")";
        }

        /// <summary>
        /// Label of a usage window: "5-hour" and "Weekly" for the plan windows, otherwise the window's own name.
        /// </summary>
        /// <param name="window">Window.</param>
        /// <returns>Label.</returns>
        /// <exception cref="ArgumentNullException">When window is null.</exception>
        public static string WindowLabel(UsageWindow window)
        {
            if (window == null) throw new ArgumentNullException(nameof(window));
            string name = window.Name ?? "";
            if (window.WindowMinutes == 300 || name.IndexOf("five_hour", StringComparison.OrdinalIgnoreCase) >= 0) return "5-hour";
            if (window.WindowMinutes == 10080 || name.IndexOf("seven_day", StringComparison.OrdinalIgnoreCase) >= 0) return "Weekly";
            return name.Length > 0 ? name : "-";
        }

        /// <summary>
        /// The percent left of a window from its used percent, as text ("62%"), or "-" when unknown.
        /// </summary>
        /// <param name="usedPercent">Used percent, or null.</param>
        /// <returns>Text.</returns>
        public static string LeftText(double? usedPercent)
        {
            if (!usedPercent.HasValue) return "-";
            return Math.Round(100 - Math.Max(0, Math.Min(100, usedPercent.Value))).ToString("0", CultureInfo.InvariantCulture) + "%";
        }

        /// <summary>
        /// How long ago a time was, in short words ("just now", "5m ago", "3h ago", "2d ago").
        /// </summary>
        /// <param name="utc">Time (UTC).</param>
        /// <param name="nowUtc">Now (UTC).</param>
        /// <returns>Text.</returns>
        public static string Ago(DateTime utc, DateTime nowUtc)
        {
            TimeSpan age = nowUtc - utc;
            if (age.TotalMinutes < 1) return "just now";
            if (age.TotalHours < 1) return ((int)age.TotalMinutes).ToString(CultureInfo.InvariantCulture) + "m ago";
            if (age.TotalDays < 1) return ((int)age.TotalHours).ToString(CultureInfo.InvariantCulture) + "h ago";
            return ((int)age.TotalDays).ToString(CultureInfo.InvariantCulture) + "d ago";
        }

        /// <summary>
        /// A login summary as the dashboard names it: the account, with the login name in parentheses when it differs,
        /// or the name alone when no account was observed.
        /// </summary>
        /// <param name="summary">Login summary.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">When summary is null.</exception>
        public static string SummaryText(RuntimeLoginSummary summary)
        {
            if (summary == null) throw new ArgumentNullException(nameof(summary));
            if (String.IsNullOrWhiteSpace(summary.AccountEmail)) return summary.Name;
            string account = summary.AccountEmail.Trim();
            return String.Equals(account, summary.Name.Trim(), StringComparison.OrdinalIgnoreCase) ? account : account + " (" + summary.Name + ")";
        }

        /// <summary>
        /// Display name of a harness runtime ("Claude Code", "Codex").
        /// </summary>
        /// <param name="runtime">Runtime.</param>
        /// <returns>Text.</returns>
        public static string RuntimeText(AgentRuntimeEnum runtime)
        {
            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode: return "Claude Code";
                case AgentRuntimeEnum.ApiEndpoint: return "API Endpoint";
                case AgentRuntimeEnum.OpenCode: return "OpenCode";
                case AgentRuntimeEnum.Pi: return "pi";
                case AgentRuntimeEnum.Antigravity: return "Antigravity";
                default: return runtime.ToString();
            }
        }

        /// <summary>
        /// A used percent as text ("38%"), or "-" when unknown.
        /// </summary>
        /// <param name="usedPercent">Used percent, or null.</param>
        /// <returns>Text.</returns>
        public static string PercentText(double? usedPercent)
        {
            if (!usedPercent.HasValue) return "-";
            return Math.Round(Math.Max(0, Math.Min(100, usedPercent.Value))).ToString("0", CultureInfo.InvariantCulture) + "%";
        }

        /// <summary>
        /// A host platform in words, or an empty string when unknown.
        /// </summary>
        /// <param name="platform">Platform.</param>
        /// <returns>Text.</returns>
        public static string PlatformText(HostPlatformEnum platform)
        {
            switch (platform)
            {
                case HostPlatformEnum.MacOs: return "macOS";
                case HostPlatformEnum.Windows: return "Windows";
                case HostPlatformEnum.Linux: return "Linux";
                default: return "";
            }
        }

        /// <summary>
        /// Operator text for a login mode.
        /// </summary>
        /// <param name="mode">Mode.</param>
        /// <returns>Text.</returns>
        public static string ModeText(RuntimeLoginModeEnum mode)
        {
            switch (mode)
            {
                case RuntimeLoginModeEnum.HostDefault: return "Host default";
                case RuntimeLoginModeEnum.ApiKey: return "API key";
                default: return "Own directory";
            }
        }

        /// <summary>
        /// Operator text for a login status, readable without color.
        /// </summary>
        /// <param name="status">Status.</param>
        /// <returns>Text.</returns>
        public static string StatusText(RuntimeLoginStatusEnum status)
        {
            switch (status)
            {
                case RuntimeLoginStatusEnum.SignedIn: return "Signed in";
                case RuntimeLoginStatusEnum.SignedOut: return "Signed out";
                case RuntimeLoginStatusEnum.Expired: return "Expired";
                case RuntimeLoginStatusEnum.Unreachable: return "Host unreachable";
                case RuntimeLoginStatusEnum.Error: return "Check failed";
                default: return "Not verified";
            }
        }

        /// <summary>
        /// Status as Spectre markup: the text in a color that matches its severity.
        /// </summary>
        /// <param name="status">Status.</param>
        /// <returns>Markup.</returns>
        public static string StatusMarkup(RuntimeLoginStatusEnum status)
        {
            string color;
            switch (status)
            {
                case RuntimeLoginStatusEnum.SignedIn: color = "green"; break;
                case RuntimeLoginStatusEnum.Unverified: color = "grey"; break;
                case RuntimeLoginStatusEnum.Unreachable: color = "gold1"; break;
                default: color = "red"; break;
            }

            return "[" + color + "]" + Markup.Escape(StatusText(status)) + "[/]";
        }

        /// <summary>
        /// Write one page of logins as a table.
        /// </summary>
        /// <param name="page">Page of logins.</param>
        /// <exception cref="ArgumentNullException">When page is null.</exception>
        public static void WriteTable(EnumerationResult<RuntimeLogin> page)
        {
            WriteTable(page, null);
        }

        /// <summary>
        /// Write one page of logins as a table, naming Harbor hosts from <paramref name="harborNames"/>.
        /// </summary>
        /// <param name="page">Page of logins.</param>
        /// <param name="harborNames">Harbor names by ID, or null to show Harbor IDs.</param>
        /// <exception cref="ArgumentNullException">When page is null.</exception>
        public static void WriteTable(EnumerationResult<RuntimeLogin> page, IReadOnlyDictionary<string, string>? harborNames)
        {
            if (page == null) throw new ArgumentNullException(nameof(page));
            TableRenderer.RenderPaginationHeader(page.PageNumber, page.TotalPages, page.TotalRecords, page.TotalMs);
            Table table = TableRenderer.CreateTable("Runtime logins", null);
            // Four columns so an 80-column terminal shows every row whole: the name commands take, with the account
            // under it when they differ; the harness over the host; the status over the last check; what is left of
            // the 5-hour and weekly limits (as the dashboard shows it). IDs are in --json.
            table.AddColumn(new TableColumn("[bold]Name[/]").NoWrap());
            table.AddColumn(new TableColumn("[bold]Harness / host[/]"));
            table.AddColumn(new TableColumn("[bold]Status[/]").NoWrap());
            table.AddColumn(new TableColumn("[bold]Left[/]\n[bold]5h / wk[/]").NoWrap());
            bool anyUsage = false;
            DateTime now = DateTime.UtcNow;
            foreach (RuntimeLogin login in page.Objects)
            {
                if (login.Usage != null && login.Usage.SnapshotCount > 0) anyUsage = true;
                string stale = login.Usage != null && login.Usage.Stale && login.Usage.SnapshotCount > 0 ? "\n[dim]stale[/]" : "";
                string verified = login.LastVerifiedUtc.HasValue ? "checked " + Ago(login.LastVerifiedUtc.Value, now) : "never checked";
                string identity = Identity(login);
                string account = String.Equals(identity, login.Name.Trim(), StringComparison.OrdinalIgnoreCase) ? "" : "\n[dim]" + Markup.Escape(identity) + "[/]";
                if (account.Length == 0 && login.Mode == RuntimeLoginModeEnum.ApiKey) account = "\n[dim]" + AccountMarkup(login) + "[/]";
                table.AddRow(
                    "[bold]" + Markup.Escape(login.Name) + "[/]" + (login.Active ? "" : " [gold1](inactive)[/]") + account,
                    Markup.Escape(RuntimeText(login.Runtime)) + "\n[dim]on " + Markup.Escape(HostLabel(login, harborNames)) + "[/]",
                    StatusMarkup(login.Status) + "\n[dim]" + verified + "[/]",
                    LeftText(login.Usage?.FiveHourUsedPercent) + " / " + LeftText(login.Usage?.WeeklyUsedPercent) + stale);
            }

            AnsiConsole.Write(table);
            if (!anyUsage) AnsiConsole.MarkupLine("[dim]No usage captured yet; it appears after a captain on a login runs or captures.[/]");
            AnsiConsole.MarkupLine("[dim]Commands take a name or an ID; --json shows the IDs. Sort with --sort weekly (least left first).[/]");
        }

        /// <summary>
        /// Write one login's detail, its latest usage and its bound captains.
        /// </summary>
        /// <param name="login">Login.</param>
        /// <param name="usage">Latest usage, or null when it could not be read.</param>
        /// <param name="captains">Bound captains, or null when they could not be read.</param>
        /// <exception cref="ArgumentNullException">When login is null.</exception>
        public static void WriteDetail(RuntimeLogin login, RuntimeLoginUsage? usage, EnumerationResult<Captain>? captains)
        {
            WriteDetail(login, usage, captains, null);
        }

        /// <summary>
        /// Write one login's detail, its latest usage and its bound captains, naming a Harbor host from
        /// <paramref name="harborNames"/>.
        /// </summary>
        /// <param name="login">Login.</param>
        /// <param name="usage">Latest usage, or null when it could not be read.</param>
        /// <param name="captains">Bound captains, or null when they could not be read.</param>
        /// <param name="harborNames">Harbor names by ID, or null to show the Harbor ID.</param>
        /// <exception cref="ArgumentNullException">When login is null.</exception>
        public static void WriteDetail(RuntimeLogin login, RuntimeLoginUsage? usage, EnumerationResult<Captain>? captains, IReadOnlyDictionary<string, string>? harborNames)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            Table facts = TableRenderer.CreateTable("Runtime login " + login.Name, null);
            facts.AddColumn("Field");
            facts.AddColumn("Value");
            facts.AddRow("Id", Markup.Escape(login.Id));
            facts.AddRow("Runtime", Markup.Escape(RuntimeText(login.Runtime)));
            facts.AddRow("Account", AccountMarkup(login));
            if (!String.IsNullOrEmpty(login.AccountOrganization)) facts.AddRow("Organization", Markup.Escape(login.AccountOrganization));
            if (!String.IsNullOrEmpty(login.AccountPlan)) facts.AddRow("Plan", Markup.Escape(login.AccountPlan));
            facts.AddRow("Host", Markup.Escape(HostLabel(login, harborNames) + (PlatformText(login.HostPlatform).Length == 0 ? "" : " (" + PlatformText(login.HostPlatform) + ")")));
            facts.AddRow("Mode", Markup.Escape(ModeText(login.Mode)));
            if (!String.IsNullOrEmpty(login.ConfigDirectory)) facts.AddRow("Directory", Markup.Escape(login.ConfigDirectory));
            if (login.Mode == RuntimeLoginModeEnum.ApiKey)
                facts.AddRow("API key", login.HasApiKey ? Markup.Escape("set, ends in " + (login.ApiKeyPreview ?? "????")) : "[red]not set[/] [dim](armada runtime-login set-key)[/]");
            facts.AddRow("Status", StatusMarkup(login.Status) + (String.IsNullOrEmpty(login.StatusDetail) ? "" : " " + Markup.Escape(login.StatusDetail)));
            facts.AddRow("Accepts new missions", login.Active ? "Yes" : "No (drained)");
            facts.AddRow("Concurrency cap", login.MaxConcurrentMissions.HasValue ? login.MaxConcurrentMissions.Value.ToString(CultureInfo.InvariantCulture) : "Unlimited");
            facts.AddRow("Last verified (UTC)", login.LastVerifiedUtc.HasValue ? login.LastVerifiedUtc.Value.ToString("u", CultureInfo.InvariantCulture) : "Never");
            if (login.LoginExpiresUtc.HasValue) facts.AddRow("Sign-in expires (UTC)", login.LoginExpiresUtc.Value.ToString("u", CultureInfo.InvariantCulture));
            if (!String.IsNullOrEmpty(login.Notes)) facts.AddRow("Notes", Markup.Escape(login.Notes));
            AnsiConsole.Write(facts);

            if (usage != null) WriteUsage(usage);

            if (captains != null)
            {
                if (captains.Objects.Count == 0)
                {
                    AnsiConsole.MarkupLine("[dim]No captains run as this login. Bind one with: armada captain update <captain> --login " + Markup.Escape(RuntimeLoginRendering.CommandArgument(login.Name)) + "[/]");
                }
                else
                {
                    Table bound = TableRenderer.CreateTable("Bound captains (" + captains.TotalRecords.ToString(CultureInfo.InvariantCulture) + ")", null);
                    bound.AddColumn("Name");
                    bound.AddColumn("State");
                    bound.AddColumn("Id");
                    foreach (Captain captain in captains.Objects)
                        bound.AddRow(Markup.Escape(captain.Name), Markup.Escape(captain.State.ToString()), "[dim]" + Markup.Escape(captain.Id) + "[/]");
                    AnsiConsole.Write(bound);
                }
            }
        }

        /// <summary>
        /// Write the latest usage windows (five-hour, weekly and model windows) of a login's accounts.
        /// </summary>
        /// <param name="usage">Usage.</param>
        /// <exception cref="ArgumentNullException">When usage is null.</exception>
        public static void WriteUsage(RuntimeLoginUsage usage)
        {
            if (usage == null) throw new ArgumentNullException(nameof(usage));
            List<UsageWindow> windows = usage.Snapshots.Count == 0 ? new List<UsageWindow>() : usage.Snapshots[0].Windows;
            if (windows.Count == 0)
            {
                AnsiConsole.MarkupLine("[dim]No usage captured for this login yet.[/]");
                return;
            }

            Table table = TableRenderer.CreateTable("Usage" + (usage.Snapshots[0].Stale ? " (stale)" : ""), null);
            table.AddColumn("Window");
            table.AddColumn("Used");
            table.AddColumn("Left");
            table.AddColumn("Resets (UTC)");
            foreach (UsageWindow window in windows)
            {
                string used = window.UsedPercent.HasValue ? window.UsedPercent.Value.ToString("0", CultureInfo.InvariantCulture) + "%" : "Unknown";
                string left = window.UsedPercent.HasValue ? Math.Max(0, 100 - window.UsedPercent.Value).ToString("0", CultureInfo.InvariantCulture) + "%" : "Unknown";
                table.AddRow(Markup.Escape(WindowLabel(window) + (String.IsNullOrEmpty(window.Model) ? "" : " (" + window.Model + ")")), used, left,
                    window.ResetsUtc.HasValue ? window.ResetsUtc.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : "-");
            }

            AnsiConsole.Write(table);
        }

        /// <summary>
        /// Write the commands that sign a login in on its host, the host's preferred shell first.
        /// </summary>
        /// <param name="signIn">Sign-in instructions.</param>
        /// <exception cref="ArgumentNullException">When signIn is null.</exception>
        public static void WriteSignIn(RuntimeLoginSignIn signIn)
        {
            WriteSignIn(signIn, null);
        }

        /// <summary>
        /// Write the commands that sign a login in on its host, the host's preferred shell first, naming the login by
        /// <paramref name="loginHandle"/> (its name) in follow-up commands.
        /// </summary>
        /// <param name="signIn">Sign-in instructions.</param>
        /// <param name="loginHandle">Login name for follow-up commands, or null to use the ID.</param>
        /// <exception cref="ArgumentNullException">When signIn is null.</exception>
        public static void WriteSignIn(RuntimeLoginSignIn signIn, string? loginHandle)
        {
            if (signIn == null) throw new ArgumentNullException(nameof(signIn));
            if (signIn.Commands.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]The host returned no sign-in command for this login.[/]");
            }
            else
            {
                AnsiConsole.MarkupLine("Run this on the login's host" + (PlatformText(signIn.HostPlatform).Length == 0 ? "" : " (" + Markup.Escape(PlatformText(signIn.HostPlatform)) + ")") + " and finish the sign-in in the browser:");
                for (int i = 0; i < signIn.Commands.Count; i++)
                {
                    RuntimeLoginShellCommand command = signIn.Commands[i];
                    if (i == 1) AnsiConsole.MarkupLine("[dim]Other shells:[/]");
                    AnsiConsole.MarkupLine("  [dim]" + Markup.Escape(ShellText(command.Shell)) + ":[/]");
                    WriteCommand(command.Command);
                }
            }

            foreach (string note in signIn.Notes) AnsiConsole.MarkupLine("[dim]" + Markup.Escape(note) + "[/]");
            if (signIn.CanOpenTerminal)
            {
                AnsiConsole.MarkupLine("Or let the host open a terminal with the command ready:");
                WriteCommand("armada runtime-login open-terminal " + (String.IsNullOrEmpty(loginHandle) ? signIn.LoginId : loginHandle));
            }
        }

        #endregion

        #region Private-Methods

        private static string AccountMarkup(RuntimeLogin login)
        {
            if (!String.IsNullOrEmpty(login.AccountEmail)) return Markup.Escape(login.AccountEmail);
            if (login.Mode == RuntimeLoginModeEnum.ApiKey) return login.HasApiKey ? Markup.Escape("API key ..." + (login.ApiKeyPreview ?? "")) : "[dim]no key[/]";
            return "[dim]unknown[/]";
        }

        private static string ShellText(HostShellEnum shell)
        {
            switch (shell)
            {
                case HostShellEnum.PowerShell: return "PowerShell";
                case HostShellEnum.Cmd: return "Command Prompt";
                default: return "Terminal (bash, zsh)";
            }
        }

        #endregion
    }
}
