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
    /// Change a chat connection, turn it on or off, or replace its credentials.
    /// </summary>
    [Description("Change a chat connection, turn it on or off, or replace its credentials")]
    public class ChatConnectionUpdateCommand : ChatCommandBase<ChatConnectionUpdateSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ChatConnectionUpdateSettings settings, CancellationToken cancellationToken)
        {
            ChatConnection? connection = await ReadConnectionAsync(settings.Connection).ConfigureAwait(false);
            if (connection == null) return 1;
            if (!SecretInput.TryReadExpiry(settings.SecretExpires, out DateTime? expires)) return 1;
            ChatConnectionRequest request = new ChatConnectionRequest
            {
                Name = settings.Name, Enabled = settings.Enabled, WorkspaceId = settings.WorkspaceId, AppId = settings.AppId, Delivery = BlackBoxCli.ParseEnum<ChatDeliveryEnum>("--delivery", settings.Delivery), SecretExpiresUtc = expires
            };
            if (!await ChatCredentials.ReadAsync(request, connection.Provider, settings, settings.ReplaceCredentials, cancellationToken).ConfigureAwait(false)) return 1;
            ChatConnection? updated = await PutAsync<ChatConnection>("/api/v1/chat/connections/" + Uri.EscapeDataString(connection.Id), request).ConfigureAwait(false);
            if (updated == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteResponseJson(updated);
                return 0;
            }

            AnsiConsole.MarkupLine("[green]Changed[/] " + Markup.Escape(updated.Name) + ".");
            return updated.Enabled ? await FollowAsync(updated, cancellationToken).ConfigureAwait(false) : 0;
        }
    }
}
