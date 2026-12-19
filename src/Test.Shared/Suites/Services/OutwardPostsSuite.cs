namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Publishing;
    using Armada.Core.Services.Untrusted;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-8.18: what an outward post says, where it goes, who may make it, how often, and what happens when GitHub does not answer. GitHub is a stub.
    /// </summary>
    public sealed class OutwardPostsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.OutwardPosts";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Outward posts", new List<TestCaseDescriptor>
            {
                Case("comment", "A person's comment goes to the issue, is recorded first, and carries no footer", TestTags.Positive, CommentAsync),
                Case("wrong_kind", "A comment on a pull request sent as an issue comment, and a request that lacks something, post nothing", TestTags.Negative, WrongKindAsync),
                Case("redacted", "A secret is taken out by value and by pattern before the post leaves, and the record never holds it", TestTags.Negative, RedactedAsync),
                Case("delivered_value", "A value that was delivered to a run never reaches a post, plain or encoded, whoever posts it", TestTags.Negative, DeliveredValueAsync),
                Case("redactor_fails", "A redactor that fails stops the post", TestTags.Negative, RedactorFailsAsync),
                Case("footer", "An employee's post says that an agent wrote it, and the setting turns that off", TestTags.Positive, FooterAsync),
                Case("authority", "Without a grant a post is proposed, a grant covers only its channel, and a grant for another vessel's channel does not help", TestTags.Negative, AuthorityAsync),
                Case("untrusted", "After untrusted content a grant no longer covers a post, unless it says so for that channel", TestTags.Negative, UntrustedAsync),
                Case("rate", "A grant's rate and the Admiral's own ceiling stop the next post, also when two arrive at once", TestTags.Negative, RateAsync),
                Case("grant_rules", "A grant that covers posts after untrusted content needs a rate and a named channel", TestTags.Negative, GrantRulesAsync),
                Case("unconfirmed", "A post without a clear answer is unconfirmed and is never sent again", TestTags.Negative, UnconfirmedAsync),
                Case("notes", "Release notes never write over notes and never create a tag", TestTags.Negative, NotesAsync),
                Case("discussion", "A reply to a discussion goes through GraphQL", TestTags.Positive, DiscussionAsync)
            });
        }

        private static async Task CommentAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            fx.Issue(4);
            OutwardPost post = await PostAsync(fx, fx.Authority.Admin, Comment(fx, "4", "Fixed in 2.0.0."));
            AssertEqual(OutwardPostStateEnum.Posted, post.State, post.Message);
            AssertEqual("github:acme/widgets/issues", post.Channel);
            AssertContains("#c9", post.Url!);
            AssertContains("Fixed in 2.0.0.", fx.GitHub.Last("POST", PublishingFixture.Repo + "/issues/4/comments").Body);
            OutwardPost stored = (await fx.Db.OutwardPosts.ReadAsync(EmployeeFixture.TenantA, post.Id))!;
            AssertEqual("Posted Fixed in 2.0.0. " + fx.Authority.Admin.UserId, stored.State + " " + stored.Text + " " + stored.UserId);
            AssertEqual(64, stored.TextHash.Length);
        }

        private static async Task WrongKindAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            fx.Issue(5, true);
            OutwardPost wrong = await PostAsync(fx, fx.Authority.Admin, Comment(fx, "5", "Hello"));
            AssertEqual(OutwardPostStateEnum.Failed, wrong.State);
            AssertContains("pull request", wrong.Message!);
            AssertEqual(0, fx.GitHub.CountFor("POST", PublishingFixture.Repo + "/issues/5/comments"));
            OutwardPostRequest pull = Comment(fx, "5", "Hello");
            pull.Kind = OutwardPostKindEnum.PullRequestComment;
            AssertEqual(OutwardPostStateEnum.Posted, (await PostAsync(fx, fx.Authority.Admin, pull)).State);
            int before = fx.GitHub.Log.Count;
            foreach (OutwardPostRequest bad in new[] { Comment(fx, "../../other", "x"), Comment(fx, "0", "x"), Comment(fx, "5", " "), new OutwardPostRequest { VesselId = fx.Vessel.Id, Target = "5", Text = "x" } })
                AssertEqual(400, (await fx.Posts.PostAsync(fx.Authority.Admin, bad)).Status);
            OutwardPostRequest elsewhere = Comment(fx, "5", "x");
            elsewhere.VesselId = "vsl_none";
            AssertEqual(404, (await fx.Posts.PostAsync(fx.Authority.Admin, elsewhere)).Status);
            AssertEqual(before, fx.GitHub.Log.Count, "nothing left");
        }

        private static async Task RedactedAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            fx.Issue(4);
            fx.Posts.Redactor = new StubOutwardRedactor("plain-canary-value");
            string token = "ghp_" + new string('a', 36);
            OutwardPost post = await PostAsync(fx, fx.Authority.Admin, Comment(fx, "4", "It printed plain-canary-value and " + token + "."));
            AssertTrue(post.Redacted);
            string sent = fx.GitHub.Last("POST", PublishingFixture.Repo + "/issues/4/comments").Body;
            string stored = JsonHelper.Serialize((await fx.Db.OutwardPosts.ReadAsync(EmployeeFixture.TenantA, post.Id))!);
            foreach (string text in new[] { sent, stored })
            {
                AssertFalse(text.Contains("plain-canary-value", StringComparison.Ordinal), "by value");
                AssertFalse(text.Contains(token, StringComparison.Ordinal), "by pattern");
                AssertFalse(text.Contains(PublishingFixture.Canary, StringComparison.Ordinal), "the token that posts");
            }
        }

        private static async Task DeliveredValueAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            fx.Issue(4);
            fx.Posts.Redactor = new Armada.Core.Services.Secrets.SecretTextRedactor(fx.Db, null);
            string canary = SecretGrantFixture.Canary();
            Armada.Core.Services.Secrets.DeliveredSecrets.Register("msn_outward_canary", canary);
            string encoded = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(canary));
            OutwardPost post = await PostAsync(fx, fx.Authority.Admin, Comment(fx, "4", "Plain " + canary + ", encoded " + encoded + ", in a link https://example.invalid/?k=" + Uri.EscapeDataString(canary) + "."));
            AssertEqual("Posted True", post.State + " " + post.Redacted, post.Message);
            Armada.Core.Services.Secrets.DeliveredSecrets.EndRun("msn_outward_canary");
            OutwardPost later = await PostAsync(fx, fx.Authority.Admin, Comment(fx, "4", "The run ended and somebody still quotes " + canary + "."));
            AssertTrue(later.Redacted, "a value is watched for after its run");
            string seen = String.Join("\n", fx.GitHub.Log.Select(r => r.Body)) + JsonHelper.Serialize((await fx.Db.OutwardPosts.ReadAsync(EmployeeFixture.TenantA, post.Id))!) + JsonHelper.Serialize(later);
            AssertContains("Plain ", seen);
            foreach (string form in new[] { canary, encoded.TrimEnd('='), Uri.EscapeDataString(canary) }) AssertFalse(seen.Contains(form, StringComparison.Ordinal), "a form of the value reached a post");
        }

        private static async Task RedactorFailsAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            fx.Issue(4);
            fx.Posts.Redactor = new StubOutwardRedactor(null);
            await AssertThrowsAsync<InvalidOperationException>(() => fx.Posts.PostAsync(fx.Authority.Admin, Comment(fx, "4", "Hello")));
            AssertEqual(0, fx.GitHub.Log.Count);
        }

        private static async Task FooterAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            fx.Issue(4);
            await GrantAsync(fx, "github:acme/widgets/issues", null);
            OutwardPost post = await PostAsync(fx, fx.Authority.RunOf(fx.Authority.Builder), Comment(fx, "4", "Hello"));
            AssertContains("Builder, an AI agent", post.Text);
            AssertEqual(fx.Authority.Builder.Id + " " + fx.Authority.Vp.Id, post.EmployeeId + " " + post.ExecutiveId);
            fx.Settings.Outward.Footer = false;
            AssertEqual("Hello", (await PostAsync(fx, fx.Authority.RunOf(fx.Authority.Builder), Comment(fx, "4", "Hello"))).Text);
        }

        private static async Task AuthorityAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            fx.Issue(4);
            OutwardPostRequest comment = Comment(fx, "4", "Hello");
            AssertFalse((await JudgeAsync(fx, comment)).IsAllowed, "no grant");
            await GrantAsync(fx, "github:acme/widgets/releases", null);
            AssertFalse((await JudgeAsync(fx, comment)).IsAllowed, "a grant for release notes");
            AssertFalse((await fx.Posts.PostAsync(fx.Authority.RunOf(fx.Authority.Builder), comment)).Value != null, "the service asks again");
            AssertEqual(0, fx.GitHub.Log.Count);
            await GrantAsync(fx, "github:acme/widgets", null);
            AssertTrue((await JudgeAsync(fx, comment)).IsAllowed, "the whole repository");
        }

        private static async Task UntrustedAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            fx.Issue(4);
            await GrantAsync(fx, "github:acme/widgets/issues", null);
            OutwardPostRequest comment = Comment(fx, "4", "Hello");
            AuthContext run = fx.Authority.RunOf(fx.Authority.Builder);
            Conversation conversation = await fx.Db.Conversations.CreateAsync(new Conversation { TenantId = EmployeeFixture.TenantA, UserId = fx.Authority.Admin.UserId, Title = "t" });
            run.ConversationId = conversation.Id;
            AssertTrue((await JudgeAsync(fx, comment, run)).IsAllowed, "before it read anything");
            await UntrustedInputRecorder.RecordConversationAsync(fx.Db, fx.Logging, EmployeeFixture.TenantA, conversation.Id, "get_pull_request", new List<string> { "pull request" });
            AuthorityDecision after = await JudgeAsync(fx, comment, run);
            AssertFalse(after.IsAllowed, "after it read a stranger's text");
            AssertEqual(AuthorityReasonEnum.ReadUntrusted, after.Reason);

            Lineage peer = await fx.Db.Lineages.CreateAsync(new Lineage { TenantId = EmployeeFixture.TenantA, RootKind = LineageRootKindEnum.Trigger });
            AuthContext triggered = fx.Authority.RunOf(fx.Authority.Builder);
            triggered.LineageId = peer.Id;
            AssertFalse((await JudgeAsync(fx, comment, triggered)).IsAllowed, "work a trigger started");

            await GrantAsync(fx, "github:acme/widgets/issues", r => { r.AfterUntrusted = true; r.RatePerHour = 1; });
            AssertTrue((await JudgeAsync(fx, comment, run)).IsAllowed, "a grant that says so");
            AssertTrue((await PostAsync(fx, run, comment)).AfterUntrusted, "the record says so too");
            AssertFalse((await JudgeAsync(fx, comment, run)).IsAllowed, "its rate is used");
        }

        private static async Task RateAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            fx.Issue(4);
            await GrantAsync(fx, "github:acme/widgets/issues", r => r.RatePerHour = 2);
            AuthContext run = fx.Authority.RunOf(fx.Authority.Builder);
            PublishingOutcome<OutwardPost>[] all = await Task.WhenAll(Enumerable.Range(0, 5).Select(i => fx.Posts.PostAsync(run, Comment(fx, "4", "Hello " + i))));
            AssertEqual(2, all.Count(o => o.Value != null), "two of five");
            AssertTrue(all.Where(o => o.Value == null).All(o => o.Status == 429));
            AssertEqual(2, fx.GitHub.CountFor("POST", PublishingFixture.Repo + "/issues/4/comments"));
            fx.Settings.Outward.MaxPostsPerHour = 3;
            AssertTrue((await fx.Posts.PostAsync(fx.Authority.Admin, Comment(fx, "4", "A person's"))).Value != null);
            AssertEqual(429, (await fx.Posts.PostAsync(fx.Authority.Admin, Comment(fx, "4", "One too many"))).Status, "the Admiral's ceiling holds a person too");
        }

        private static async Task GrantRulesAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            AssertFalse(await MayGrantAsync(fx, AuthorityKindEnum.PostOutward, "github:acme/widgets/issues", null), "no rate");
            AssertFalse(await MayGrantAsync(fx, AuthorityKindEnum.PostOutward, "*", 5), "any channel");
            AssertTrue(await MayGrantAsync(fx, AuthorityKindEnum.PostOutward, "github:acme/widgets/issues", 5));
        }

        private static async Task UnconfirmedAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            fx.Issue(4);
            string path = PublishingFixture.Repo + "/issues/4/comments";
            fx.GitHub.Json("POST", path, "{}", HttpStatusCode.BadGateway);
            AssertEqual(OutwardPostStateEnum.Unconfirmed, (await PostAsync(fx, fx.Authority.Admin, Comment(fx, "4", "Hello"))).State);
            fx.GitHub.On("POST", path, b => throw new HttpRequestException("gone"));
            AssertEqual(OutwardPostStateEnum.Unconfirmed, (await PostAsync(fx, fx.Authority.Admin, Comment(fx, "4", "Hello"))).State);
            AssertEqual(2, fx.GitHub.CountFor("POST", path), "each was sent once");
            OutwardPost cut = await fx.Db.OutwardPosts.CreateAsync(new OutwardPost { TenantId = EmployeeFixture.TenantA, Kind = OutwardPostKindEnum.IssueComment, Channel = "github:acme/widgets/issues", Target = "4", Text = "Hello", TextHash = "x", VesselId = fx.Vessel.Id, State = OutwardPostStateEnum.Sending, CreatedUtc = DateTime.UtcNow.AddHours(-1) });
            AssertEqual(1, await fx.Posts.SettleInterruptedAsync(), "one was being sent when the Admiral stopped");
            AssertEqual(OutwardPostStateEnum.Unconfirmed, (await fx.Db.OutwardPosts.ReadAsync(EmployeeFixture.TenantA, cut.Id))!.State);
            fx.GitHub.Json("POST", path, "{\"message\":\"Locked\"}", HttpStatusCode.Forbidden);
            AssertEqual(OutwardPostStateEnum.Failed, (await PostAsync(fx, fx.Authority.Admin, Comment(fx, "4", "Hello"))).State);
        }

        private static async Task NotesAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            OutwardPostRequest notes = Comment(fx, "v2.0.0", "What changed");
            notes.Kind = OutwardPostKindEnum.ReleaseNotes;
            AssertEqual(OutwardPostStateEnum.Failed, (await PostAsync(fx, fx.Authority.Admin, notes)).State, "no tag");
            fx.GitHub.Json("GET", PublishingFixture.Repo + "/git/ref/tags/v2.0.0", "{\"ref\":\"refs/tags/v2.0.0\",\"object\":{\"sha\":\"" + PublishingFixture.Commit + "\"}}");
            fx.GitHub.Json("POST", PublishingFixture.Repo + "/releases", "{\"id\":3,\"html_url\":\"https://github.example/r/3\"}", HttpStatusCode.Created);
            OutwardPost made = await PostAsync(fx, fx.Authority.Admin, notes);
            AssertEqual("Posted github:acme/widgets/releases", made.State + " " + made.Channel, made.Message);
            fx.GitHub.Json("GET", PublishingFixture.Repo + "/releases/tags/v2.0.0", "{\"id\":3,\"name\":\"2.0\",\"body\":\"A person wrote this\"}");
            AssertEqual(OutwardPostStateEnum.Failed, (await PostAsync(fx, fx.Authority.Admin, notes)).State, "notes are there");
            AssertEqual(0, fx.GitHub.CountFor("PATCH", PublishingFixture.Repo + "/releases/3"));
            fx.GitHub.Json("GET", PublishingFixture.Repo + "/releases/tags/v2.0.0", "{\"id\":3,\"name\":\"2.0\",\"body\":\"\"}");
            fx.GitHub.Json("PATCH", PublishingFixture.Repo + "/releases/3", "{\"id\":3,\"html_url\":\"https://github.example/r/3\"}");
            AssertEqual(OutwardPostStateEnum.Posted, (await PostAsync(fx, fx.Authority.Admin, notes)).State, "an empty release is filled");
        }

        private static async Task DiscussionAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            fx.GitHub.On("POST", "/graphql", body => StubHttpHandler.Response(HttpStatusCode.OK, body.Contains("addDiscussionComment", StringComparison.Ordinal)
                ? "{\"data\":{\"addDiscussionComment\":{\"comment\":{\"id\":\"c\",\"url\":\"https://github.example/d/8#c\"}}}}"
                : "{\"data\":{\"repository\":{\"discussion\":{\"id\":\"D_8\"}}}}"));
            OutwardPostRequest reply = Comment(fx, "8", "An answer");
            reply.Kind = OutwardPostKindEnum.DiscussionReply;
            OutwardPost post = await PostAsync(fx, fx.Authority.Admin, reply);
            AssertEqual("Posted https://github.example/d/8#c", post.State + " " + post.Url, post.Message);
            fx.GitHub.Json("POST", "/graphql", "{\"data\":{\"repository\":{\"discussion\":null}},\"errors\":[{\"message\":\"Not there\"}]}");
            AssertEqual("Failed", (await PostAsync(fx, fx.Authority.Admin, reply)).State.ToString());
        }

        private static OutwardPostRequest Comment(PublishingFixture fx, string target, string text)
        {
            return new OutwardPostRequest { Kind = OutwardPostKindEnum.IssueComment, VesselId = fx.Vessel.Id, Target = target, Text = text };
        }

        private static async Task<OutwardPost> PostAsync(PublishingFixture fx, AuthContext caller, OutwardPostRequest request)
        {
            PublishingOutcome<OutwardPost> outcome = await fx.Posts.PostAsync(caller, request);
            AssertTrue(outcome.Value != null, outcome.Message);
            return outcome.Value!;
        }

        private static Task<AuthorityItem> GrantAsync(PublishingFixture fx, string channel, Action<AuthorityGrantRequest>? change)
        {
            return fx.Authority.GrantAsync(fx.Authority.Builder, AuthorityKindEnum.PostOutward, change, new AuthorityScope(AuthorityScopeKindEnum.Channel, channel));
        }

        private static async Task<bool> MayGrantAsync(PublishingFixture fx, AuthorityKindEnum kind, string channel, int? rate)
        {
            AuthorityGrantRequest request = new AuthorityGrantRequest { Kind = kind, AfterUntrusted = true, RatePerHour = rate, Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Channel, channel) } };
            return (await fx.Authority.Grants.GrantAsync(fx.Authority.Grantor, fx.Authority.Builder.Id, request)).Status == EmployeeWriteStatusEnum.Ok;
        }

        private static Task<AuthorityDecision> JudgeAsync(PublishingFixture fx, OutwardPostRequest request, AuthContext? run = null)
        {
            return fx.Authority.Authority.EvaluateAsync(run ?? fx.Authority.RunOf(fx.Authority.Builder), AuthorityAct.ForTool(OutwardPostService.Tool, JsonHelper.Serialize(request)));
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag });
        }
    }
}
