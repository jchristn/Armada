namespace Armada.Core.Services.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Publishing.GitHub;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Posts where outsiders read (AG-8.18): comments on issues and pull requests, release notes and replies in discussions. Every
    /// post passes the redactor, is recorded before it is sent, counts against a rate per channel and says that an agent wrote it.
    /// </summary>
    public sealed class OutwardPostService : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// The tool an employee posts with, whose authority the service checks again.
        /// </summary>
        public const string Tool = "post_outward";

        /// <summary>
        /// Longest text of a post.
        /// </summary>
        public const int MaxTextLength = 60000;

        /// <summary>
        /// Redacts a post by the values delivered to the run that wrote it (AG-8.7), or null when nothing is delivered.
        /// </summary>
        public IOutwardRedactor? Redactor { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[OutwardPostService] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly AuthorityService _Authority;
        private readonly DateTime _StartedUtc = DateTime.UtcNow;
        private volatile bool _SettledInterrupted = false;
        private readonly GitHubOutwardPoster _Poster;
        private readonly SemaphoreSlim _Claim = new SemaphoreSlim(1, 1);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="authority">Decides what an employee may post.</param>
        /// <param name="api">GitHub.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public OutwardPostService(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging, AuthorityService authority, GitHubApi api)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Authority = authority ?? throw new ArgumentNullException(nameof(authority));
            _Poster = new GitHubOutwardPoster(api);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Release the lock.
        /// </summary>
        public void Dispose()
        {
            _Claim.Dispose();
        }

        /// <summary>
        /// Post a text. The result holds the record, whose state says whether the post was made.
        /// </summary>
        /// <param name="caller">Who posts.</param>
        /// <param name="request">What and where.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The record, or why nothing was sent.</returns>
        /// <exception cref="ArgumentNullException">caller is null.</exception>
        public async Task<PublishingOutcome<OutwardPost>> PostAsync(AuthContext caller, OutwardPostRequest? request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            string? invalid = Check(request);
            if (invalid != null) return PublishingOutcome<OutwardPost>.Fail(400, invalid);
            string tenantId = String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
            Vessel? vessel = await _Database.Vessels.ReadAsync(tenantId, request!.VesselId!, token).ConfigureAwait(false);
            if (vessel == null) return PublishingOutcome<OutwardPost>.Fail(404, "Vessel not found: " + request.VesselId + ".");
            string? channel = OutwardChannels.Of(vessel, request.Kind!.Value);
            if (channel == null) return PublishingOutcome<OutwardPost>.Fail(400, "The repository of " + vessel.Name + " is not on GitHub, the only place Armada posts to.");
            if (!String.IsNullOrEmpty(request.ReleaseId) && (await ReleaseOfAsync(tenantId, request.ReleaseId, token).ConfigureAwait(false))?.VesselId != vessel.Id)
                return PublishingOutcome<OutwardPost>.Fail(404, "Release " + request.ReleaseId + " is no release of " + vessel.Name + ".");

            OutwardPost post = new OutwardPost
            {
                TenantId = tenantId,
                Kind = request.Kind.Value,
                Channel = channel,
                Target = request.Target!.Trim(),
                VesselId = vessel.Id,
                ReleaseId = String.IsNullOrWhiteSpace(request.ReleaseId) ? null : request.ReleaseId,
                UserId = caller.UserId,
                MissionId = caller.MissionId,
                ConversationId = caller.ConversationId,
                LineageId = caller.LineageId
            };
            AuthorityActor actor = await _Authority.ReadActorAsync(caller, null, token).ConfigureAwait(false);
            await AttributeAsync(post, caller, actor, token).ConfigureAwait(false);
            post.AfterUntrusted = await new OutwardLimits(_Database).HasReadUntrustedAsync(actor, token).ConfigureAwait(false);
            await WriteTextAsync(post, request.Text!.Trim(), token).ConfigureAwait(false);

            string? refusal = await ClaimAsync(caller, request, post, token).ConfigureAwait(false);
            if (refusal != null) return PublishingOutcome<OutwardPost>.Fail(429, refusal);
            OutwardSend send;
            try
            {
                send = await _Poster.SendAsync(vessel, post, token).ConfigureAwait(false);
            }
            catch (InvalidOperationException e)
            {
                // No token, or a host this Admiral may not call: nothing left the machine.
                send = OutwardSend.Failed(e.Message);
            }
            catch (OperationCanceledException)
            {
                send = OutwardSend.Unconfirmed("The call was cancelled.");
            }
            catch (Exception e)
            {
                // It may have left before this went wrong, and a record that stays Sending would never say so.
                send = OutwardSend.Unconfirmed(e.Message);
            }

            post.State = send.State;
            post.Url = send.Url;
            post.Message = send.Message;
            post.CompletedUtc = DateTime.UtcNow;

            // The post is out, so a caller that went away does not stop its record.
            await _Database.OutwardPosts.SettleAsync(post, CancellationToken.None).ConfigureAwait(false);
            _Database.Changes.Raise(new RecordChange(RecordChange.OutwardChanged, post.TenantId, post.Id, post.EmployeeId));
            PublishingTelemetry.RecordPost(post);
            _Logging.Info(_Header + "post " + post.Id + " to " + post.Channel + " " + post.Target + ": " + post.State);
            return PublishingOutcome<OutwardPost>.Ok(post, 201);
        }

        /// <summary>
        /// Settle the posts that were being sent when the Admiral stopped: whether they arrived is not known. Does its work once.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were settled.</returns>
        public async Task<int> SettleInterruptedAsync(CancellationToken token = default)
        {
            if (_SettledInterrupted) return 0;
            int settled = await _Database.OutwardPosts.SettleInterruptedAsync(_StartedUtc, "Armada stopped while it sent this. Look at the place it was sent to before you send it again.", token).ConfigureAwait(false);
            _SettledInterrupted = true;
            if (settled > 0) _Logging.Warn(_Header + settled + " post(s) were being sent when Armada stopped; they are unconfirmed");
            return settled;
        }

        /// <summary>
        /// One page of posts.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="query">Paging and filters.</param>
        /// <param name="releaseId">Release they were made for, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        public Task<EnumerationResult<OutwardPost>> EnumerateAsync(string? tenantId, EnumerationQuery query, string? releaseId, CancellationToken token = default)
        {
            return _Database.OutwardPosts.EnumerateAsync(query, tenantId, releaseId, token);
        }

        #endregion

        #region Private-Methods

        private static string? Check(OutwardPostRequest? request)
        {
            if (request == null) return "The body is empty or not valid JSON.";
            if (!request.Kind.HasValue || !Enum.IsDefined(request.Kind.Value)) return "Kind is required: " + String.Join(", ", Enum.GetNames<OutwardPostKindEnum>()) + ".";
            if (String.IsNullOrWhiteSpace(request.VesselId)) return "VesselId is required.";
            if (String.IsNullOrWhiteSpace(request.Target)) return "Target is required: the number of the issue, pull request or discussion, or the tag of the release.";
            if (request.Kind != OutwardPostKindEnum.ReleaseNotes && !(Int32.TryParse(request.Target.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int number) && number > 0))
                return "Target must be the number of the issue, pull request or discussion.";
            if (request.Target.Trim().Length > 200) return "Target is longer than 200 characters.";
            if (String.IsNullOrWhiteSpace(request.Text)) return "Text is required.";
            return request.Text.Length > MaxTextLength ? "Text is longer than " + MaxTextLength + " characters." : null;
        }

        private async Task<Release?> ReleaseOfAsync(string tenantId, string releaseId, CancellationToken token)
        {
            return await _Database.Releases.ReadAsync(releaseId, new ReleaseQuery { TenantId = tenantId }, token).ConfigureAwait(false);
        }

        private async Task AttributeAsync(OutwardPost post, AuthContext caller, AuthorityActor actor, CancellationToken token)
        {
            if (actor.Employee == null) return;
            post.EmployeeId = actor.Employee.Id;
            post.EmployeeName = actor.Employee.Name;
            post.RevisionId = actor.Mission?.RevisionId;
            if (post.RevisionId == null && !String.IsNullOrEmpty(caller.TurnId)) post.RevisionId = (await _Database.Turns.ReadAsync(post.TenantId, caller.TurnId, token).ConfigureAwait(false))?.RevisionId;
            post.LineageId ??= actor.Mission?.LineageId;
            List<Employee> chain = await _Database.Employees.EnumerateChainAsync(post.TenantId, actor.Employee.Id, token).ConfigureAwait(false);
            post.ExecutiveId = chain.FirstOrDefault(e => String.IsNullOrEmpty(e.ParentEmployeeId))?.Id;
        }

        // By value first, where the run was handed values, then by pattern. A redactor that fails stops the post.
        private async Task WriteTextAsync(OutwardPost post, string text, CancellationToken token)
        {
            string byValue = Redactor == null ? text : await Redactor.RedactAsync(post.TenantId, post.MissionId, text, token).ConfigureAwait(false);
            string clean = SecretRedactor.Redact(byValue, out bool redacted);
            post.Redacted = redacted || !String.Equals(byValue, text, StringComparison.Ordinal);
            if (post.EmployeeId != null && _Settings.Outward.Footer) clean += "\n\n---\n_" + post.EmployeeName + ", an AI agent, wrote this._";
            post.Text = clean;
            post.TextHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(clean))).ToLowerInvariant();
        }

        // One post at a time counts and takes its place, so two at once cannot both be the last one a rate allows.
        private async Task<string?> ClaimAsync(AuthContext caller, OutwardPostRequest request, OutwardPost post, CancellationToken token)
        {
            await _Claim.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (CallerKinds.Of(caller) == AuthorityCallerEnum.Employee)
                {
                    AuthorityDecision decision = await _Authority.EvaluateAsync(caller, AuthorityAct.ForTool(Tool, JsonSerializer.Serialize(request)), null, token).ConfigureAwait(false);
                    if (!decision.IsAllowed) return decision.Message;
                }

                long posted = await _Database.OutwardPosts.CountSinceAsync(post.TenantId, post.Channel, null, DateTime.UtcNow.AddHours(-1), token).ConfigureAwait(false);
                if (posted >= _Settings.Outward.MaxPostsPerHour)
                    return "This Admiral allows " + _Settings.Outward.MaxPostsPerHour + " posts an hour to " + post.Channel + ", and they are used. Try again later.";
                await _Database.OutwardPosts.CreateAsync(post, token).ConfigureAwait(false);
                _Database.Changes.Raise(new RecordChange(RecordChange.OutwardChanged, post.TenantId, post.Id, post.EmployeeId));
                return null;
            }
            finally
            {
                _Claim.Release();
            }
        }

        #endregion
    }
}
