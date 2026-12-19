namespace Armada.Core.Services.Publishing.GitHub
{
    /// <summary>
    /// The variables of the two discussion calls.
    /// </summary>
    internal sealed class GitHubGraphQlVariables
    {
        public string? Owner { get; set; } = null;

        public string? Name { get; set; } = null;

        public int? Number { get; set; } = null;

        public string? Id { get; set; } = null;

        public string? Body { get; set; } = null;
    }
}
