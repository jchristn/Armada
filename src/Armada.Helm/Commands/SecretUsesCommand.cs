namespace Armada.Helm.Commands
{
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;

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
            foreach (string column in new[] { "When", "Secret", "Run", "As", "Host", "Grant" }) table.AddColumn(column);
            foreach (SecretUse use in uses)
                table.AddRow(use.CreatedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), Markup.Escape(use.SecretName), Markup.Escape(use.RunId),
                    Markup.Escape(use.DeliveryMode + (use.VariableName == null ? "" : " " + use.VariableName)), Markup.Escape(use.HarborId ?? "Admiral"), Markup.Escape(use.GrantId));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
