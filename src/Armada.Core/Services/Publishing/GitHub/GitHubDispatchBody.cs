namespace Armada.Core.Services.Publishing.GitHub
{
    using System.Collections.Generic;

    /// <summary>
    /// The start of a workflow.
    /// </summary>
    internal sealed class GitHubDispatchBody
    {
        public string Ref { get; set; } = "";

        public Dictionary<string, string>? Inputs { get; set; } = null;
    }
}
