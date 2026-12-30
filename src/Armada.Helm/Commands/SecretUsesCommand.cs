namespace Armada.Helm.Commands
{
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.Publishing;

    /// <summary>
    /// List which run received which secret, when and on which host.
    /// </summary>
    [Description("List which run received which secret")]
    public class SecretUsesCommand : BaseCommand<SecretUsesSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, SecretUsesSettings settings, CancellationToken cancellationToken)
        {
            List<SecretUse> uses = await EnumerateAllAsync<SecretUse>("/api/v1/secret-uses/enumerate", query: new SecretUseQuery { SecretId = settings.Secret, GrantId = settings.Grant, RunId = settings.Run }).ConfigureAwait(false) ?? new List<SecretUse>();
            if (IsJsonMode(settings))
            {
                WriteResponseJson(uses);
                return 0;
            }

            Table table = TableRenderer.CreateTable("Secret uses (" + uses.Count + ")", null);
            table.AddColumn(new TableColumn("When").Width(10));
            table.AddColumn(ListNotes.NamedColumn("Secret and run", uses.Select(u => u.RunId)));
            table.AddColumn(ListNotes.NamedColumn("How and grant", uses.Select(u => u.GrantId)));
            foreach (SecretUse use in uses)
                table.AddRow(ListNotes.When(use.CreatedUtc), ListNotes.Named(use.SecretName, use.RunId), ListNotes.Named((use.VariableName == null && use.DeliveryMode == SecretDeliveryModeEnum.EnvironmentVariable ? "Fetched with get_secret" : SecretText.Delivery(use.DeliveryMode) + (use.VariableName == null ? "" : " " + use.VariableName)) + " on " + (use.HarborId ?? "Admiral"), use.GrantId));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
