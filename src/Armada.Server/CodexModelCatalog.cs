namespace Armada.Server
{
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>Route discovery to the same machine and login as the captain.</summary>
    internal static class CodexModelCatalog
    {
        internal static async Task<List<CodexModelOption>> ReadAsync(RuntimeLogin? login, string? harborId,
            HarborConnectionManager? connections, CancellationToken token)
        {
            if (login != null && (login.Runtime != AgentRuntimeEnum.Codex || login.HarborId != harborId))
                throw new ArgumentException("Select a Codex login belonging to this host.");
            if (harborId == null)
                return await Armada.Runtimes.Logins.CodexModelCatalog.ReadAsync(login, token).ConfigureAwait(false);
            if (connections == null || !connections.Supports(harborId, HarborCapabilityFlags.CodexModels))
                throw new InvalidOperationException("Connect a Harbor with Codex model support.");
            HarborCodexModelsRequest request = new()
            {
                RequestId = Guid.NewGuid().ToString("N"), Runtime = AgentRuntimeEnum.Codex,
                LoginId = login?.Id, Mode = login?.Mode ?? RuntimeLoginModeEnum.HostDefault,
                ConfigDirectory = login?.ConfigDirectory
            };
            HarborRuntimeLoginReply? reply = await connections.SendRuntimeLoginAsync(harborId, request, 20000, token).ConfigureAwait(false);
            if (reply is not HarborCodexModelsResult result || !result.Success || result.Models == null)
                throw new InvalidOperationException("Unable to read Codex models on this Harbor.");
            return result.Models;
        }
    }
}
