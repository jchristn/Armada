namespace Armada.Core.Services.Publishing.GitHub
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Where the GitHub API of one repository is, and the token that opens it. The token is read when a call is made and is never
    /// part of a message.
    /// </summary>
    internal sealed class GitHubRepositoryAddress
    {
        private readonly Func<CancellationToken, Task<string>> _Token;

        internal string Owner { get; }

        internal string Repository { get; }

        internal string ApiBaseUrl { get; }

        internal string FullName => Owner + "/" + Repository;

        internal string RepositoryUrl => ApiBaseUrl + "/repos/" + Uri.EscapeDataString(Owner) + "/" + Uri.EscapeDataString(Repository);

        // A GitHub Enterprise server has /api/v3 for REST and /api/graphql beside it.
        internal string GraphQlUrl => ApiBaseUrl.EndsWith("/v3", StringComparison.Ordinal) ? ApiBaseUrl.Substring(0, ApiBaseUrl.Length - 3) + "/graphql" : ApiBaseUrl + "/graphql";

        internal GitHubRepositoryAddress(string owner, string repository, string apiBaseUrl, Func<CancellationToken, Task<string>> token)
        {
            Owner = owner;
            Repository = repository;
            ApiBaseUrl = apiBaseUrl;
            _Token = token ?? throw new ArgumentNullException(nameof(token));
        }

        internal Task<string> TokenAsync(CancellationToken token)
        {
            return _Token(token);
        }
    }
}
