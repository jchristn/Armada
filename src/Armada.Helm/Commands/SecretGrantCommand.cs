namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Grant a secret, or say what the grant would do.
    /// </summary>
    [Description("Let an employee, a tool server or a workflow profile use a secret")]
    public class SecretGrantCommand : BaseCommand<SecretGrantSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, SecretGrantSettings settings, CancellationToken cancellationToken)
        {
            SecretGrantRequest request = BuildRequest(settings, DateTime.UtcNow);
            if (settings.Preview)
            {
                SecretGrantPreview? preview = await PostAsync<SecretGrantPreview>("/api/v1/secret-grants/preview", request).ConfigureAwait(false);
                if (IsJsonMode(settings))
                {
                    WriteResponseJson(preview);
                    return preview?.Refusal == null ? 0 : 1;
                }

                Write(preview);
                return preview?.Refusal == null ? 0 : 1;
            }

            SecretGrant? grant = await PostAsync<SecretGrant>("/api/v1/secret-grants", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(grant);
                return 0;
            }

            if (grant == null) return 1;
            AnsiConsole.MarkupLine("[green]Granted[/] " + Markup.Escape(grant.SecretName ?? grant.SecretId) + " to " + Markup.Escape(grant.GranteeName ?? "") + (grant.VariableName == null ? "" : " in the variable [bold]" + Markup.Escape(grant.VariableName) + "[/]") + " (" + Markup.Escape(grant.Id) + ")");
            if (grant.Containment != null) AnsiConsole.MarkupLine("[dim]" + Markup.Escape(grant.Containment.Protects) + "[/]");
            return 0;
        }

        /// <summary>
        /// The request the options ask for.
        /// </summary>
        /// <param name="settings">Options.</param>
        /// <param name="nowUtc">Now.</param>
        /// <returns>The request.</returns>
        internal static SecretGrantRequest BuildRequest(SecretGrantSettings settings, DateTime nowUtc)
        {
            SecretGrantRequest request = new SecretGrantRequest
            {
                Secret = settings.Secret, Employee = settings.Employee, ToolServer = settings.ToolServer, WorkflowProfileId = settings.WorkflowProfile, VariableName = settings.Variable ?? (settings.Brokered || settings.Registries.Length > 0 ? null : SuggestVariable(settings.Secret)), FileName = settings.FileName,
                DeliveryMode = settings.Brokered ? SecretDeliveryModeEnum.Brokered : settings.File ? SecretDeliveryModeEnum.File : SecretDeliveryModeEnum.EnvironmentVariable,
                HarborId = settings.Harbor, KeyReach = settings.KeyReach, Delegable = settings.Delegable, ExpiresUtc = settings.ExpiresDays.HasValue ? nowUtc.AddDays(settings.ExpiresDays.Value) : null
            };
            foreach (string vessel in settings.Vessels) request.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Vessel, vessel));
            foreach (string registry in settings.Registries) request.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Registry, registry));
            foreach (string duty in settings.Duties) request.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Duty, duty));
            return request;
        }

        // The name the dashboard suggests too. An ID says nothing about what the variable holds, so it suggests none.
        private static string? SuggestVariable(string secret)
        {
            if (secret.StartsWith(Constants.SecretIdPrefix, StringComparison.Ordinal)) return null;
            string text = Regex.Replace(secret.Trim().ToUpperInvariant(), "[^A-Z0-9]+", "_").Trim('_');
            return text.Length == 0 ? null : Char.IsDigit(text[0]) ? "KEY_" + text : text;
        }

        private static void Write(SecretGrantPreview? preview)
        {
            if (preview == null) return;
            AnsiConsole.MarkupLine((preview.Refusal == null ? "" : "[red]") + Markup.Escape(preview.Summary) + (preview.Refusal == null ? "" : "[/]"));
            foreach (SecretGrantRun run in preview.Runs)
                AnsiConsole.MarkupLine("  " + (run.Withheld == null ? "[green]receives[/] " : "[dim]not[/]      ") + Markup.Escape(run.Title ?? run.MissionId) + (run.Message == null ? "" : " [dim]" + Markup.Escape(run.Message) + "[/]"));
            if (preview.Refusal != null) return;
            AnsiConsole.MarkupLine("[dim]" + Markup.Escape(preview.Later ?? "") + "[/]");
            if (preview.Containment != null) AnsiConsole.MarkupLine("[dim]" + Markup.Escape(preview.Containment.Protects) + "[/]");
            foreach (string warning in preview.Warnings) AnsiConsole.MarkupLine("[gold1]WARN[/]  " + Markup.Escape(warning));
        }
    }
}
