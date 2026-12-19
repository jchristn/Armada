namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Net.Http;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Remove MCP integration for supported clients.
    /// </summary>
    [Description("Remove the Armada entries of your harnesses and revoke their harness token")]
    public class McpRemoveCommand : BaseCommand<McpRemoveSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, McpRemoveSettings settings, CancellationToken cancellationToken)
        {
            if (!settings.DryRun && !settings.Yes && (IsJsonMode(settings) || !AnsiConsole.Profile.Capabilities.Interactive || Console.IsInputRedirected))
            {
                HelmConfirmation.Ask(false, IsJsonMode(settings), "Remove the Armada entries from your MCP clients?", "Their harness token is revoked too.");
                return 1;
            }

            ArmadaSettings armadaSettings = await ArmadaSettings.LoadAsync().ConfigureAwait(false);
            AdmiralTarget admiral = GetTarget();
            List<McpConfigHelper.ConfigTarget> targets = McpConfigHelper.BuildInstalledTargets(McpEndpoints.Resolve(admiral, null, armadaSettings), admiral.BaseUrl, McpConfigHelper.TokenPlaceholder);
            bool removedAll = !settings.DryRun;
            List<McpConfigHelper.InstructionTarget> instructionTargets = McpConfigHelper.BuildInstructionTargets();

            AnsiConsole.MarkupLine("[bold dodgerblue1]Armada MCP Remove[/]");
            AnsiConsole.WriteLine();

            if (settings.DryRun)
            {
                AnsiConsole.MarkupLine("[yellow]Dry run:[/] no files will be modified.");
                AnsiConsole.WriteLine();
            }

            foreach (McpConfigHelper.ConfigTarget target in targets)
            {
                bool shouldRemove = settings.DryRun || settings.Yes || AnsiConsole.Confirm(
                    $"[dodgerblue1]Remove[/] Armada MCP entry from [green]{target.ClientName}[/] at [green]{Markup.Escape(target.FilePath)}[/]?",
                    true);

                if (!shouldRemove)
                {
                    removedAll = false;
                    AnsiConsole.MarkupLine($"[yellow]{target.ClientName}[/]: skipped.");
                }
                else if (!settings.DryRun)
                {
                    try
                    {
                        WriteResult(await McpConfigHelper.RemoveTargetAsync(target).ConfigureAwait(false));
                    }
                    catch (InvalidDataException ex)
                    {
                        removedAll = false;
                        HelmConsole.Error.MarkupLine($"[red]{target.ClientName}[/]: not changed: {Markup.Escape(target.FilePath)}: {Markup.Escape(ex.Message)}");
                    }
                }
                else
                {
                    AnsiConsole.MarkupLine($"[yellow]{target.ClientName}[/]: would remove Armada MCP entry from [green]{Markup.Escape(target.FilePath)}[/].");
                }

                if (target.InstallAgent)
                {
                    bool shouldRemoveAgent = settings.DryRun || settings.Yes || AnsiConsole.Confirm(
                        $"[dodgerblue1]Remove[/] Claude Code Armada agent at [green]{Markup.Escape(McpConfigHelper.GetClaudeAgentPath())}[/]?",
                        true);

                    if (!shouldRemoveAgent)
                    {
                        AnsiConsole.MarkupLine("[yellow]Claude Code Agent[/]: skipped.");
                    }
                    else if (!settings.DryRun)
                    {
                        WriteResult(await McpConfigHelper.RemoveClaudeAgentAsync().ConfigureAwait(false));
                    }
                    else
                    {
                        AnsiConsole.MarkupLine($"[yellow]Claude Code Agent[/]: would remove [green]{Markup.Escape(McpConfigHelper.GetClaudeAgentPath())}[/].");
                    }
                }

                WriteManualSection(target);
            }

            foreach (McpConfigHelper.InstructionTarget target in instructionTargets)
            {
                bool shouldRemove = settings.DryRun || settings.Yes || AnsiConsole.Confirm(
                    $"[dodgerblue1]Remove[/] Armada instructions for [green]{target.ClientName}[/] at [green]{Markup.Escape(target.FilePath)}[/]?",
                    true);

                if (!shouldRemove)
                {
                    AnsiConsole.MarkupLine($"[yellow]{target.ClientName}[/]: skipped.");
                }
                else if (!settings.DryRun)
                {
                    try
                    {
                        WriteResult(await McpConfigHelper.RemoveInstructionTargetAsync(target).ConfigureAwait(false));
                    }
                    catch (InvalidDataException ex)
                    {
                        HelmConsole.Error.MarkupLine($"[red]{target.ClientName}[/]: not changed: {Markup.Escape(target.FilePath)}: {Markup.Escape(ex.Message)}");
                    }
                }
                else
                {
                    AnsiConsole.MarkupLine($"[yellow]{target.ClientName}[/]: would remove Armada instructions from [green]{Markup.Escape(target.FilePath)}[/].");
                }
            }

            if (removedAll) await RevokeHarnessTokenAsync(admiral, cancellationToken).ConfigureAwait(false);

            AnsiConsole.MarkupLine("[bold]What You Need To Do[/]");
            AnsiConsole.MarkupLine("[green]1.[/] Restart the MCP client after removal so it forgets the Armada entry.");
            AnsiConsole.MarkupLine("[green]2.[/] If automatic removal was skipped or blocked, use the command or file path shown above to remove the Armada entry manually.");
            AnsiConsole.MarkupLine($"[green]3.[/] Project-scoped instructions were targeted at [green]{Markup.Escape(McpConfigHelper.GetProjectAgentsPath())}[/] and [green]{Markup.Escape(McpConfigHelper.GetProjectGeminiInstructionsPath())}[/].");
            AnsiConsole.MarkupLine($"[green]4.[/] Cursor removal is project-scoped. The command targets [green]{Markup.Escape(McpConfigHelper.GetCursorConfigPath())}[/] for the current working directory.");

            return 0;
        }

        // No entry uses the token any more, so it stops working. Removing the entries must also work without the Admiral.
        private async Task RevokeHarnessTokenAsync(AdmiralTarget admiral, CancellationToken token)
        {
            HarnessTokenStore store = HarnessTokenStore.CreateDefault();
            HarnessTokenRecord? record = await store.ReadAsync(admiral.BaseUrl, token).ConfigureAwait(false);
            if (record == null) return;

            bool revoked = false;
            if (record.CredentialId != null && CredentialTokens.IsSession(admiral.Token))
            {
                try
                {
                    if (await GetApiClient().HealthCheckAsync().ConfigureAwait(false))
                    {
                        await DeleteAsync("/api/v1/credentials/" + Uri.EscapeDataString(record.CredentialId)).ConfigureAwait(false);
                        revoked = true;
                    }
                }
                catch (HttpRequestException)
                {
                }
            }

            await store.ForgetAsync(admiral.BaseUrl, token).ConfigureAwait(false);
            if (revoked)
                AnsiConsole.MarkupLine("[green]Harness token[/] [dim](" + Markup.Escape(record.CredentialId!) + ")[/]: revoked.");
            else
                AnsiConsole.MarkupLine("[gold1]Harness token:[/] forgotten on this machine, and still valid. Find it with [green]armada token list[/] and revoke it with [green]armada token revoke " + Markup.Escape(record.CredentialId ?? "<id>") + "[/].");
            AnsiConsole.WriteLine();
        }

        private static void WriteResult(McpConfigHelper.ApplyResult result)
        {
            string scope = result.IsProjectScoped ? "project" : "user";
            string color = result.Changed ? "green" : "gold1";
            AnsiConsole.MarkupLine($"[{color}]{result.ClientName}[/] ({scope}-scoped): {Markup.Escape(result.Message)}");
            AnsiConsole.MarkupLine($"  [dim]{Markup.Escape(result.FilePath)}[/]");
        }

        private static void WriteManualSection(McpConfigHelper.ConfigTarget target)
        {
            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine($"[bold]{target.ClientName} manual cleanup[/] -> [green]{Markup.Escape(target.FilePath)}[/]");
            if (!String.IsNullOrEmpty(target.ManualRemoveCommand))
            {
                AnsiConsole.MarkupLine("[dim]Run this command:[/]");
                AnsiConsole.MarkupLine($"[green]  {Markup.Escape(McpConfigHelper.BuildManualRemoveSnippet(target))}[/]");
            }
            else
            {
                AnsiConsole.MarkupLine("[dim]Remove the `armada` object from the `mcpServers` section. If it becomes empty, you can remove `mcpServers` entirely.[/]");
            }
            if (target.Kind == McpClientKindEnum.ClaudeCode)
            {
                AnsiConsole.MarkupLine($"[dim]Claude agent file:[/] [green]{Markup.Escape(McpConfigHelper.GetClaudeAgentPath())}[/]");
            }
            AnsiConsole.WriteLine();
        }
    }
}
