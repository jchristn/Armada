namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;
    using Spectre.Console.Cli;

    /// <summary>
    /// Show a chat connection: how it stands, and what helps.
    /// </summary>
    [Description("Show a chat connection: how it stands, and what helps")]
    public class ChatConnectionShowCommand : ChatCommandBase<ChatConnectionIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ChatConnectionIdSettings settings, CancellationToken cancellationToken)
        {
            ChatConnection? connection = await ReadConnectionAsync(settings.Connection).ConfigureAwait(false);
            if (connection == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(connection);
            else ChatRendering.WriteConnection(connection);
            return 0;
        }
    }
}
