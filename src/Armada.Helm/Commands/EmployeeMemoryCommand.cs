namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// <c>armada employee memory list|show|add|update|pin|unpin|remove</c>: an employee's notes (AG-5.22). The command name
    /// says which act it is.
    /// </summary>
    [Description("An employee's notes: list, show, add, update, pin, unpin and remove")]
    public class EmployeeMemoryCommand : EmployeeCommandBase<EmployeeMemorySettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeMemorySettings settings, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(settings);
            string act = context.Name;
            if (act != "list" && act != "add" && String.IsNullOrWhiteSpace(settings.MemoryId))
            {
                HelmConsole.Error.MarkupLine("[red]A note ID is required.[/]");
                return 1;
            }

            MemoryScopeEnum? scope = null;
            if (!String.IsNullOrWhiteSpace(settings.Scope))
            {
                if (!Enum.TryParse<MemoryScopeEnum>(settings.Scope, true, out MemoryScopeEnum parsedScope) || parsedScope == MemoryScopeEnum.Tenant)
                {
                    HelmConsole.Error.MarkupLine("[red]--scope must be Employee, Team or Organization.[/]");
                    return 1;
                }

                scope = parsedScope;
            }

            MemoryTypeEnum? type = null;
            if (!String.IsNullOrWhiteSpace(settings.Type))
            {
                if (!Enum.TryParse<MemoryTypeEnum>(settings.Type, true, out MemoryTypeEnum parsedType))
                {
                    HelmConsole.Error.MarkupLine("[red]--type must be Episodic, Semantic or Procedural.[/]");
                    return 1;
                }

                type = parsedType;
            }

            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (employee == null)
            {
                HelmConsole.Error.MarkupLine("[red]Employee not found.[/]");
                return 1;
            }

            string root = PathOf(employee) + "/memory";
            string notePath = root + "/" + Uri.EscapeDataString(settings.MemoryId ?? "");
            if (act == "list") return await ListAsync(settings, root, scope).ConfigureAwait(false);
            if (act == "show") return Show(settings, await GetAsync<Memory>(notePath).ConfigureAwait(false));
            if (act == "remove")
            {
                if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Delete note " + settings.MemoryId + " of " + employee.Name + "?",
                    "The employees that read it no longer get it. It cannot be brought back.")) return 1;

                await DeleteAsync(notePath).ConfigureAwait(false);
                AnsiConsole.MarkupLine("[green]Removed[/] " + Markup.Escape(settings.MemoryId!));
                return 0;
            }

            MemoryNoteRequest note = new MemoryNoteRequest
            {
                MemoryScope = scope,
                Type = type,
                Topic = settings.Topic,
                Key = settings.Key,
                Summary = settings.Summary,
                Content = settings.Content,
                FromUntrusted = settings.Untrusted ? true : (bool?)null
            };

            if (act == "add")
            {
                if (String.IsNullOrWhiteSpace(settings.Content))
                {
                    HelmConsole.Error.MarkupLine("[red]--content is required.[/]");
                    return 1;
                }

                note.Pinned = settings.Pin ? true : (bool?)null;
                return Show(settings, await PostAsync<Memory>(root, note).ConfigureAwait(false));
            }

            if (act == "pin" || act == "unpin") note.Pinned = act == "pin";
            if (settings.ExpectedVersion.HasValue)
            {
                note.ExpectedVersion = settings.ExpectedVersion.Value;
            }
            else
            {
                Memory? current = await GetAsync<Memory>(notePath).ConfigureAwait(false);
                if (current == null) return 1;
                note.ExpectedVersion = current.Version;
            }

            return Show(settings, await PutAsync<Memory>(notePath, note).ConfigureAwait(false));
        }

        private async Task<int> ListAsync(EmployeeMemorySettings settings, string root, MemoryScopeEnum? scope)
        {
            List<string> filters = new List<string>();
            if (settings.Reads) filters.Add("reads=true");
            if (settings.PinnedOnly) filters.Add("pinned=true");
            if (scope.HasValue) filters.Add("memoryScope=" + scope.Value);
            if (!String.IsNullOrWhiteSpace(settings.Key)) filters.Add("key=" + Uri.EscapeDataString(settings.Key));
            string path = AppendPagination(root + (filters.Count > 0 ? "?" + String.Join("&", filters) : ""), settings);
            EnumerationResult<Memory>? page = await GetAsync<EnumerationResult<Memory>>(path).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No notes.[/] Add one with: armada employee memory add " + Markup.Escape(settings.Name) + " --content \"<text>\"");
                return 0;
            }

            Table table = new Table().AddColumn(ListNotes.NamedColumn("Note", page.Objects.Select(n => n.Id))).AddColumns("Scope", "Pinned", "Version", "Summary");
            foreach (Memory note in page.Objects)
            {
                table.AddRow(
                    ListNotes.Named(note.Key, note.Id),
                    note.MemoryScope.ToString(),
                    note.Pinned ? "yes" : "",
                    note.Version.ToString(CultureInfo.InvariantCulture),
                    Markup.Escape(Line(note)) + (note.FromUntrusted ? " [gold1](untrusted)[/]" : ""));
            }

            AnsiConsole.Write(table);
            if (!String.IsNullOrEmpty(page.ContinuationToken))
                AnsiConsole.MarkupLine("[dim]More notes: --continuation-token " + Markup.Escape(page.ContinuationToken) + "[/]");
            return 0;
        }

        private int Show(EmployeeMemorySettings settings, Memory? note)
        {
            if (IsJsonMode(settings))
            {
                WriteJson(note);
                return note == null ? 1 : 0;
            }

            if (note == null) return 1;
            Grid grid = new Grid().AddColumn().AddColumn();
            grid.AddRow("[bold]ID[/]", Markup.Escape(note.Id));
            grid.AddRow("[bold]Scope[/]", note.MemoryScope + " of " + Markup.Escape(note.EmployeeId ?? ""));
            grid.AddRow("[bold]Pinned[/]", note.Pinned ? "yes" : "no");
            grid.AddRow("[bold]Version[/]", note.Version.ToString(CultureInfo.InvariantCulture));
            grid.AddRow("[bold]Type[/]", note.Type + (String.IsNullOrEmpty(note.Topic) ? "" : " / " + Markup.Escape(note.Topic)));
            if (!String.IsNullOrEmpty(note.Key)) grid.AddRow("[bold]Key[/]", Markup.Escape(note.Key));
            if (!String.IsNullOrEmpty(note.WrittenByEmployeeId)) grid.AddRow("[bold]Written by[/]", Markup.Escape(note.WrittenByEmployeeId));
            else if (!String.IsNullOrEmpty(note.WrittenByUserId)) grid.AddRow("[bold]Written by[/]", Markup.Escape(note.WrittenByUserId));
            if (!String.IsNullOrEmpty(note.LineageId)) grid.AddRow("[bold]Lineage[/]", Markup.Escape(note.LineageId));
            if (note.FromUntrusted) grid.AddRow("[bold]Source[/]", "[gold1]untrusted content[/]");
            if (!String.IsNullOrEmpty(note.Summary)) grid.AddRow("[bold]Summary[/]", Markup.Escape(note.Summary));
            grid.AddRow("[bold]Content[/]", Markup.Escape(note.Content));
            AnsiConsole.Write(grid);
            return 0;
        }

        private static string Line(Memory note)
        {
            string text = String.IsNullOrWhiteSpace(note.Summary) ? note.Content : note.Summary;
            text = text.Replace("\r", " ").Replace("\n", " ");
            return text.Length > 80 ? text.Substring(0, 77) + "..." : text;
        }
    }
}
