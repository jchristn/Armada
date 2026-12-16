namespace Armada.Core.Models
{
    /// <summary>Fields shown by the local Codex model picker.</summary>
    public sealed record CodexModelOption(string Id, string DisplayName, string[] Efforts, string? DefaultEffort);
}
