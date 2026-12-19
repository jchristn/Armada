namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Tui.Screens.Admin;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Secrets;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List the secrets of the vault by name and kind, never with a value.
    /// </summary>
    [Description("List secrets without their values")]
    public class SecretListCommand : BaseCommand<OutputSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OutputSettings settings, CancellationToken cancellationToken)
        {
            List<Secret> secrets = await EnumerateAllAsync<Secret>("/api/v1/secrets/enumerate").ConfigureAwait(false) ?? new List<Secret>();
            if (IsJsonMode(settings))
            {
                WriteResponseJson(secrets);
                return 0;
            }

            Table table = TableRenderer.CreateTable("Secrets (" + secrets.Count + ")", null);
            // The ID stays whole on its own line below the name; the rest shares what is left of 80 columns.
            table.AddColumn(ListNotes.NamedColumn("Secret", secrets.Select(s => s.Id)));
            foreach (string column in new[] { "Kind", "Where", "Expires" }) table.AddColumn(column);
            foreach (Secret secret in secrets)
            {
                bool held = secret.Location == Secret.LocationAdmiral || secret.Location == Secret.LocationHarbor;
                string value = !held ? "" : !secret.HasValue ? "no value yet" : secret.ValuePreview == null ? "" : "ends with " + secret.ValuePreview.TrimStart('*');
                SecretExpiryStageEnum stage = SecretExpiry.StageOf(secret, DateTime.UtcNow);
                string expires = secret.ExpiresUtc == null ? "-" : secret.ExpiresUtc.Value.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                if (stage == SecretExpiryStageEnum.Expired) expires = "[red]" + expires + " (expired)[/]";
                else if (stage != SecretExpiryStageEnum.None) expires = "[gold1]" + expires + " (soon)[/]";
                table.AddRow(ListNotes.Named(secret.Name, secret.Id), Markup.Escape(SecretDialogs.KindText(secret.Kind)), Markup.Escape(WhereOf(secret) + (value.Length == 0 ? "" : ", " + value)), expires);
            }

            AnsiConsole.Write(table);
            return 0;
        }

        private static string WhereOf(Secret secret)
        {
            string host = secret.HarborId ?? "Admiral";
            switch (secret.Location)
            {
                case Secret.LocationAdmiral:
                case Secret.LocationHarbor: return host;
                default: return secret.Provider + " " + secret.ReferenceKey + " on " + host;
            }
        }
    }
}
