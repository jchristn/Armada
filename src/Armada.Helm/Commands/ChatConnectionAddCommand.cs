namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Connect a Slack workspace or a Teams bot.
    /// </summary>
    [Description("Connect a Slack workspace or a Teams bot")]
    public class ChatConnectionAddCommand : ChatCommandBase<ChatConnectionAddSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ChatConnectionAddSettings settings, CancellationToken cancellationToken)
        {
            ChatProviderEnum provider = BlackBoxCli.ParseEnum<ChatProviderEnum>("--provider", settings.Provider) ?? throw new ArgumentException("--provider is Slack or Teams.");
            if (provider == ChatProviderEnum.Teams && (String.IsNullOrWhiteSpace(settings.WorkspaceId) || String.IsNullOrWhiteSpace(settings.AppId)))
                throw new ArgumentException("Teams needs --tenant-id and --app-id. Both are on the Overview page of the app registration in Microsoft Entra.");
            if (!SecretInput.TryReadExpiry(settings.SecretExpires, out DateTime? expires)) return 1;
            ChatConnectionRequest request = new ChatConnectionRequest
            {
                Name = settings.Name, Provider = provider, WorkspaceId = settings.WorkspaceId, AppId = settings.AppId, Delivery = BlackBoxCli.ParseEnum<ChatDeliveryEnum>("--delivery", settings.Delivery), SecretExpiresUtc = expires
            };
            if (provider == ChatProviderEnum.Teams && request.Delivery == null) request.Delivery = ChatDeliveryEnum.Https;
            if (!await ChatCredentials.ReadAsync(request, provider, settings, true, cancellationToken).ConfigureAwait(false)) return 1;
            ChatConnection? created = await PostAsync<ChatConnection>("/api/v1/chat/connections", request).ConfigureAwait(false);
            if (created == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteResponseJson(created);
                return 0;
            }

            AnsiConsole.MarkupLine("[green]Added[/] " + Markup.Escape(created.Name) + " (" + created.Id + "). Its credentials are in the vault and are never shown again.");
            return await FollowAsync(created, cancellationToken).ConfigureAwait(false);
        }
    }
}
