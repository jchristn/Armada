namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Link your own chat account: prints a code that you send to the app.
    /// </summary>
    [Description("Link your own chat account: prints a code that you send to the app")]
    public class ChatPersonLinkCommand : ChatCommandBase<ChatConnectionIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ChatConnectionIdSettings settings, CancellationToken cancellationToken)
        {
            ChatConnection? connection = await ReadConnectionAsync(settings.Connection).ConfigureAwait(false);
            if (connection == null) return 1;
            ChatLinkCodeResult? code = await PostAsync<ChatLinkCodeResult>("/api/v1/chat/connections/" + Uri.EscapeDataString(connection.Id) + "/link-code", new { }).ConfigureAwait(false);
            if (code == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteResponseJson(code);
                return 0;
            }

            AnsiConsole.MarkupLine("Code: [bold]" + Markup.Escape(code.Code) + "[/]");
            AnsiConsole.MarkupLine(Markup.Escape(code.Instruction));
            AnsiConsole.MarkupLine("It works once, until " + ListNotes.When(code.ExpiresUtc) + ". Then see it with: [green]armada chat person list[/]");
            if (connection.State != ChatConnectionStateEnum.Connected) AnsiConsole.MarkupLine("[gold1]The connection does not work at the moment.[/] The code is read once it does: armada chat connection show " + connection.Id);
            return 0;
        }
    }
}
