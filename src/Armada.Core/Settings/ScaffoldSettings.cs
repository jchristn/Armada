namespace Armada.Core.Settings
{
    /// <summary>
    /// New repositories (AG-6.16): where templates are found and where repositories are created. With no local repository
    /// root, repositories are created on GitHub with the Admiral's <see cref="ArmadaSettings.GitHubToken"/>.
    /// </summary>
    public class ScaffoldSettings
    {
        /// <summary>
        /// Directory whose subdirectories are the templates a scaffold may name. Null offers no templates: a repository then
        /// starts from nothing.
        /// </summary>
        public string? TemplateDirectory { get; set; } = null;

        /// <summary>
        /// Directory under which the Admiral creates bare repositories, one folder per account, instead of creating them on
        /// GitHub. For self-hosted remotes and tests. Null creates them on GitHub.
        /// </summary>
        public string? LocalRepositoryRoot { get; set; } = null;
    }
}
