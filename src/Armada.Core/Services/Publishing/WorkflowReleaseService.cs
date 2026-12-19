namespace Armada.Core.Services.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Publishing.GitHub;
    using SyslogLogging;

    /// <summary>
    /// Publishes through a workflow of the repository (AG-8.20): it starts the workflow, or pushes the tag that starts it, and
    /// follows the run. Pushing that tag is the publish, so it is offered only where the remote protects the tags. Either way a
    /// person has approved exactly this version and commit first, and no registry key is involved.
    /// </summary>
    public sealed class WorkflowReleaseService : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// How long a run may take to appear after the workflow was asked for.
        /// </summary>
        internal TimeSpan AppearsWithin { get; set; } = TimeSpan.FromMinutes(30);

        /// <summary>
        /// Reads the approval of a release (AG-8.11), or null: then nothing is approved, so nothing starts.
        /// </summary>
        public IReleaseApprovalReader? Approvals { get; set; } = null;

        /// <summary>
        /// Takes the release on once its workflow ended well, or null.
        /// </summary>
        public IReleaseWorkflowFollowUp? FollowUp { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[WorkflowReleaseService] ";
        private const int _MaxPerPass = 50;
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly GitHubApi _Api;
        private readonly IRemoteProtectionReader _Protection;
        private readonly IDependentUpdates _Updates;
        private readonly SemaphoreSlim _Start = new SemaphoreSlim(1, 1);
        private readonly SemaphoreSlim _Follow = new SemaphoreSlim(1, 1);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="api">GitHub.</param>
        /// <param name="protection">What the remote protects.</param>
        /// <param name="updates">Refuses the release of a repository that another release's update reached.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public WorkflowReleaseService(DatabaseDriver database, LoggingModule logging, GitHubApi api, IRemoteProtectionReader protection, IDependentUpdates updates)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Api = api ?? throw new ArgumentNullException(nameof(api));
            _Protection = protection ?? throw new ArgumentNullException(nameof(protection));
            _Updates = updates ?? throw new ArgumentNullException(nameof(updates));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Release the lock.
        /// </summary>
        public void Dispose()
        {
            _Start.Dispose();
            _Follow.Dispose();
        }

        /// <summary>
        /// Start the workflow that publishes a release. Asking again for the same approval returns what is recorded.
        /// </summary>
        /// <param name="caller">Who asks.</param>
        /// <param name="vesselId">The vessel the caller named, which must be the release's.</param>
        /// <param name="releaseId">Release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The record, or why nothing was started.</returns>
        /// <exception cref="ArgumentNullException">caller is null.</exception>
        public async Task<PublishingOutcome<ReleaseWorkflow>> StartAsync(AuthContext caller, string? vesselId, string? releaseId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            string tenantId = String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
            Release? release = String.IsNullOrWhiteSpace(releaseId) ? null : await _Database.Releases.ReadAsync(releaseId, new ReleaseQuery { TenantId = tenantId }, token).ConfigureAwait(false);
            if (release == null) return Refuse(404, "Release not found: " + releaseId + ".");
            Vessel? vessel = release.VesselId == null ? null : await _Database.Vessels.ReadAsync(tenantId, release.VesselId, token).ConfigureAwait(false);
            if (vessel == null || vesselId != null && vesselId != vessel.Id) return Refuse(404, "Release " + release.Id + " is no release of vessel " + vesselId + ".");
            if (vessel.ReleasePublisher == ReleasePublisherEnum.Agent) return Refuse(400, vessel.Name + " is published by the agent and not by a workflow. Set its release publisher first.");
            if (String.IsNullOrWhiteSpace(vessel.ReleaseWorkflow)) return Refuse(400, vessel.Name + " names no release workflow. Set the file name of the workflow that publishes, such as release.yml.");

            await _Start.WaitAsync(token).ConfigureAwait(false);
            try
            {
                return await StartOneAsync(caller, tenantId, release, vessel, token).ConfigureAwait(false);
            }
            catch (InvalidOperationException e)
            {
                return Refuse(409, e.Message);
            }
            finally
            {
                _Start.Release();
            }
        }

        /// <summary>
        /// Follow every workflow that has not ended: find its run, read how it stands and take a good one on.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task FollowAsync(CancellationToken token = default)
        {
            await FollowEachAsync(workflow => true, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Ask GitHub now about the unfinished workflows of one repository, because it sent word that a run changed (AG-5.7). What it
        /// sent decides nothing: the state, the commit and the conclusion are read from GitHub, as on every other pass.
        /// </summary>
        /// <param name="tenantId">Tenant whose trigger received the word.</param>
        /// <param name="repository">Repository, as owner/name.</param>
        /// <param name="runId">Run that changed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many workflows were asked about.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tenantId or repository is null or empty.</exception>
        public async Task<int> FollowRunAsync(string tenantId, string repository, long runId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(repository)) throw new ArgumentNullException(nameof(repository));
            HashSet<string> vessels = new HashSet<string>(StringComparer.Ordinal);
            foreach (ReleaseWorkflow workflow in await _Database.ReleaseWorkflows.ListUnfinishedAsync(_MaxPerPass, token).ConfigureAwait(false))
            {
                if (workflow.TenantId != tenantId || workflow.RunId.HasValue && workflow.RunId != runId) continue;
                Vessel? vessel = await _Database.Vessels.ReadAsync(tenantId, workflow.VesselId, token).ConfigureAwait(false);
                if (vessel != null && IsRepository(vessel, repository)) vessels.Add(vessel.Id);
            }

            return vessels.Count == 0 ? 0 : await FollowEachAsync(w => w.TenantId == tenantId && vessels.Contains(w.VesselId) && (!w.RunId.HasValue || w.RunId == runId), token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        // One pass at a time: a run that ended is taken on once, whether the timer or a delivery of GitHub noticed it.
        private async Task<int> FollowEachAsync(Func<ReleaseWorkflow, bool> wanted, CancellationToken token)
        {
            int followed = 0;
            await _Follow.WaitAsync(token).ConfigureAwait(false);
            try
            {
                foreach (ReleaseWorkflow workflow in (await _Database.ReleaseWorkflows.ListUnfinishedAsync(_MaxPerPass, token).ConfigureAwait(false)).Where(wanted))
                {
                    followed++;
                    try
                    {
                        await FollowOneAsync(workflow, token).ConfigureAwait(false);
                    }
                    catch (Exception e) when (!(e is OperationCanceledException && token.IsCancellationRequested))
                    {
                        _Logging.Warn(_Header + "could not follow the workflow of release " + workflow.ReleaseId + ": " + e.Message);
                    }
                }
            }
            finally
            {
                _Follow.Release();
            }

            return followed;
        }

        private bool IsRepository(Vessel vessel, string repository)
        {
            try
            {
                return String.Equals(_Api.AddressOf(vessel).FullName, repository, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception e) when (e is InvalidOperationException || e is ArgumentException)
            {
                return false;
            }
        }

        private async Task<PublishingOutcome<ReleaseWorkflow>> StartOneAsync(AuthContext caller, string tenantId, Release release, Vessel vessel, CancellationToken token)
        {
            ReleaseApprovalFacts? approval = Approvals == null ? null : await Approvals.FindAsync(tenantId, release.Id, token).ConfigureAwait(false);
            string? refusal = RefuseApproval(release, vessel, tenantId, approval);
            if (refusal != null) return Refuse(409, refusal);

            // A release of the pipeline is verified first, by somebody who does not publish it (AG-8.12).
            ReleaseRun? pipeline = await _Database.ReleaseRuns.ReadAsync(release.Id, token).ConfigureAwait(false);
            if (pipeline != null && (pipeline.DryRun || pipeline.Stage != ReleaseStageEnum.Publish || !String.Equals(pipeline.VerifiedCommit, approval!.Commit, StringComparison.Ordinal)))
                return Refuse(409, "This release is in " + pipeline.Stage + ". Its workflow starts once Verify passed the approved commit.");

            ReleaseWorkflow? before = await _Database.ReleaseWorkflows.ReadAsync(tenantId, release.Id, token).ConfigureAwait(false);
            if (before != null && !(before.State == ReleaseWorkflowStateEnum.Failed && (before.ApprovalId != approval!.Id || before.RunId == null))) return PublishingOutcome<ReleaseWorkflow>.Ok(before);

            // The run that asks, and whatever it came from: a release another release caused needs its own approval (AG-8.16).
            Mission? run = String.IsNullOrEmpty(caller.MissionId) ? null : await _Database.Missions.ReadAsync(tenantId, caller.MissionId, token).ConfigureAwait(false);
            foreach (string lineage in new[] { caller.LineageId, run?.LineageId, approval!.LineageId }.Where(l => !String.IsNullOrEmpty(l)).Select(l => l!).Distinct(StringComparer.Ordinal))
            {
                refusal = await _Updates.ReleaseRefusalAsync(tenantId, vessel.Id, release.Version, lineage, approval, token).ConfigureAwait(false);
                if (refusal != null) return Refuse(409, refusal);
            }

            string branch = String.IsNullOrWhiteSpace(vessel.DefaultBranch) ? "main" : vessel.DefaultBranch;
            refusal = await ReleaseTagPolicy.RefusalAsync(_Database, vessel, branch, token).ConfigureAwait(false);
            if (refusal != null) return Refuse(409, refusal);

            string pattern = RemoteProtectionService.PatternOf(await _Database.VesselReleaseSettings.ReadAsync(vessel.Id, token).ConfigureAwait(false));
            ReleaseWorkflow workflow = new ReleaseWorkflow
            {
                ReleaseId = release.Id,
                TenantId = tenantId,
                VesselId = vessel.Id,
                Publisher = vessel.ReleasePublisher,
                Workflow = vessel.ReleaseWorkflow!.Trim(),
                Version = approval.Version,
                Commit = approval.Commit!,
                TagName = TagOf(release, pattern),
                ApprovalId = approval.Id,
                EmployeeId = caller.EmployeeId ?? run?.EmployeeId,
                LineageId = caller.LineageId ?? run?.LineageId
            };
            GitHubRepositoryAddress address = _Api.AddressOf(vessel);
            refusal = workflow.Publisher == ReleasePublisherEnum.WorkflowOnTag
                ? await RefuseTagAsync(vessel, workflow, pattern, token).ConfigureAwait(false)
                : await RefuseBranchAsync(address, branch, workflow, token).ConfigureAwait(false);
            if (refusal != null) return Refuse(409, refusal);

            if (before != null) await _Database.ReleaseWorkflows.UpdateAsync(workflow, token).ConfigureAwait(false);
            else if (!await _Database.ReleaseWorkflows.TryClaimAsync(workflow, token).ConfigureAwait(false))
                return PublishingOutcome<ReleaseWorkflow>.Ok((await _Database.ReleaseWorkflows.ReadAsync(tenantId, release.Id, token).ConfigureAwait(false))!);

            // From here the workflow may have started, so a caller that goes away does not stop its record.
            await AskAsync(address, branch, workflow).ConfigureAwait(false);
            await _Database.ReleaseWorkflows.UpdateAsync(workflow, CancellationToken.None).ConfigureAwait(false);
            PublishingTelemetry.RecordWorkflow(workflow);
            await RecordAsync(workflow, "release.workflow_started", caller.UserId).ConfigureAwait(false);
            return PublishingOutcome<ReleaseWorkflow>.Ok(workflow, 201);
        }

        private static string? RefuseApproval(Release release, Vessel vessel, string tenantId, ReleaseApprovalFacts? approval)
        {
            if (approval == null || String.IsNullOrEmpty(approval.ApprovedByUserId)) return "Nobody has approved this release. A person approves the version before its workflow starts.";
            if (approval.TenantId != tenantId || approval.VesselId != vessel.Id) return "The approval is for another vessel.";
            if (!String.Equals(approval.Version, release.Version, StringComparison.Ordinal)) return "The approval is for version " + approval.Version + " and the release says " + (release.Version ?? "none") + ".";
            return String.IsNullOrEmpty(approval.Commit) ? "The approval names no commit, so Armada cannot tell what the workflow would publish." : null;
        }

        private static string TagOf(Release release, string pattern)
        {
            if (!String.IsNullOrWhiteSpace(release.TagName)) return release.TagName.Trim();
            return pattern.Contains('*') ? pattern.Replace("**", "*").Replace("*", release.Version) : pattern + release.Version;
        }

        private async Task<string?> RefuseTagAsync(Vessel vessel, ReleaseWorkflow workflow, string pattern, CancellationToken token)
        {
            if (!RemoteProtectionService.Matches(workflow.TagName, pattern)) return "Tag " + workflow.TagName + " does not match " + pattern + ", the release tags of " + vessel.Name + ".";
            RemoteProtection protection = await _Protection.ReadAsync(vessel, token).ConfigureAwait(false);
            if (protection.TagState == RemoteProtectionStateEnum.Protected && protection.TagCreationState == RemoteProtectionStateEnum.Protected) return null;
            return "Pushing the tag publishes, and the remote does not protect " + pattern + " well enough for that. " + String.Join(" ", protection.Findings);
        }

        // A dispatch names a branch and no commit, so the branch has to stand at the commit that was approved.
        private async Task<string?> RefuseBranchAsync(GitHubRepositoryAddress address, string branch, ReleaseWorkflow workflow, CancellationToken token)
        {
            GitHubReply<GitHubBranch> head = await _Api.GetAsync<GitHubBranch>(address, "/branches/" + Uri.EscapeDataString(branch), token).ConfigureAwait(false);
            if (head.Value == null) return "Branch " + branch + " could not be read: " + head.Message;
            return String.Equals(head.Value.Commit?.Sha, workflow.Commit, StringComparison.OrdinalIgnoreCase) ? null
                : "Branch " + branch + " has moved since the approval: it is at " + head.Value.Commit?.Sha + " and " + workflow.Commit + " was approved. Propose the version again.";
        }

        private async Task AskAsync(GitHubRepositoryAddress address, string branch, ReleaseWorkflow workflow)
        {
            CancellationToken none = CancellationToken.None;
            GitHubReply<GitHubReference> asked;
            if (workflow.Publisher == ReleasePublisherEnum.WorkflowDispatch)
            {
                string url = address.RepositoryUrl + "/actions/workflows/" + Uri.EscapeDataString(workflow.Workflow!) + "/dispatches";
                asked = await _Api.SendAsync<GitHubReference>(address, HttpMethod.Post, url, new GitHubDispatchBody { Ref = branch }, none).ConfigureAwait(false);
            }
            else
            {
                asked = await _Api.SendAsync<GitHubReference>(address, HttpMethod.Post, address.RepositoryUrl + "/git/refs", new GitHubReferenceBody { Ref = "refs/tags/" + workflow.TagName, Sha = workflow.Commit }, none).ConfigureAwait(false);
                if (!asked.Success && !asked.Uncertain && await StandsAsync(address, workflow, none).ConfigureAwait(false)) asked = new GitHubReply<GitHubReference> { Status = System.Net.HttpStatusCode.OK };
            }

            if (asked.Success)
            {
                workflow.State = ReleaseWorkflowStateEnum.Started;
                return;
            }

            // Without a clear answer it stays claimed. Following it finds the run when there is one.
            workflow.Message = asked.Uncertain ? asked.Message + " It may have started, and Armada looks for its run." : "GitHub refused: " + asked.Message;
            if (asked.Uncertain) return;
            workflow.State = ReleaseWorkflowStateEnum.Failed;
            workflow.CompletedUtc = DateTime.UtcNow;
        }

        // A tag that is there already counts as pushed only when it stands at the approved commit.
        private async Task<bool> StandsAsync(GitHubRepositoryAddress address, ReleaseWorkflow workflow, CancellationToken token)
        {
            GitHubReply<GitHubReference> there = await _Api.GetAsync<GitHubReference>(address, "/git/ref/tags/" + Uri.EscapeDataString(workflow.TagName), token).ConfigureAwait(false);
            return String.Equals(there.Value?.Object?.Sha, workflow.Commit, StringComparison.OrdinalIgnoreCase);
        }

        private async Task FollowOneAsync(ReleaseWorkflow workflow, CancellationToken token)
        {
            Vessel? vessel = await _Database.Vessels.ReadAsync(workflow.TenantId, workflow.VesselId, token).ConfigureAwait(false);
            if (vessel == null)
            {
                await EndAsync(workflow, false, "The vessel was removed, so the workflow is no longer followed.", token).ConfigureAwait(false);
                return;
            }

            GitHubRepositoryAddress address = _Api.AddressOf(vessel);
            GitHubRun? run;
            if (workflow.RunId.HasValue)
            {
                GitHubReply<GitHubRun> known = await _Api.GetAsync<GitHubRun>(address, "/actions/runs/" + workflow.RunId.Value, token).ConfigureAwait(false);
                if (known.NotFound)
                {
                    await EndAsync(workflow, false, "GitHub no longer has run " + workflow.RunId.Value + ", so how it ended is not known. Check the registry.", token).ConfigureAwait(false);
                    return;
                }

                run = known.Value;
            }
            else
            {
                GitHubReply<GitHubRuns> runs = await ListRunsAsync(address, workflow, token).ConfigureAwait(false);
                if (!runs.Success && !runs.NotFound)
                {
                    // Not being told of a run is not the same as there being none: ending here would let it be started twice.
                    string unread = "The runs of " + workflow.Workflow + " could not be read: " + runs.Message;
                    if (workflow.Message == unread) return;
                    workflow.Message = unread;
                    await _Database.ReleaseWorkflows.UpdateAsync(workflow, token).ConfigureAwait(false);
                    return;
                }

                run = Pick(runs.Value, workflow);
            }

            if (run == null)
            {
                if (!workflow.RunId.HasValue && DateTime.UtcNow - workflow.CreatedUtc > AppearsWithin)
                    await EndAsync(workflow, false, "No run of " + workflow.Workflow + " appeared within " + (int)AppearsWithin.TotalMinutes + " minutes. Look at the repository's Actions page before starting it again.", token).ConfigureAwait(false);
                return;
            }

            ReleaseWorkflowStateEnum before = workflow.State;
            workflow.RunId = run.Id;
            workflow.RunUrl = run.HtmlUrl;
            if (!String.Equals(run.HeadSha, workflow.Commit, StringComparison.OrdinalIgnoreCase))
                await EndAsync(workflow, false, "The run works on commit " + run.HeadSha + " and " + workflow.Commit + " was approved. Stop it on GitHub and check the registry.", token).ConfigureAwait(false);
            else if (run.Status == "completed")
                await EndAsync(workflow, run.Conclusion == "success", run.Conclusion == "success" ? null : "The workflow ended as " + run.Conclusion + ".", token).ConfigureAwait(false);
            else if (before != ReleaseWorkflowStateEnum.Running)
            {
                workflow.State = ReleaseWorkflowStateEnum.Running;
                workflow.Message = null;
                await _Database.ReleaseWorkflows.UpdateAsync(workflow, token).ConfigureAwait(false);
            }
        }

        private Task<GitHubReply<GitHubRuns>> ListRunsAsync(GitHubRepositoryAddress address, ReleaseWorkflow workflow, CancellationToken token)
        {
            bool tag = workflow.Publisher == ReleasePublisherEnum.WorkflowOnTag;
            string path = "/actions/workflows/" + Uri.EscapeDataString(workflow.Workflow!) + "/runs?per_page=50&event=" + (tag ? "push&branch=" + Uri.EscapeDataString(workflow.TagName) : "workflow_dispatch");
            return _Api.GetAsync<GitHubRuns>(address, path, token);
        }

        // A dispatch that raced with a push runs on another commit. It is still this release's run, so the commit is judged after.
        private static GitHubRun? Pick(GitHubRuns? runs, ReleaseWorkflow workflow)
        {
            bool tag = workflow.Publisher == ReleasePublisherEnum.WorkflowOnTag;

            // The two clocks may differ a little.
            return runs?.WorkflowRuns
                .Where(r => r.CreatedAt.ToUniversalTime() >= workflow.CreatedUtc.AddMinutes(-2) && (!tag || r.HeadBranch == workflow.TagName))
                .OrderByDescending(r => String.Equals(r.HeadSha, workflow.Commit, StringComparison.OrdinalIgnoreCase)).ThenBy(r => r.CreatedAt).FirstOrDefault();
        }

        private async Task EndAsync(ReleaseWorkflow workflow, bool good, string? message, CancellationToken token)
        {
            workflow.State = good ? ReleaseWorkflowStateEnum.Succeeded : ReleaseWorkflowStateEnum.Failed;
            workflow.CompletedUtc = DateTime.UtcNow;
            workflow.Message = message ?? (FollowUp == null ? "The workflow ended well. Confirm the version in the registry, then mark the release shipped." : null);
            await _Database.ReleaseWorkflows.UpdateAsync(workflow, token).ConfigureAwait(false);
            PublishingTelemetry.RecordWorkflow(workflow);
            await RecordAsync(workflow, good ? "release.workflow_succeeded" : "release.workflow_failed", null).ConfigureAwait(false);
            if (!good || FollowUp == null) return;
            workflow.Message = await FollowUp.SucceededAsync(workflow, token).ConfigureAwait(false);
            await _Database.ReleaseWorkflows.UpdateAsync(workflow, token).ConfigureAwait(false);
        }

        private Task RecordAsync(ReleaseWorkflow workflow, string type, string? userId)
        {
            return _Database.Events.CreateAsync(new ArmadaEvent(type, "Workflow " + workflow.Workflow + " for version " + workflow.Version + ": " + workflow.State + ". " + workflow.Message)
            {
                TenantId = workflow.TenantId,
                UserId = userId,
                EntityType = "release",
                EntityId = workflow.ReleaseId,
                VesselId = workflow.VesselId,
                EmployeeId = workflow.EmployeeId
            });
        }

        private static PublishingOutcome<ReleaseWorkflow> Refuse(int status, string message)
        {
            return PublishingOutcome<ReleaseWorkflow>.Fail(status, message);
        }

        #endregion
    }
}
