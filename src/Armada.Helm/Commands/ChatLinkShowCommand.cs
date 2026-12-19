namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;
    using Spectre.Console.Cli;

    /// <summary>
    /// Show a linked channel.
    /// </summary>
    [Description("Show a linked channel")]
    public class ChatLinkShowCommand : ChatCommandBase<ChatLinkIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ChatLinkIdSettings settings, CancellationToken cancellationToken)
        {
            ChatLink? link = await ReadLinkAsync(settings.Link).ConfigureAwait(false);
            if (link == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(link);
            else ChatRendering.WriteLink(link, await ReadNamesAsync(link.UserIds.Append(link.EmployeeId)).ConfigureAwait(false));
            return 0;
        }
    }
}
