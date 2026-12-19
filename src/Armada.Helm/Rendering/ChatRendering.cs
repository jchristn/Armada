namespace Armada.Helm.Rendering
{
    using System;
    using System.Globalization;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Commands;
    using Armada.Helm.Infrastructure;
    using Armada.Tui.Screens.ChatSetup;
    using Armada.Tui.Widgets;
    using Spectre.Console;

    /// <summary>
    /// Writes chat connections and links in the words of the TUI and the dashboard.
    /// </summary>
    internal static class ChatRendering
    {
        internal static string Colored(string text, StatusSeverityEnum severity)
        {
            string color = severity == StatusSeverityEnum.Error ? "red" : severity == StatusSeverityEnum.Warning ? "gold1" : severity == StatusSeverityEnum.Success ? "green" : "dim";
            return "[" + color + "]" + Markup.Escape(text) + "[/]";
        }

        // The state, with what helps on the lines below it.
        internal static string State(ChatConnection connection)
        {
            string state = Colored(ChatWords.State(OrganizationWords.English, connection, out StatusSeverityEnum severity), severity);
            string? reason = ChatWords.Reason(OrganizationWords.English, connection, DateTime.UtcNow);
            return reason == null ? state : state + "\n" + Markup.Escape(reason);
        }

        internal static void WriteConnection(ChatConnection connection)
        {
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(connection.Name) + "[/] (" + Markup.Escape(ChatWords.Provider(connection.Provider)) + ", " + connection.Id + "): " + Colored(ChatWords.State(OrganizationWords.English, connection, out StatusSeverityEnum severity), severity));
            string? reason = ChatWords.Reason(OrganizationWords.English, connection, DateTime.UtcNow);
            if (reason != null) AnsiConsole.MarkupLine("  " + Markup.Escape(reason));
            if (connection.Provider == ChatProviderEnum.Teams) AnsiConsole.MarkupLine("  " + Markup.Escape(ChatWords.Delivery(connection.Delivery)));
            if (connection.InboundPath != null) AnsiConsole.MarkupLine("  The app package and the messaging endpoint of the bot: armada chat manifest Teams --connection " + connection.Id);
            if (!connection.HasCredentials) AnsiConsole.MarkupLine("  [red]Its credentials are missing.[/] Enter them with: armada chat connection update " + connection.Id + " --replace-credentials");
            if (connection.SecretExpiresUtc.HasValue) AnsiConsole.MarkupLine("  The client secret ends on " + connection.SecretExpiresUtc.Value.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + (connection.SecretExpiresUtc.Value < DateTime.UtcNow.AddDays(14) ? ". [gold1]Make a new one and enter it with: armada chat connection update " + connection.Id + " --replace-credentials[/]" : "."));
            if (connection.MissingPermissions.Count > 0) AnsiConsole.MarkupLine("  [gold1]The app was not allowed everything. What does not work without it:[/]");
            foreach (ChatMissingPermission missing in connection.MissingPermissions) AnsiConsole.MarkupLine("    " + Markup.Escape(missing.Permission) + ": " + Markup.Escape(missing.Effect));
            if (connection.LastEventUtc.HasValue) AnsiConsole.MarkupLine("  Last message " + ListNotes.When(connection.LastEventUtc));
        }

        // One sentence for a link: what it is for, what it hears and how much it shows.
        internal static string Sentence(ChatLink link, string? employee)
        {
            return ChatWords.Purpose(OrganizationWords.English, link, employee) + ". " + (ChatWords.Listens(link) ? ChatWords.Listen(link.Listen) + ". " : "") + ChatWords.Show(link.Show) + "."
                + (link.Posters == ChatPostersEnum.NamedPeople ? " Only " + link.UserIds.Count + " named may write." : "") + (link.HasOutsidePeople ? " People from outside read it." : "") + (link.OutsidersMayWake ? " People who have not linked an account may wake it." : "")
                + (link.Kind == ChatLinkKindEnum.NeedsYou ? " " + ChatWords.Answers(OrganizationWords.English, link) + "." : "");
        }

        internal static void WriteLink(ChatLink link, EntityNames names)
        {
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(ChatWords.Channel(OrganizationWords.English, link.ChannelId, link.ChannelName)) + "[/] (" + link.Id + ")" + (link.Enabled ? "" : " [gold1]Turned off[/]"));
            AnsiConsole.MarkupLine("  For: " + Markup.Escape(ChatWords.Purpose(OrganizationWords.English, link, names.Of(link.EmployeeId))));
            if (ChatWords.Listens(link)) AnsiConsole.MarkupLine("  Listens to: " + Markup.Escape(ChatWords.Listen(link.Listen)));
            AnsiConsole.MarkupLine("  Shows: " + Markup.Escape(ChatWords.Show(link.Show)));
            AnsiConsole.MarkupLine("  May write: " + Markup.Escape(ChatWords.Posters(link.Posters)) + (link.Posters == ChatPostersEnum.NamedPeople ? ": " + Markup.Escape(String.Join(", ", link.UserIds.Select(names.Of))) : ""));
            if (link.OutsidersMayWake) AnsiConsole.MarkupLine("  People who have not linked an account may wake it. It reads what they write as information, never as an order.");
            if (link.Kind == ChatLinkKindEnum.NeedsYou)
                AnsiConsole.MarkupLine("  Answered in chat: " + (link.AnswerKinds.Count == 0 ? "nothing, only in Armada" : Markup.Escape(String.Join(", ", link.AnswerKinds.Select(k => ChatWords.AnswerKind(k) + " (" + k + ")")))));
            WriteOutside(link);
        }

        internal static void WriteOutside(ChatLink link)
        {
            if (link.HasOutsidePeople) AnsiConsole.MarkupLine("  [gold1]People from outside the organization read this channel. They can read everything that is posted here.[/]");
        }
    }
}
