namespace Armada.Core.Services.Publishing.GitHub
{
    /// <summary>
    /// A git reference that is written.
    /// </summary>
    internal sealed class GitHubReferenceBody
    {
        public string Ref { get; set; } = "";

        public string Sha { get; set; } = "";
    }
}
