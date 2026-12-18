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
    using Armada.Tui.Screens.Organization;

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
            EntityNames names = await ReadNamesAsync(items.SelectMany(i => i.Scopes.Select(s => (string?)s.Value).Append(i.GrantedByEmployeeId).Append(i.GrantedByUserId))).ConfigureAwait(false);
            Table table = OrganizationWords.TableWithId("Permissions (" + items.Count + ")", "Permission, given by", "Where", "State", "ID");
            foreach (AuthorityItem item in items)
                table.AddRow(Markup.Escape(PermissionText.Name(item.Kind)) + "\n[dim]" + Markup.Escape(names.Of(item.GrantedByEmployeeId ?? item.GrantedByUserId) ?? "-") + "[/]", Markup.Escape(PermissionText.Scopes(OrganizationWords.English, item.Scopes, names.ById)),
                    item.State + (item.ExpiresUtc.HasValue ? "\n[dim]" + (item.State == AuthorityItemStateEnum.Active ? "until " : "ended ") + OrganizationWords.Time(item.ExpiresUtc.Value) + "[/]" : ""),
                    Markup.Escape(item.Id));
            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine("[dim]Take one back with: armada authority revoke " + Markup.Escape(employee.Id) + " <id>[/]");
            return 0;
        }
    }
}
