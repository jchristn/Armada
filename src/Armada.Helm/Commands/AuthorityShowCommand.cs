namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Show what an employee may do without asking.
    /// </summary>
    [Description("Show what an employee may do without asking, and the items behind it")]
    public class AuthorityShowCommand : EmployeeCommandBase<EmployeeNameSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeNameSettings settings, CancellationToken cancellationToken)
        {
            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (employee == null) return 1;
            AuthorityPreview? preview = await PostAsync<AuthorityPreview>(PathOf(employee) + "/authority/preview", new AuthorityPreviewRequest()).ConfigureAwait(false);
            if (preview == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteResponseJson(preview);
                return 0;
            }

            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(employee.Name) + "[/] [dim](" + Markup.Escape(employee.Id) + ")[/]");
            AuthorityRendering.Write(preview);
            List<AuthorityItem>? items = await EnumerateAllAsync<AuthorityItem>(PathOf(employee) + "/authority/enumerate").ConfigureAwait(false);
            if (items == null || items.Count == 0) return 0;
            Table table = TableRenderer.CreateTable("Authority items (" + items.Count + ")", null);
            foreach (string column in new[] { "ID", "Kind", "Holds for", "State", "Granted by", "Ends (UTC)" }) table.AddColumn(column);
            foreach (AuthorityItem item in items)
                table.AddRow(Markup.Escape(item.Id), item.Kind.ToString(), Markup.Escape(String.Join(", ", item.Scopes.Select(s => s.Kind + "=" + s.Value))), item.State.ToString(),
                    Markup.Escape(item.GrantedByEmployeeId ?? item.GrantedByUserId ?? "-"), item.ExpiresUtc?.ToString("yyyy-MM-dd HH:mm") ?? "-");
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
