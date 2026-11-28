namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Create a runtime login, print the commands that sign it in on its host, and offer to verify it when the user
    /// presses Enter. An API key is read from standard input only (<c>--api-key-stdin</c>), never from an argument.
    /// </summary>
    [Description("Add a runtime login and print its sign-in commands")]
    public class RuntimeLoginAddCommand : RuntimeLoginCommandBase<RuntimeLoginAddSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, RuntimeLoginAddSettings settings, CancellationToken cancellationToken)
        {
            AgentRuntimeEnum runtime = AgentRuntimeEnum.ClaudeCode;
            if (settings.Runtime != null && !AgentRuntimeParser.TryParse(settings.Runtime, out runtime))
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(AgentRuntimeParser.DescribeInvalid(settings.Runtime)) + "[/]");
                return 1;
            }

            RuntimeLoginModeEnum mode = settings.ApiKeyStdin ? RuntimeLoginModeEnum.ApiKey : RuntimeLoginModeEnum.ConfigDirectory;
            if (settings.Mode != null)
            {
                if (!RuntimeLoginModeParser.TryParse(settings.Mode, out mode))
                {
                    HelmConsole.Error.MarkupLine("[red]--mode must be one of: " + Markup.Escape(RuntimeLoginModeParser.AcceptedValues) + ".[/]");
                    return 1;
                }

                if (settings.ApiKeyStdin && mode != RuntimeLoginModeEnum.ApiKey)
                {
                    HelmConsole.Error.MarkupLine("[red]--api-key-stdin needs --mode api-key (or no --mode).[/]");
                    return 1;
                }
            }

            if (settings.Verify && settings.NoVerify)
            {
                HelmConsole.Error.MarkupLine("[red]Use --verify or --no-verify, not both.[/]");
                return 1;
            }

            string? apiKey = null;
            if (settings.ApiKeyStdin)
            {
                apiKey = HelmSecretInput.Read("API key for " + settings.Name + " (input hidden):");
                if (apiKey == null)
                {
                    HelmConsole.Error.MarkupLine("[red]No API key on standard input. Pipe it in, for example: armada runtime-login add " + Markup.Escape(settings.Name) + " --api-key-stdin < key.txt[/]");
                    return 1;
                }
            }

            RuntimeLoginRequest request = new RuntimeLoginRequest
            {
                Name = settings.Name.Trim(),
                Runtime = runtime,
                HarborId = String.IsNullOrWhiteSpace(settings.Harbor) ? null : settings.Harbor.Trim(),
                Mode = mode,
                ConfigDirectory = String.IsNullOrWhiteSpace(settings.ConfigDirectory) ? null : settings.ConfigDirectory.Trim(),
                ApiKey = apiKey,
                MaxConcurrentMissions = settings.MaxConcurrentMissions,
                Notes = String.IsNullOrWhiteSpace(settings.Notes) ? null : settings.Notes.Trim()
            };

            RuntimeLogin? login = await PostAsync<RuntimeLogin>("/api/v1/runtime-logins", request).ConfigureAwait(false);
            if (login == null)
            {
                HelmConsole.Error.MarkupLine("[red]The Admiral did not return the new login.[/]");
                return 1;
            }

            if (IsJsonMode(settings))
            {
                if (settings.Verify) login = await PostAsync<RuntimeLogin>(LoginPath(login.Id) + "/verify", new { }).ConfigureAwait(false) ?? login;
                WriteResponseJson(login);
                return 0;
            }

            string handle = RuntimeLoginRendering.CommandArgument(login.Name);
            AnsiConsole.MarkupLine("[green]Runtime login added:[/] [bold]" + Markup.Escape(login.Name) + "[/] [dim](" + Markup.Escape(login.Id) + ")[/] for "
                + Markup.Escape(RuntimeLoginRendering.RuntimeText(login.Runtime)) + " on " + Markup.Escape(RuntimeLoginRendering.HostLabel(login.HarborId)));

            if (login.Mode == RuntimeLoginModeEnum.ApiKey)
            {
                AnsiConsole.MarkupLine(login.HasApiKey
                    ? "  API key stored on the host, ending in " + Markup.Escape(login.ApiKeyPreview ?? "????") + "."
                    : "  No API key yet. Set one with [green]armada runtime-login set-key " + Markup.Escape(handle) + " < key.txt[/].");
            }
            else if (login.Mode == RuntimeLoginModeEnum.ConfigDirectory)
            {
                RuntimeLoginSignIn? signIn = await GetAsync<RuntimeLoginSignIn>(LoginPath(login.Id) + "/sign-in").ConfigureAwait(false);
                if (signIn != null) RuntimeLoginRendering.WriteSignIn(signIn, handle);
            }

            bool verify = settings.Verify;
            if (!verify && !settings.NoVerify)
            {
                verify = HelmSecretInput.WaitForEnter("Press Enter to verify the login now (type n and Enter to skip):");
                if (!verify)
                {
                    AnsiConsole.MarkupLine("Verify it after signing in:");
                    RuntimeLoginRendering.WriteCommand("armada runtime-login verify " + handle);
                }
            }

            if (verify)
            {
                RuntimeLogin? verified = await PostAsync<RuntimeLogin>(LoginPath(login.Id) + "/verify", new { }).ConfigureAwait(false);
                if (verified != null) RuntimeLoginVerifyCommand.WriteResult(verified);
            }

            AnsiConsole.MarkupLine("Bind an existing captain, or add one:");
            RuntimeLoginRendering.WriteCommand("armada captain update <captain> --login " + handle);
            RuntimeLoginRendering.WriteCommand("armada captain add <name> --runtime " + RuntimeLoginRendering.RuntimeArgument(login.Runtime) + " --login " + handle);
            return 0;
        }
    }
}
