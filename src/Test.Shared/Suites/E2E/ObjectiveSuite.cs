namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// End-to-end descriptors for internal-first objective capture and history linkage, ported 1:1
    /// from the retired automated ObjectiveTests suite. Cases share the singleton e2e server fixture
    /// and carry created objective, vessel, voyage, release, captain, and refinement-session
    /// identifiers across cases; the working directory is provisioned by the first case and torn
    /// down by a trailing cleanup case, mirroring the legacy try/finally teardown.
    /// </summary>
    public sealed class ObjectiveSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.Objective";

        private string _ObjectiveId = String.Empty;
        private string _VesselId = String.Empty;
        private string _VoyageId = String.Empty;
        private string _ReleaseId = String.Empty;
        private string _CaptainId = String.Empty;
        private string _WorkingDirectory = String.Empty;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the Objectives suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("objectives_create_list_read_update_delete_and_history_filter", "Objectives_CreateListReadUpdateDeleteAndHistoryFilter", TestTags.Positive, async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this);
                HttpClient authClient = fx.AuthClient;

                _WorkingDirectory = Path.Combine(Path.GetTempPath(), "armada-objective-follow-through-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(_WorkingDirectory);

                HttpResponseMessage createResponse = await authClient.PostAsync("/api/v1/objectives",
                    JsonHelper.ToJsonContent(new
                    {
                        Title = "Objective REST Coverage",
                        Description = "Track internal-first scoped work.",
                        Status = ObjectiveStatusEnum.Scoped,
                        Owner = "qa",
                        Tags = new[] { "history", "objective" },
                        AcceptanceCriteria = new[] { "REST CRUD", "History linkage" }
                    })).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.Created, createResponse.StatusCode);

                Objective created = await JsonHelper.DeserializeAsync<Objective>(createResponse).ConfigureAwait(false);
                _ObjectiveId = created.Id;
                AssertStartsWith("obj_", _ObjectiveId);
                AssertEqual(ObjectiveStatusEnum.Scoped, created.Status);

                HttpResponseMessage getResponse = await authClient.GetAsync("/api/v1/objectives/" + _ObjectiveId).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.OK, getResponse.StatusCode);
                Objective loaded = await JsonHelper.DeserializeAsync<Objective>(getResponse).ConfigureAwait(false);
                AssertEqual(_ObjectiveId, loaded.Id);

                HttpResponseMessage listResponse = await authClient.GetAsync("/api/v1/objectives?maxResults=100").ConfigureAwait(false);
                AssertEqual(HttpStatusCode.OK, listResponse.StatusCode);
                EnumerationResult<Objective> objectives = await JsonHelper.DeserializeAsync<EnumerationResult<Objective>>(listResponse).ConfigureAwait(false);
                AssertTrue(objectives.Objects.Exists(current => current.Id == _ObjectiveId), "Expected objective in list.");

                HttpResponseMessage historyResponse = await authClient.GetAsync(
                    "/api/v1/history?objectiveId=" + Uri.EscapeDataString(_ObjectiveId) + "&maxResults=100").ConfigureAwait(false);
                AssertEqual(HttpStatusCode.OK, historyResponse.StatusCode);
                EnumerationResult<HistoricalTimelineEntry> history = await JsonHelper.DeserializeAsync<EnumerationResult<HistoricalTimelineEntry>>(historyResponse).ConfigureAwait(false);
                AssertTrue(history.Objects.Exists(entry => entry.SourceType == "Objective" && entry.SourceId == _ObjectiveId), "Expected objective timeline entry.");

                HttpResponseMessage updateResponse = await authClient.PutAsync("/api/v1/objectives/" + _ObjectiveId,
                    JsonHelper.ToJsonContent(new
                    {
                        Status = ObjectiveStatusEnum.Completed,
                        EvidenceLinks = new[] { "https://example.test/objective/rest" }
                    })).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.OK, updateResponse.StatusCode);
                Objective updated = await JsonHelper.DeserializeAsync<Objective>(updateResponse).ConfigureAwait(false);
                AssertEqual(ObjectiveStatusEnum.Completed, updated.Status);
                AssertTrue(updated.CompletedUtc.HasValue, "Expected completion timestamp.");

                HttpResponseMessage deleteResponse = await authClient.DeleteAsync("/api/v1/objectives/" + _ObjectiveId).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.NoContent, deleteResponse.StatusCode);
                _ObjectiveId = String.Empty;

                HttpResponseMessage deletedResponse = await authClient.GetAsync("/api/v1/objectives/" + updated.Id).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.NotFound, deletedResponse.StatusCode);
            }));

            cases.Add(CaseAsync("objectives_create_without_auth_returns_401", "Objectives_CreateWithoutAuthReturns401", TestTags.Negative, async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this);
                HttpClient unauthClient = fx.UnauthClient;

                HttpResponseMessage response = await unauthClient.PostAsync("/api/v1/objectives",
                    JsonHelper.ToJsonContent(new
                    {
                        Title = "Unauthorized Objective"
                    })).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.Unauthorized, response.StatusCode);
            }));

            cases.Add(CaseAsync("removed_backlog_and_session_routes_answer_410", "RemovedBacklogAndSessionRoutes_Answer410", TestTags.Negative, async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this);
                HttpClient authClient = fx.AuthClient;

                // AG-3.17: the backlog alias, planning sessions and refinement sessions are gone; each names its replacement.
                HttpResponseMessage backlog = await authClient.GetAsync("/api/v1/backlog").ConfigureAwait(false);
                AssertEqual(HttpStatusCode.Gone, backlog.StatusCode, "backlog list");
                AssertContains("/api/v1/objectives", await backlog.Content.ReadAsStringAsync().ConfigureAwait(false));
                HttpResponseMessage planning = await authClient.PostAsync("/api/v1/planning-sessions", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.Gone, planning.StatusCode, "planning session create");
                AssertContains("/api/v1/conversations", await planning.Content.ReadAsStringAsync().ConfigureAwait(false));
                HttpResponseMessage refinement = await authClient.GetAsync("/api/v1/objective-refinement-sessions/ors_missing").ConfigureAwait(false);
                AssertEqual(HttpStatusCode.Gone, refinement.StatusCode, "refinement session read");
            }));

            cases.Add(CaseAsync("objectives_voyage_and_release_creation_link_back_to_objective", "Objectives_VoyageAndReleaseCreationLinkBackToObjective", TestTags.Positive, async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this);
                HttpClient authClient = fx.AuthClient;

                HttpResponseMessage vesselResponse = await authClient.PostAsync("/api/v1/vessels",
                    JsonHelper.ToJsonContent(new
                    {
                        Name = "Objective Follow Through Vessel",
                        RepoUrl = "file:///tmp/objective-follow-through.git",
                        LocalPath = _WorkingDirectory,
                        WorkingDirectory = _WorkingDirectory,
                        DefaultBranch = "main"
                    })).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.Created, vesselResponse.StatusCode);
                Vessel vessel = await JsonHelper.DeserializeAsync<Vessel>(vesselResponse).ConfigureAwait(false);
                _VesselId = vessel.Id;

                HttpResponseMessage createObjectiveResponse = await authClient.PostAsync("/api/v1/objectives",
                    JsonHelper.ToJsonContent(new
                    {
                        Title = "Objective Follow Through",
                        Status = ObjectiveStatusEnum.Scoped,
                        VesselIds = new[] { _VesselId }
                    })).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.Created, createObjectiveResponse.StatusCode);
                Objective createdObjective = await JsonHelper.DeserializeAsync<Objective>(createObjectiveResponse).ConfigureAwait(false);
                _ObjectiveId = createdObjective.Id;

                HttpResponseMessage createVoyageResponse = await authClient.PostAsync("/api/v1/voyages",
                    JsonHelper.ToJsonContent(new
                    {
                        Title = "Objective Voyage",
                        Description = "Objective follow-through voyage",
                        VesselId = _VesselId,
                        ObjectiveId = _ObjectiveId,
                        Missions = new[]
                        {
                            new
                            {
                                Title = "Objective Mission",
                                Description = "Implement follow-through"
                            }
                        }
                    })).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.Created, createVoyageResponse.StatusCode);
                Voyage voyage = await JsonHelper.DeserializeAsync<Voyage>(createVoyageResponse).ConfigureAwait(false);
                _VoyageId = voyage.Id;

                HttpResponseMessage createReleaseResponse = await authClient.PostAsync("/api/v1/releases",
                    JsonHelper.ToJsonContent(new
                    {
                        VesselId = _VesselId,
                        Title = "Objective Draft Release",
                        ObjectiveIds = new[] { _ObjectiveId }
                    })).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.Created, createReleaseResponse.StatusCode);
                Release release = await JsonHelper.DeserializeAsync<Release>(createReleaseResponse).ConfigureAwait(false);
                _ReleaseId = release.Id;

                HttpResponseMessage objectiveResponse = await authClient.GetAsync("/api/v1/objectives/" + _ObjectiveId).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.OK, objectiveResponse.StatusCode);
                Objective linkedObjective = await JsonHelper.DeserializeAsync<Objective>(objectiveResponse).ConfigureAwait(false);
                AssertTrue(linkedObjective.VoyageIds.Contains(_VoyageId), "Expected voyage link on objective.");
                AssertTrue(linkedObjective.ReleaseIds.Contains(_ReleaseId), "Expected release link on objective.");
                AssertEqual(ObjectiveStatusEnum.Released, linkedObjective.Status);
            }));

            cases.Add(CaseAsync("objective_cleanup_resources", "Objective_CleanupResources", TestTags.Positive, async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this);
                HttpClient authClient = fx.AuthClient;

                if (!String.IsNullOrWhiteSpace(_ObjectiveId))
                {
                    try { await authClient.DeleteAsync("/api/v1/objectives/" + _ObjectiveId).ConfigureAwait(false); } catch { }
                }
                if (!String.IsNullOrWhiteSpace(_ReleaseId))
                {
                    try { await authClient.DeleteAsync("/api/v1/releases/" + _ReleaseId).ConfigureAwait(false); } catch { }
                }
                if (!String.IsNullOrWhiteSpace(_CaptainId))
                {
                    try { await authClient.DeleteAsync("/api/v1/captains/" + _CaptainId).ConfigureAwait(false); } catch { }
                }
                if (!String.IsNullOrWhiteSpace(_VoyageId))
                {
                    try { await authClient.DeleteAsync("/api/v1/voyages/" + _VoyageId).ConfigureAwait(false); } catch { }
                    try { await authClient.DeleteAsync("/api/v1/voyages/" + _VoyageId + "/purge").ConfigureAwait(false); } catch { }
                }
                if (!String.IsNullOrWhiteSpace(_VesselId))
                {
                    try { await authClient.DeleteAsync("/api/v1/vessels/" + _VesselId).ConfigureAwait(false); } catch { }
                }
                try
                {
                    if (!String.IsNullOrWhiteSpace(_WorkingDirectory) && Directory.Exists(_WorkingDirectory))
                        Directory.Delete(_WorkingDirectory, true);
                }
                catch
                {
                }
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Objectives",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<Captain> CreateCaptainAsync(HttpClient authClient, string prefix, string runtime = "ClaudeCode")
        {
            HttpResponseMessage response = await authClient.PostAsync(
                "/api/v1/captains",
                JsonHelper.ToJsonContent(new
                {
                    Name = prefix + "-" + Guid.NewGuid().ToString("N").Substring(0, 8),
                    Runtime = runtime
                })).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.Created, response.StatusCode, "create captain");
            return await JsonHelper.DeserializeAsync<Captain>(response).ConfigureAwait(false);
        }

        private static async Task SetCaptainRuntimeAsync(HttpClient authClient, string captainId, string runtime)
        {
            HttpResponseMessage getResponse = await authClient.GetAsync("/api/v1/captains/" + captainId).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.OK, getResponse.StatusCode, "read captain before runtime update");
            Captain captain = await JsonHelper.DeserializeAsync<Captain>(getResponse).ConfigureAwait(false);

            HttpResponseMessage updateResponse = await authClient.PutAsync(
                "/api/v1/captains/" + captainId,
                JsonHelper.ToJsonContent(new
                {
                    Name = captain.Name,
                    Runtime = runtime
                })).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.OK, updateResponse.StatusCode, "update captain runtime");
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        #endregion
    }
}
