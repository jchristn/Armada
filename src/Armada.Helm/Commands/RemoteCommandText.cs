namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using Spectre.Console;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// What the remote commands print and parse.
    /// </summary>
    internal static class RemoteCommandText
    {
        internal static List<DutyEnum>? Duties(string[]? texts)
        {
            List<DutyEnum> duties = new List<DutyEnum>();
            foreach (string text in texts ?? Array.Empty<string>())
            {
                if (!Enum.TryParse(text, true, out DutyEnum duty))
                {
                    HelmConsole.Error.MarkupLine("[red]Unknown duty: " + Markup.Escape(text) + ". Duties: " + String.Join(", ", Enum.GetNames<DutyEnum>()) + "[/]");
                    return null;
                }

                duties.Add(duty);
            }

            return duties;
        }

        internal static void Write(string verb, RemoteEmployee remote)
        {
            AnsiConsole.MarkupLine("[green]" + Markup.Escape(verb) + "[/] " + Markup.Escape(remote.Employee.Name) + " [dim]" + Markup.Escape(remote.Employee.Id) + "[/], "
                + remote.Agent.Protocol + " at " + Markup.Escape(remote.Agent.Endpoint) + ", " + remote.Agent.State);
            if (remote.Agent.CardSigned) AnsiConsole.MarkupLine("  Card signature: " + (remote.Agent.CardVerified ? "[green]verified[/]" : "[red]not verified[/]"));
            if (remote.CardChanges.Count > 0)
            {
                AnsiConsole.MarkupLine("  [gold1]Its card changed.[/] Accept it with [bold]armada remote accept " + Markup.Escape(remote.Employee.Id) + " --card " + Markup.Escape(remote.PendingCardHash ?? "") + "[/]:");
                foreach (string change in remote.CardChanges) AnsiConsole.MarkupLine("    " + Markup.Escape(change));
            }

            if (remote.Agent.LastError != null) AnsiConsole.MarkupLine("  [red]Last error:[/] " + Markup.Escape(remote.Agent.LastError));
        }
    }
}
