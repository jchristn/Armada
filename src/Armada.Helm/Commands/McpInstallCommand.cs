namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Net.Http;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Configure MCP integration for supported clients.
    /// </summary>
    [Description("Give your own harnesses an Armada entry: Claude Code, Codex, Gemini, Cursor, and (when detected) Mux, OpenCode, pi, and Antigravity")]
    public class McpInstallCommand : BaseCommand<McpInstallSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, McpInstallSettings settings, CancellationToken cancellationToken)
        {
            ArmadaSettings armadaSettings = await ArmadaSettings.LoadAsync().ConfigureAwait(false);
            AdmiralTarget admiral = GetTarget();
            int? advertisedMcpPort = admiral.IsLocal || !String.IsNullOrWhiteSpace(settings.McpUrl) ? null : await ReadMcpPortAsync().ConfigureAwait(false);
            string mcpUrl = McpEndpoints.Resolve(admiral, settings.McpUrl, armadaSettings, advertisedMcpPort);

            AnsiConsole.MarkupLine("[bold dodgerblue1]Armada MCP Install[/]");
            AnsiConsole.MarkupLine($"[dim]MCP endpoint:[/] [green]{Markup.Escape(mcpUrl)}[/]");
            AnsiConsole.MarkupLine("[dim]Admiral:[/] " + Markup.Escape(admiral.Describe()) + (String.IsNullOrWhiteSpace(settings.McpUrl) && !admiral.IsLocal ? " [dim](MCP URL derived from it; pass --mcp-url if your MCP endpoint differs)[/]" : ""));
            if (McpEndpoints.IsUnprotected(mcpUrl))
                AnsiConsole.MarkupLine("[gold1]Warning:[/] the MCP endpoint is plain HTTP, so the token crosses the network unencrypted; use https:// through a TLS-terminating proxy.");

            // Before any file is touched: without a harness token the entries would only be refused.
            string harnessToken = McpConfigHelper.TokenPlaceholder;
            if (!settings.DryRun) harnessToken = await GetHarnessTokenAsync(admiral, mcpUrl, cancellationToken).ConfigureAwait(false);
            List<McpConfigHelper.ConfigTarget> targets = McpConfigHelper.BuildInstalledTargets(mcpUrl, admiral.BaseUrl, harnessToken);
            List<McpConfigHelper.InstructionTarget> instructionTargets = McpConfigHelper.BuildInstructionTargets();
            string? antigravityCaptain = targets.Any(t => t.Kind == McpClientKindEnum.Antigravity) ? await FindAntigravityCaptainAsync(admiral).ConfigureAwait(false) : null;
            AnsiConsole.MarkupLine("[gold1]Note:[/] the harness token is written in plain text to the Claude Code, Gemini CLI, Mux, OpenCode, and pi configuration files, which become readable by you alone. Codex, Cursor and Antigravity start [green]armada mcp stdio[/], which reads it from the credential store.");
            AnsiConsole.WriteLine();

            if (settings.DryRun)
            {
                AnsiConsole.MarkupLine("[yellow]Dry run:[/] no files will be modified.");
                AnsiConsole.WriteLine();
            }

            foreach (McpConfigHelper.ConfigTarget target in targets)
            {
                WriteClientHeader(target.ClientName);

                // agy has no way to leave this entry out of a captain's launch, so with the entry that captain cannot work.
                bool stopsCaptain = target.Kind == McpClientKindEnum.Antigravity && antigravityCaptain != null;
                if (stopsCaptain)
                    AnsiConsole.MarkupLine("[gold1]Warning:[/] the captain [bold]" + Markup.Escape(antigravityCaptain!) + "[/] runs with this Antigravity profile. Armada refuses to start it while the profile has an Armada entry. Give the captain a runtime login with a directory of its own to have both.");

                bool shouldWrite = settings.DryRun || (settings.Yes && !stopsCaptain) || (!settings.Yes && AnsiConsole.Confirm(
                    $"[dodgerblue1]Configure[/] [green]{target.ClientName}[/] at [green]{Markup.Escape(target.FilePath)}[/]?",
                    !stopsCaptain));

                if (!shouldWrite)
                {
                    AnsiConsole.MarkupLine($"[yellow]{target.ClientName}[/]: skipped.");
                }
                else if (!settings.DryRun)
                {
                    try
                    {
                        McpConfigHelper.ApplyResult result = await McpConfigHelper.InstallTargetAsync(target).ConfigureAwait(false);
                        WriteResult(result);
                    }
                    catch (InvalidDataException ex)
                    {
                        HelmConsole.Error.MarkupLine($"[red]{target.ClientName}[/]: not changed: {Markup.Escape(target.FilePath)}: {Markup.Escape(ex.Message)}");
                    }
                }
                else
                {
                    AnsiConsole.MarkupLine($"[yellow]{target.ClientName}[/]: would configure [green]{Markup.Escape(target.FilePath)}[/].");
                }

                if (target.InstallAgent)
                {
                    bool shouldInstallAgent = settings.DryRun || settings.Yes || AnsiConsole.Confirm(
                        $"[dodgerblue1]Install/update[/] Claude Code Armada agent at [green]{Markup.Escape(McpConfigHelper.GetClaudeAgentPath())}[/]?",
                        true);

                    if (!shouldInstallAgent)
                    {
                        AnsiConsole.MarkupLine("[yellow]Claude Code Agent[/]: skipped.");
                    }
                    else if (!settings.DryRun)
                    {
                        McpConfigHelper.ApplyResult agentResult = await McpConfigHelper.InstallClaudeAgentAsync().ConfigureAwait(false);
                        WriteResult(agentResult);
                    }
                    else
                    {
                        AnsiConsole.MarkupLine($"[yellow]Claude Code Agent[/]: would configure [green]{Markup.Escape(McpConfigHelper.GetClaudeAgentPath())}[/].");
                    }
                }

                WriteManualSection(target);
            }

            foreach (McpConfigHelper.InstructionTarget target in instructionTargets)
            {
                WriteClientHeader(target.ClientName);

                bool shouldWrite = settings.DryRun || settings.Yes || AnsiConsole.Confirm(
                    $"[dodgerblue1]Install/update[/] Armada instructions for [green]{target.ClientName}[/] at [green]{Markup.Escape(target.FilePath)}[/]?",
                    true);

                if (!shouldWrite)
                {
                    AnsiConsole.MarkupLine($"[yellow]{target.ClientName}[/]: skipped.");
                }
                else if (!settings.DryRun)
                {
                    try
                    {
                        WriteResult(await McpConfigHelper.InstallInstructionTargetAsync(target).ConfigureAwait(false));
                    }
                    catch (InvalidDataException ex)
                    {
                        HelmConsole.Error.MarkupLine($"[red]{target.ClientName}[/]: not changed: {Markup.Escape(target.FilePath)}: {Markup.Escape(ex.Message)}");
                    }
                }
                else
                {
                    AnsiConsole.MarkupLine($"[yellow]{target.ClientName}[/]: would configure [green]{Markup.Escape(target.FilePath)}[/].");
                }
            }

            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[bold]What You Need To Do[/]");
            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[bold]Required[/]");
            AnsiConsole.MarkupLine("[green]1.[/] Keep the Admiral running and reachable at " + Markup.Escape(mcpUrl) + (admiral.IsLocal ? ": [green]armada server start[/]" : "."));
            AnsiConsole.MarkupLine("[green]2.[/] Restart any MCP client you want to use so it reloads the new config.");
            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[bold]Only If Needed[/]");
            AnsiConsole.MarkupLine("[green]3.[/] Run [green]armada mcp install[/] again from each project where you want project-scoped files updated.");
            AnsiConsole.MarkupLine($"[dim]Project-scoped files:[/] [green]{Markup.Escape(McpConfigHelper.GetProjectAgentsPath())}[/], [green]{Markup.Escape(McpConfigHelper.GetProjectGeminiInstructionsPath())}[/], [green]{Markup.Escape(McpConfigHelper.GetCursorConfigPath())}[/]");
            AnsiConsole.MarkupLine("[green]4.[/] Use the manual snippets above only if automatic setup was skipped or failed.");
            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[dim]These entries act with your permissions, and cannot approve or do anything kept for a person. See the token with[/] [green]armada token list[/][dim]; take it back with[/] [green]armada mcp remove[/][dim].[/]");

            return 0;
        }

        /// <summary>
        /// Check a token given with --token or ARMADA_TOKEN.
        /// </summary>
        /// <param name="value">Token.</param>
        /// <returns>The token.</returns>
        /// <exception cref="AdmiralTargetException">The token is not a harness token.</exception>
        internal static string RequireHarnessToken(string value)
        {
            if (CredentialTokens.IsHarness(value)) return value;
            throw new AdmiralTargetException(
                AdmiralTargetErrorEnum.MissingToken,
                "--token (or " + AdmiralTargetResolver.TokenEnvironmentVariable + ") is not a harness token, so it is not written to a harness configuration: any other token does more than a harness may. "
                + "Leave it out and sign in with 'armada login', and the command makes a harness token itself. Or make one with 'armada token create --kind harness --name <name>' and pass that.",
                "mcp install");
        }

        /// <summary>
        /// The harness token the entries will hold: the given one, the one this machine already has, or a new one made with the
        /// person's sign-in. Kept in the credential store.
        /// </summary>
        /// <param name="admiral">Target.</param>
        /// <param name="mcpUrl">MCP URL to check the token against.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The token.</returns>
        /// <exception cref="AdmiralTargetException">There is no token to use and none can be made.</exception>
        protected internal async Task<string> GetHarnessTokenAsync(AdmiralTarget admiral, string mcpUrl, CancellationToken token)
        {
            HarnessTokenStore store = HarnessTokenStore.CreateDefault();
            if (admiral.CredentialSource == AdmiralCredentialSourceEnum.Flag || admiral.CredentialSource == AdmiralCredentialSourceEnum.Environment)
            {
                string given = RequireHarnessToken(admiral.Token!);
                bool? accepted = await McpEndpoints.AcceptsAsync(mcpUrl, given, token).ConfigureAwait(false);
                if (accepted == false) throw new AdmiralTargetException(AdmiralTargetErrorEnum.Unauthorized, "The Admiral refuses this harness token. Nothing was changed.", "mcp install");
                if (accepted == null) WarnUnchecked(mcpUrl);
                await store.SaveAsync(admiral.BaseUrl, new HarnessTokenRecord { Token = given }, token).ConfigureAwait(false);
                return given;
            }

            bool signedIn = CredentialTokens.IsSession(admiral.Token);
            HarnessTokenRecord? stored = await store.ReadAsync(admiral.BaseUrl, token).ConfigureAwait(false);
            if (stored != null)
            {
                bool? accepted = await McpEndpoints.AcceptsAsync(mcpUrl, stored.Token, token).ConfigureAwait(false);
                bool samePerson = !signedIn || accepted != true || stored.UserId == null || String.Equals(stored.UserId, await ReadUserIdAsync().ConfigureAwait(false), StringComparison.Ordinal);
                if (accepted != false && samePerson)
                {
                    if (accepted == null) WarnUnchecked(mcpUrl);
                    AnsiConsole.MarkupLine("[dim]Harness token: the one this machine already has" + (stored.CredentialId == null ? "" : " (" + Markup.Escape(stored.CredentialId) + ")") + ".[/]");
                    return stored.Token;
                }
            }

            if (!signedIn)
                throw new AdmiralTargetException(
                    AdmiralTargetErrorEnum.MissingToken,
                    "The entries need a harness token, which only a signed-in person can make. Nothing was changed. Run 'armada login' and then this command again, "
                    + "or make a token elsewhere with 'armada token create --kind harness --name <name>' and pass it with --token.",
                    "mcp install");

            CredentialIssueRequest request = new CredentialIssueRequest { Name = "Harness entries on " + Environment.MachineName };
            Credential? created = await PostAsync<Credential>("/api/v1/credentials/harness", request).ConfigureAwait(false);
            if (created == null || String.IsNullOrWhiteSpace(created.BearerToken))
                throw new AdmiralTargetException(AdmiralTargetErrorEnum.Unauthorized, "The Admiral made no harness token. Nothing was changed.", "mcp install");
            string where = await store.SaveAsync(admiral.BaseUrl, new HarnessTokenRecord { Token = created.BearerToken, CredentialId = created.Id, UserId = created.UserId }, token).ConfigureAwait(false);
            AnsiConsole.MarkupLine("[dim]Harness token:[/] [green]" + Markup.Escape(created.Name ?? created.Id) + "[/] [dim](" + Markup.Escape(created.Id) + "), kept in the " + Markup.Escape(where) + " credential store.[/]");
            return created.BearerToken;
        }

        private static void WarnUnchecked(string mcpUrl)
        {
            AnsiConsole.MarkupLine("[gold1]Warning:[/] " + Markup.Escape(mcpUrl) + " does not answer, so the harness token could not be checked.");
        }

        private async Task<string?> ReadUserIdAsync()
        {
            WhoAmIResult? person = await GetAsync<WhoAmIResult>("/api/v1/whoami").ConfigureAwait(false);
            return person?.User?.Id;
        }

        private async Task<int?> ReadMcpPortAsync()
        {
            try
            {
                HealthResponse? health = await GetAsync<HealthResponse>("/api/v1/status/health").ConfigureAwait(false);
                return health?.Ports?.Mcp;
            }
            catch (HttpRequestException)
            {
                return null;
            }
        }

        // A captain that runs with the profile this command writes to. The check needs the person's session; armada doctor
        // reports the same without it.
        private async Task<string?> FindAntigravityCaptainAsync(AdmiralTarget admiral)
        {
            if (!CredentialTokens.IsSession(admiral.Token)) return null;
            try
            {
                if (!admiral.IsLocal || await GetApiClient().HealthCheckAsync().ConfigureAwait(false))
                {
                    EnumerationResult<Captain>? captains = await GetAllAsync<Captain>("/api/v1/captains").ConfigureAwait(false);
                    return captains?.Objects?.FirstOrDefault(c => c.Runtime == AgentRuntimeEnum.Antigravity && String.IsNullOrWhiteSpace(c.LoginId))?.Name;
                }
            }
            catch (HttpRequestException)
            {
            }

            return null;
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
            AnsiConsole.MarkupLine($"[bold]{target.ClientName} manual snippet[/] -> [green]{Markup.Escape(target.FilePath)}[/]");
            if (!String.IsNullOrEmpty(target.ManualInstallCommand))
            {
                AnsiConsole.MarkupLine("[dim]Run this command:[/]");
                AnsiConsole.MarkupLine($"[green]  {Markup.Escape(McpConfigHelper.BuildManualSnippet(target))}[/]");
            }
            else
            {
                Console.WriteLine(McpConfigHelper.BuildManualSnippet(target));
            }
            if (target.Kind == McpClientKindEnum.ClaudeCode)
                AnsiConsole.MarkupLine($"[dim]Claude agent file:[/] [green]{Markup.Escape(McpConfigHelper.GetClaudeAgentPath())}[/]");
            if (target.HoldsToken)
                AnsiConsole.MarkupLine("[dim]" + Markup.Escape(McpConfigHelper.TokenPlaceholder) + " is a harness token: armada token create --kind harness --name <name>[/]".Replace("<name>", "my-harness", StringComparison.Ordinal));
            AnsiConsole.WriteLine();
        }

        private static void WriteClientHeader(string clientName)
        {
            AnsiConsole.WriteLine();
            AnsiConsole.Write(new Rule($"[bold]{Markup.Escape(clientName)}[/]").RuleStyle("grey"));
            AnsiConsole.WriteLine();
        }
    }
}
