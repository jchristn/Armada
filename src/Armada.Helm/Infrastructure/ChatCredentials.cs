namespace Armada.Helm.Infrastructure
{
    using System;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Commands;
    using Spectre.Console;

    /// <summary>
    /// Reads the credentials of a chat connection from files or a prompt without echo. They are never arguments, which a shell keeps.
    /// </summary>
    internal static class ChatCredentials
    {
        // False when one is missing and nobody can be asked; that was said then.
        internal static async Task<bool> ReadAsync(ChatConnectionRequest request, ChatProviderEnum provider, ChatConnectionFieldSettings settings, bool ask, CancellationToken token)
        {
            bool slack = provider == ChatProviderEnum.Slack;
            if (slack && settings.ClientSecretFile != null) throw new ArgumentException("--client-secret-file is for Teams. Slack takes --bot-token-file and --app-token-file.");
            if (!slack && (settings.BotTokenFile != null || settings.AppTokenFile != null)) throw new ArgumentException("--bot-token-file and --app-token-file are for Slack. Teams takes --client-secret-file.");
            if (!slack)
            {
                request.ClientSecret = await ValueAsync(settings.ClientSecretFile, "Client secret (its Value, not its ID):", ask, token).ConfigureAwait(false);
                return request.ClientSecret != null || !ask || Missing("--client-secret-file");
            }

            request.AppToken = await ValueAsync(settings.AppTokenFile, "App-level token (starts with xapp-):", ask, token).ConfigureAwait(false);
            if (request.AppToken == null && ask) return Missing("--app-token-file");
            Check(request.AppToken, "xapp-", "app-level token");
            request.BotToken = await ValueAsync(settings.BotTokenFile, "Bot token (starts with xoxb-):", ask, token).ConfigureAwait(false);
            if (request.BotToken == null && ask) return Missing("--bot-token-file");
            Check(request.BotToken, "xoxb-", "bot token");
            return true;
        }

        private static async Task<string?> ValueAsync(string? file, string prompt, bool ask, CancellationToken token)
        {
            if (file == null) return ask && HelmSecretInput.CanPrompt() ? HelmSecretInput.Read(prompt) : null;
            string value = (await File.ReadAllTextAsync(file, token).ConfigureAwait(false)).Trim();
            return value.Length > 0 ? value : throw new ArgumentException("The file " + file + " is empty.");
        }

        // The value itself is not repeated.
        private static void Check(string? value, string start, string name)
        {
            if (value == null || value.StartsWith(start, StringComparison.Ordinal)) return;
            string other = value.StartsWith("xoxb-", StringComparison.Ordinal) ? "This is the bot token. " : value.StartsWith("xapp-", StringComparison.Ordinal) ? "This is the app-level token. " : "";
            throw new ArgumentException(other + "The " + name + " starts with " + start + ".");
        }

        private static bool Missing(string option)
        {
            HelmConsole.Error.MarkupLine("[red]A credential is missing.[/] Type it when a terminal asks, or name a file with " + Markup.Escape(option) + " <path>. Nothing was changed.");
            return false;
        }
    }
}
