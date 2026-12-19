namespace Armada.Core.Services.Publishing
{
    using System;
    using System.Globalization;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Publishing.GitHub;

    /// <summary>
    /// Sends an outward post to GitHub. It checks first that the target is what the channel says: GitHub numbers issues and pull
    /// requests together, and an authority for one must not reach the other.
    /// </summary>
    internal sealed class GitHubOutwardPoster
    {
        private const string _FindDiscussion = "query($owner:String!,$name:String!,$number:Int!){repository(owner:$owner,name:$name){discussion(number:$number){id url}}}";
        private const string _AddComment = "mutation($id:ID!,$body:String!){addDiscussionComment(input:{discussionId:$id,body:$body}){comment{id url}}}";
        private readonly GitHubApi _Api;

        internal GitHubOutwardPoster(GitHubApi api)
        {
            _Api = api ?? throw new ArgumentNullException(nameof(api));
        }

        internal async Task<OutwardSend> SendAsync(Vessel vessel, OutwardPost post, CancellationToken token)
        {
            GitHubRepositoryAddress address = _Api.AddressOf(vessel);
            switch (post.Kind)
            {
                case OutwardPostKindEnum.ReleaseNotes: return await NotesAsync(address, post, token).ConfigureAwait(false);
                case OutwardPostKindEnum.DiscussionReply: return await DiscussAsync(address, post, token).ConfigureAwait(false);
                default: return await CommentAsync(address, post, token).ConfigureAwait(false);
            }
        }

        private async Task<OutwardSend> CommentAsync(GitHubRepositoryAddress address, OutwardPost post, CancellationToken token)
        {
            string path = "/issues/" + post.Target;
            GitHubReply<GitHubIssueKind> issue = await _Api.GetAsync<GitHubIssueKind>(address, path, token).ConfigureAwait(false);
            if (issue.Value == null) return OutwardSend.Failed("Number " + post.Target + " could not be read: " + issue.Message);
            bool isPull = issue.Value.PullRequest != null;
            if (isPull != (post.Kind == OutwardPostKindEnum.PullRequestComment))
                return OutwardSend.Failed("Number " + post.Target + (isPull ? " is a pull request. Use kind PullRequestComment." : " is an issue. Use kind IssueComment."));
            return Read(await _Api.SendAsync<GitHubPosted>(address, HttpMethod.Post, address.RepositoryUrl + path + "/comments", new GitHubTextBody { Body = post.Text }, token).ConfigureAwait(false));
        }

        // Writing a release for a tag that is not there would create the tag, and notes a person wrote are theirs.
        private async Task<OutwardSend> NotesAsync(GitHubRepositoryAddress address, OutwardPost post, CancellationToken token)
        {
            string tag = Uri.EscapeDataString(post.Target);
            GitHubReply<GitHubReference> reference = await _Api.GetAsync<GitHubReference>(address, "/git/ref/tags/" + tag, token).ConfigureAwait(false);
            if (reference.Value == null) return OutwardSend.Failed("Tag " + post.Target + " could not be read: " + reference.Message);
            GitHubReply<GitHubReleaseFound> release = await _Api.GetAsync<GitHubReleaseFound>(address, "/releases/tags/" + tag, token).ConfigureAwait(false);
            if (release.Value == null && !release.NotFound) return OutwardSend.Failed("The release of tag " + post.Target + " could not be read: " + release.Message);
            if (!String.IsNullOrWhiteSpace(release.Value?.Body)) return OutwardSend.Failed("Tag " + post.Target + " has release notes already. Armada does not write over them: a person can change them on GitHub.");
            GitHubReleaseBody body = new GitHubReleaseBody { TagName = post.Target, Name = release.Value?.Name ?? post.Target, Body = post.Text };
            return release.Value == null
                ? Read(await _Api.SendAsync<GitHubPosted>(address, HttpMethod.Post, address.RepositoryUrl + "/releases", body, token).ConfigureAwait(false))
                : Read(await _Api.SendAsync<GitHubPosted>(address, HttpMethod.Patch, address.RepositoryUrl + "/releases/" + release.Value.Id.ToString(CultureInfo.InvariantCulture), body, token).ConfigureAwait(false));
        }

        private async Task<OutwardSend> DiscussAsync(GitHubRepositoryAddress address, OutwardPost post, CancellationToken token)
        {
            GitHubGraphQlRequest find = new GitHubGraphQlRequest
            {
                Query = _FindDiscussion,
                Variables = new GitHubGraphQlVariables { Owner = address.Owner, Name = address.Repository, Number = Int32.Parse(post.Target, CultureInfo.InvariantCulture) }
            };
            GitHubReply<GitHubGraphQlReply> found = await _Api.SendAsync<GitHubGraphQlReply>(address, HttpMethod.Post, address.GraphQlUrl, find, token).ConfigureAwait(false);
            string? id = found.Value?.Data?.Repository?.Discussion?.Id;
            if (id == null) return OutwardSend.Failed("Discussion " + post.Target + " could not be read: " + ErrorOf(found));
            GitHubGraphQlRequest add = new GitHubGraphQlRequest { Query = _AddComment, Variables = new GitHubGraphQlVariables { Id = id, Body = post.Text } };
            GitHubReply<GitHubGraphQlReply> added = await _Api.SendAsync<GitHubGraphQlReply>(address, HttpMethod.Post, address.GraphQlUrl, add, token).ConfigureAwait(false);
            if (added.Uncertain) return OutwardSend.Unconfirmed(added.Message);
            string? url = added.Value?.Data?.AddDiscussionComment?.Comment?.Url;
            return url == null ? OutwardSend.Failed(ErrorOf(added)) : OutwardSend.Posted(url);
        }

        private static OutwardSend Read(GitHubReply<GitHubPosted> reply)
        {
            if (reply.Success) return OutwardSend.Posted(reply.Value?.HtmlUrl);
            return reply.Uncertain ? OutwardSend.Unconfirmed(reply.Message) : OutwardSend.Failed(reply.Message);
        }

        private static string ErrorOf(GitHubReply<GitHubGraphQlReply> reply)
        {
            string? message = reply.Value?.Errors?.Count > 0 ? reply.Value.Errors[0].Message : null;
            return message ?? (reply.Message.Length > 0 ? reply.Message : "GitHub did not say why.");
        }
    }
}
