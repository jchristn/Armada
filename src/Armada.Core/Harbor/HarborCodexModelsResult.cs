namespace Armada.Core.Harbor
{
    using Armada.Core.Models;

    /// <summary>Only the public model and reasoning metadata crosses the link.</summary>
    public sealed class HarborCodexModelsResult : HarborRuntimeLoginReply
    {
        /// <summary>Models visible to this login.</summary>
        public List<CodexModelOption> Models { get; set; } = new();
    }
}
