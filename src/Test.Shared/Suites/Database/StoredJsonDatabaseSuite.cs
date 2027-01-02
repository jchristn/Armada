namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Data.Sqlite;
    using Npgsql;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Verifies that invalid stored JSON, and a safety setting that cannot be read, remain read failures and are not
    /// replaced by a default value.
    /// </summary>
    public sealed class StoredJsonDatabaseSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Database.StoredJson";
        private const string _UnreadableFlag = "not-a-flag";
        private const string _StoredSecretName = "stored-private-name";

        private static readonly string[] _VesselFlagColumns = new string[]
        {
            "secret_scan_enabled",
            "require_passing_checks_to_land",
            "require_pull_request_for_protected_branches",
            "require_merge_queue_for_release_branches"
        };

        private static readonly string[] _VesselPatternColumns = new string[]
        {
            "protected_branch_patterns_json",
            "protected_path_patterns_json",
            "private_identifier_denylist_json"
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the stored JSON regression cases.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("project_profile_invalid_skills_json_fails_without_rewrite", "Invalid project profile JSON fails without rewrite", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    ProjectProfile profile = new ProjectProfile { Name = UniqueName("stored-json-project") };
                    await testDb.Driver.ProjectProfiles.CreateAsync(profile);
                    await SetInvalidJsonAsync(testDb, "project_profiles", "skills_json", profile.Id);
                    await AssertReadFailsAsync(() => testDb.Driver.ProjectProfiles.ReadAsync(profile.Id), "skills_json", profile.Id);
                    await AssertStoredJsonAsync(testDb, "project_profiles", "skills_json", profile.Id);
                }
            }));

            cases.Add(CaseAsync("project_profile_empty_json_keeps_default", "Empty project profile JSON keeps its default", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    ProjectProfile profile = new ProjectProfile { Name = UniqueName("stored-json-project-empty") };
                    await testDb.Driver.ProjectProfiles.CreateAsync(profile);
                    using (DbConnection connection = CreateConnection(testDb))
                    {
                        await connection.OpenAsync();
                        using (DbCommand command = connection.CreateCommand())
                        {
                            command.CommandText = "UPDATE project_profiles SET skills_json = '' WHERE id = @id";
                            AddParameter(command, "@id", profile.Id);
                            AssertEqual(1, await command.ExecuteNonQueryAsync(), "one row has an empty JSON value");
                        }
                    }

                    ProjectProfile? read = await testDb.Driver.ProjectProfiles.ReadAsync(profile.Id);
                    AssertNotNull(read);
                    AssertEqual(0, read!.Skills.Count, "empty JSON keeps the empty-list default");
                }
            }));

            cases.Add(CaseAsync("workflow_profile_invalid_json_fails", "Invalid workflow profile JSON fails", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    WorkflowProfile profile = new WorkflowProfile { Name = UniqueName("stored-json-workflow") };
                    await testDb.Driver.WorkflowProfiles.CreateAsync(profile);
                    await SetInvalidJsonAsync(testDb, "workflow_profiles", "language_hints_json", profile.Id);
                    await AssertReadFailsAsync(() => testDb.Driver.WorkflowProfiles.ReadAsync(profile.Id), "language_hints_json", profile.Id);
                    await AssertStoredJsonAsync(testDb, "workflow_profiles", "language_hints_json", profile.Id);
                }
            }));

            cases.Add(CaseAsync("deployment_invalid_json_fails", "Invalid deployment JSON fails", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DeploymentEnvironment environment = new DeploymentEnvironment { Name = UniqueName("stored-json-environment") };
                    await testDb.Driver.Environments.CreateAsync(environment);
                    Deployment deployment = new Deployment { EnvironmentId = environment.Id, Title = UniqueName("stored-json-deployment") };
                    await testDb.Driver.Deployments.CreateAsync(deployment);
                    await SetInvalidJsonAsync(testDb, "deployments", "check_run_ids_json", deployment.Id);
                    await AssertReadFailsAsync(() => testDb.Driver.Deployments.ReadAsync(deployment.Id), "check_run_ids_json", deployment.Id);
                    await AssertStoredJsonAsync(testDb, "deployments", "check_run_ids_json", deployment.Id);
                }
            }));

            cases.Add(CaseAsync("release_invalid_json_fails", "Invalid release JSON fails", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    Release release = new Release { Title = UniqueName("stored-json-release") };
                    await testDb.Driver.Releases.CreateAsync(release);
                    await SetInvalidJsonAsync(testDb, "releases", "voyage_ids_json", release.Id);
                    await AssertReadFailsAsync(() => testDb.Driver.Releases.ReadAsync(release.Id), "voyage_ids_json", release.Id);
                    await AssertStoredJsonAsync(testDb, "releases", "voyage_ids_json", release.Id);
                }
            }));

            cases.Add(CaseAsync("deployment_environment_invalid_json_fails", "Invalid deployment environment JSON fails", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    DeploymentEnvironment environment = new DeploymentEnvironment { Name = UniqueName("stored-json-environment-read"), Kind = EnvironmentKindEnum.Development };
                    await testDb.Driver.Environments.CreateAsync(environment);
                    await SetInvalidJsonAsync(testDb, "environments", "verification_definitions_json", environment.Id);
                    await AssertReadFailsAsync(() => testDb.Driver.Environments.ReadAsync(environment.Id), "verification_definitions_json", environment.Id);
                    await AssertStoredJsonAsync(testDb, "environments", "verification_definitions_json", environment.Id);
                }
            }));

            cases.Add(CaseAsync("vessel_invalid_path_json_fails", "Invalid vessel path JSON fails", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    string name = UniqueName("stored-json-vessel");
                    Vessel vessel = new Vessel { Name = name, RepoUrl = "https://example.invalid/" + name };
                    await testDb.Driver.Vessels.CreateAsync(vessel);
                    await SetInvalidJsonAsync(testDb, "vessels", "protected_path_patterns_json", vessel.Id);
                    await AssertReadFailsAsync(() => testDb.Driver.Vessels.ReadAsync(vessel.Id), "protected_path_patterns_json", vessel.Id);
                    await AssertStoredJsonAsync(testDb, "vessels", "protected_path_patterns_json", vessel.Id);
                }
            }));

            cases.Add(CaseAsync("conversation_invalid_playbooks_json_fails", "Invalid selected playbooks JSON on a conversation fails", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    Conversation conversation = new Conversation { TenantId = Armada.Core.Constants.DefaultTenantId, UserId = "usr_stored_json", Title = UniqueName("stored-json-conversation") };
                    conversation.SelectedPlaybooks.Add(new SelectedPlaybook { PlaybookId = "pbk_stored" });
                    await testDb.Driver.Conversations.CreateAsync(conversation);
                    AssertEqual("pbk_stored", (await testDb.Driver.Conversations.ReadByIdAsync(conversation.Id))!.SelectedPlaybooks[0].PlaybookId, "round trip");
                    await SetInvalidJsonAsync(testDb, "conversations", "selected_playbooks_json", conversation.Id);
                    await AssertReadFailsAsync(() => testDb.Driver.Conversations.ReadByIdAsync(conversation.Id), "selected_playbooks_json", conversation.Id);
                    await AssertStoredJsonAsync(testDb, "conversations", "selected_playbooks_json", conversation.Id);
                }
            }));

            foreach (string column in _VesselFlagColumns)
            {
                cases.Add(CaseAsync("vessel_unreadable_" + column + "_fails", "A vessel whose " + column + " cannot be converted fails to load", TestTags.Negative, () =>
                    WithVesselAsync((testDb, vessel) => AssertUnreadableFlagFailsAsync(testDb, "vessels", column, vessel.Id, () => testDb.Driver.Vessels.ReadAsync(vessel.Id)))));
                cases.Add(CaseAsync("vessel_null_" + column + "_is_refused", "The schema refuses NULL in " + column, TestTags.Negative, () =>
                    WithVesselAsync((testDb, vessel) => AssertWriteRefusedAsync(testDb, "vessels", column, "NULL", column, vessel.Id))));
            }

            foreach (string column in _VesselPatternColumns)
            {
                cases.Add(CaseAsync("vessel_invalid_" + column + "_fails", "A vessel whose " + column + " is not valid JSON fails to load", TestTags.Negative, () =>
                    WithVesselAsync(async (testDb, vessel) =>
                    {
                        await SetInvalidJsonAsync(testDb, "vessels", column, vessel.Id);
                        await AssertReadFailsAsync(() => testDb.Driver.Vessels.ReadAsync(vessel.Id), column, vessel.Id);
                        await AssertStoredJsonAsync(testDb, "vessels", column, vessel.Id);
                    })));
            }

            List<string> vesselColumns = new List<string>(_VesselFlagColumns);
            vesselColumns.AddRange(_VesselPatternColumns);
            foreach (string column in vesselColumns)
            {
                cases.Add(CaseAsync("vessel_missing_" + column + "_fails", "A vessel row without " + column + " fails to load", TestTags.Negative, () =>
                    WithVesselAsync((testDb, vessel) => WithColumnAsideAsync(testDb, "vessels", column, null, () =>
                        AssertReadFailsAsync(() => testDb.Driver.Vessels.ReadAsync(vessel.Id), column, vessel.Id)))));
            }

            cases.Add(CaseAsync("vessel_safety_settings_load_unchanged", "Readable vessel safety settings load unchanged", TestTags.Positive, () =>
                WithVesselAsync(async (testDb, vessel) =>
                {
                    Vessel off = (await testDb.Driver.Vessels.ReadAsync(vessel.Id))!;
                    AssertFalse(off.SecretScanEnabled || off.RequirePassingChecksToLand || off.RequirePullRequestForProtectedBranches || off.RequireMergeQueueForReleaseBranches, "a new vessel keeps every flag off");
                    AssertEqual(0, off.ProtectedBranchPatterns.Count + off.ProtectedPathPatterns.Count + off.PrivateIdentifierDenylist.Count, "a new vessel has no patterns");

                    // One flag at a time, so that a column read into another property is seen.
                    foreach (string column in _VesselFlagColumns)
                    {
                        off.SecretScanEnabled = column == "secret_scan_enabled";
                        off.RequirePassingChecksToLand = column == "require_passing_checks_to_land";
                        off.RequirePullRequestForProtectedBranches = column == "require_pull_request_for_protected_branches";
                        off.RequireMergeQueueForReleaseBranches = column == "require_merge_queue_for_release_branches";
                        await testDb.Driver.Vessels.UpdateAsync(off);
                        Vessel one = (await testDb.Driver.Vessels.ReadAsync(vessel.Id))!;
                        AssertEqual(off.SecretScanEnabled, one.SecretScanEnabled, "secret scan with " + column);
                        AssertEqual(off.RequirePassingChecksToLand, one.RequirePassingChecksToLand, "passing checks with " + column);
                        AssertEqual(off.RequirePullRequestForProtectedBranches, one.RequirePullRequestForProtectedBranches, "pull request with " + column);
                        AssertEqual(off.RequireMergeQueueForReleaseBranches, one.RequireMergeQueueForReleaseBranches, "merge queue with " + column);
                    }

                    off.ProtectedBranchPatterns = new List<string> { "main", "release/*" };
                    off.ProtectedPathPatterns = new List<string> { ".github/**" };
                    off.PrivateIdentifierDenylist = new List<string> { "example.invalid" };
                    await testDb.Driver.Vessels.UpdateAsync(off);
                    Vessel read = (await testDb.Driver.Vessels.ReadAsync(vessel.Id))!;
                    AssertEqual("main,release/*", String.Join(",", read.ProtectedBranchPatterns), "protected branches");
                    AssertEqual(".github/**", String.Join(",", read.ProtectedPathPatterns), "protected paths");
                    AssertEqual("example.invalid", String.Join(",", read.PrivateIdentifierDenylist), "private identifiers");
                })));

            cases.Add(CaseAsync("vessel_null_or_empty_patterns_keep_default", "NULL and empty vessel patterns keep the empty list", TestTags.Positive, () =>
                WithVesselAsync(async (testDb, vessel) =>
                {
                    foreach (string stored in new string[] { "NULL", "''", "'null'" })
                    {
                        foreach (string column in _VesselPatternColumns)
                            AssertEqual(1, await ExecuteAsync(testDb, "UPDATE vessels SET " + column + " = " + stored + " WHERE id = '" + vessel.Id + "'"), "one row was changed");
                        Vessel read = (await testDb.Driver.Vessels.ReadAsync(vessel.Id))!;
                        AssertEqual(0, read.ProtectedBranchPatterns.Count, "protected branches for " + stored);
                        AssertEqual(0, read.ProtectedPathPatterns.Count, "protected paths for " + stored);
                        AssertEqual(0, read.PrivateIdentifierDenylist.Count, "private identifiers for " + stored);
                    }
                })));

            cases.Add(CaseAsync("mission_unreadable_requires_review_fails", "A mission whose requires_review cannot be converted fails to load", TestTags.Negative, () =>
                WithMissionAsync((testDb, mission) => AssertUnreadableFlagFailsAsync(testDb, "missions", "requires_review", mission.Id, () => testDb.Driver.Missions.ReadAsync(mission.Id)))));

            cases.Add(CaseAsync("mission_missing_requires_review_fails", "A mission row without requires_review fails to load", TestTags.Negative, () =>
                WithMissionAsync((testDb, mission) => WithColumnAsideAsync(testDb, "missions", "requires_review", null, () =>
                    AssertReadFailsAsync(() => testDb.Driver.Missions.ReadAsync(mission.Id), "requires_review", mission.Id)))));

            cases.Add(CaseAsync("mission_null_requires_review_is_refused", "The schema refuses NULL in requires_review", TestTags.Negative, () =>
                WithMissionAsync((testDb, mission) => AssertWriteRefusedAsync(testDb, "missions", "requires_review", "NULL", "requires_review", mission.Id))));

            cases.Add(CaseAsync("mission_requires_review_loads_unchanged", "Readable requires_review loads unchanged", TestTags.Positive, () =>
                WithMissionAsync(async (testDb, mission) =>
                {
                    foreach (bool value in new bool[] { true, false })
                    {
                        mission.RequiresReview = value;
                        await testDb.Driver.Missions.UpdateAsync(mission);
                        AssertEqual(value, (await testDb.Driver.Missions.ReadAsync(mission.Id))!.RequiresReview, "requires_review round trip");
                    }
                })));

            foreach (string column in _VesselPatternColumns)
            {
                cases.Add(CaseAsync("vessel_wrong_shape_" + column + "_fails", "A vessel whose " + column + " is JSON but not a list of text fails to load", TestTags.Negative, () =>
                    WithVesselAsync(async (testDb, vessel) =>
                    {
                        // Valid JSON of another shape, a list of numbers, and a list cut off in the middle.
                        foreach (string stored in new string[] { "{}", "true", "\"main\"", "[1]", "[\"" + _StoredSecretName + "\"" })
                        {
                            await SetStoredTextAsync(testDb, "vessels", column, stored, vessel.Id);
                            InvalidOperationException failure = await ReadFailureAsync(() => testDb.Driver.Vessels.ReadAsync(vessel.Id), column, vessel.Id);
                            AssertEqual("Invalid JSON in " + column + " for vessel " + vessel.Id + ".", failure.Message, "the existing error for " + stored);
                            AssertTrue(failure.InnerException is JsonException, "the cause is the JSON error for " + stored);
                            AssertFalse(failure.ToString().Contains(_StoredSecretName, StringComparison.Ordinal), "the error does not repeat the stored pattern");
                        }
                    })));
            }

            List<string> safetyColumns = new List<string>(vesselColumns);
            safetyColumns.Add("requires_review");
            foreach (string column in safetyColumns)
            {
                bool flag = !column.EndsWith("_json", StringComparison.Ordinal);
                bool onMission = column == "requires_review";

                // Dispatch and landing load rows through the lists too, not only through the read by id.
                cases.Add(CaseAsync("every_read_fails_for_unreadable_" + column, "Every way to load a row fails when its " + column + " cannot be read, and works again once it is repaired", TestTags.Negative, () =>
                    WithOwnedMissionAsync((testDb, vessel, mission) =>
                    {
                        string table = onMission ? "missions" : "vessels";
                        string id = onMission ? mission.Id : vessel.Id;
                        return AssertEveryReadFailsAsync(testDb, table, column, flag, id, onMission ? MissionReads(testDb, mission) : VesselReads(testDb, vessel));
                    })));
            }

            foreach (string column in safetyColumns)
            {
                if (column.EndsWith("_json", StringComparison.Ordinal)) continue;
                bool onMission = column == "requires_review";
                cases.Add(CaseAsync("sqlite_odd_values_in_" + column + "_fail", "SQLite values in " + column + " that are neither 0 nor 1 fail to load", TestTags.Negative, () =>
                    WithOwnedMissionAsync(async (testDb, vessel, mission) =>
                    {
                        string table = onMission ? "missions" : "vessels";
                        string id = onMission ? mission.Id : vessel.Id;
                        foreach (string stored in new string[] { "''", "'true'", "'yes'", "-1", "256", "9223372036854775807", "1e300", "X'01'" })
                        {
                            AssertEqual(1, await ExecuteAsync(testDb, "UPDATE " + table + " SET " + column + " = " + stored + " WHERE id = '" + id + "'"), "one row holds " + stored);
                            InvalidOperationException failure = onMission
                                ? await ReadFailureAsync(() => testDb.Driver.Missions.ReadAsync(id), column, id)
                                : await ReadFailureAsync(() => testDb.Driver.Vessels.ReadAsync(id), column, id);
                            AssertEqual("Cannot read " + column + " for " + (onMission ? "mission " : "vessel ") + id + ".", failure.Message, "the error for " + stored);
                        }
                    }),
                    skip: TestDatabaseConfig.Type != DatabaseTypeEnum.Sqlite,
                    skipReason: "A PostgreSQL BOOLEAN column holds only true and false."));
            }

            cases.Add(CaseAsync("other_vessel_column_still_keeps_default", "A vessel column that protects nothing keeps its default when it cannot be read", TestTags.Positive, () =>
                WithVesselAsync(async (testDb, vessel) =>
                {
                    vessel.SecretScanEnabled = true;
                    await testDb.Driver.Vessels.UpdateAsync(vessel);
                    await WithColumnAsideAsync(testDb, "vessels", "auto_land_max_files", null, async () =>
                    {
                        Vessel read = (await testDb.Driver.Vessels.ReadAsync(vessel.Id))!;
                        AssertEqual(new Vessel().AutoLandMaxFiles, read.AutoLandMaxFiles, "the default of the other column");
                        AssertTrue(read.SecretScanEnabled, "the protection is still read");
                    });
                })));

            return new TestSuiteDescriptor(SuiteId, "Stored JSON persistence", cases);
        }

        #endregion

        #region Private-Methods

        private static string UniqueName(string label)
        {
            return label + "-" + Guid.NewGuid().ToString("N");
        }

        private static async Task WithVesselAsync(Func<TestDatabase, Vessel, Task> body)
        {
            using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
            {
                string name = UniqueName("stored-safety-vessel");
                Vessel vessel = new Vessel { Name = name, RepoUrl = "https://example.invalid/" + name };
                await testDb.Driver.Vessels.CreateAsync(vessel);
                await body(testDb, vessel);
            }
        }

        private static async Task WithMissionAsync(Func<TestDatabase, Mission, Task> body)
        {
            using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
            {
                Mission mission = new Mission { Title = UniqueName("stored-safety-mission") };
                await testDb.Driver.Missions.CreateAsync(mission);
                await body(testDb, mission);
            }
        }

        private static Task WithOwnedMissionAsync(Func<TestDatabase, Vessel, Mission, Task> body)
        {
            return WithVesselAsync(async (testDb, vessel) =>
            {
                vessel.TenantId = Armada.Core.Constants.DefaultTenantId;
                vessel.UserId = Armada.Core.Constants.DefaultUserId;
                await testDb.Driver.Vessels.UpdateAsync(vessel);
                Mission mission = new Mission { Title = UniqueName("stored-safety-mission"), VesselId = vessel.Id, TenantId = vessel.TenantId, UserId = vessel.UserId };
                await testDb.Driver.Missions.CreateAsync(mission);
                await body(testDb, vessel, mission);
            });
        }

        /// <summary>
        /// The ways to load a vessel. Each answers whether the vessel was among the rows.
        /// </summary>
        private static Dictionary<string, Func<Task<bool>>> VesselReads(TestDatabase testDb, Vessel vessel)
        {
            string tenant = vessel.TenantId!;
            string user = vessel.UserId!;
            return new Dictionary<string, Func<Task<bool>>>
            {
                ["by id"] = async () => await testDb.Driver.Vessels.ReadAsync(vessel.Id) != null,
                ["by tenant and id"] = async () => await testDb.Driver.Vessels.ReadAsync(tenant, vessel.Id) != null,
                ["by tenant, user and id"] = async () => await testDb.Driver.Vessels.ReadAsync(tenant, user, vessel.Id) != null,
                ["by name"] = async () => await testDb.Driver.Vessels.ReadByNameAsync(vessel.Name) != null,
                ["list"] = async () => (await testDb.Driver.Vessels.EnumerateAsync()).Exists(v => v.Id == vessel.Id),
                ["tenant list"] = async () => (await testDb.Driver.Vessels.EnumerateAsync(tenant)).Exists(v => v.Id == vessel.Id),
                ["page"] = async () => (await testDb.Driver.Vessels.EnumerateAsync(new EnumerationQuery())).Objects.Exists(v => v.Id == vessel.Id)
            };
        }

        /// <summary>
        /// The ways to load a mission. Each answers whether the mission was among the rows.
        /// </summary>
        private static Dictionary<string, Func<Task<bool>>> MissionReads(TestDatabase testDb, Mission mission)
        {
            string tenant = mission.TenantId!;
            return new Dictionary<string, Func<Task<bool>>>
            {
                ["by id"] = async () => await testDb.Driver.Missions.ReadAsync(mission.Id) != null,
                ["by tenant and id"] = async () => await testDb.Driver.Missions.ReadAsync(tenant, mission.Id) != null,
                ["list"] = async () => (await testDb.Driver.Missions.EnumerateAsync()).Exists(m => m.Id == mission.Id),
                ["by vessel"] = async () => (await testDb.Driver.Missions.EnumerateByVesselAsync(mission.VesselId!)).Exists(m => m.Id == mission.Id),
                ["by status"] = async () => (await testDb.Driver.Missions.EnumerateByStatusAsync(mission.Status)).Exists(m => m.Id == mission.Id),
                ["page"] = async () => (await testDb.Driver.Missions.EnumerateAsync(new EnumerationQuery())).Objects.Exists(m => m.Id == mission.Id)
            };
        }

        private static async Task AssertEveryReadFailsAsync(TestDatabase testDb, string table, string column, bool flag, string id, Dictionary<string, Func<Task<bool>>> reads)
        {
            // Each way finds the row while it is readable, so a later failure is about the column.
            foreach (KeyValuePair<string, Func<Task<bool>>> read in reads)
                AssertTrue(await read.Value(), read.Key + " finds the readable row");

            Func<Task> allFail = async () =>
            {
                foreach (KeyValuePair<string, Func<Task<bool>>> read in reads)
                {
                    bool? found = null;
                    try { found = await read.Value(); }
                    catch (InvalidOperationException exception)
                    {
                        AssertContains(column, exception.Message, read.Key + " names the column");
                        AssertContains(id, exception.Message, read.Key + " names the row id");
                        AssertNotNull(exception.InnerException, read.Key + " keeps the cause");
                    }

                    AssertTrue(found == null, read.Key + " must fail for an unreadable " + column);
                }
            };

            if (!flag)
            {
                await SetInvalidJsonAsync(testDb, table, column, id);
                await allFail();
                await SetStoredTextAsync(testDb, table, column, "[]", id);
            }
            else if (TestDatabaseConfig.Type == DatabaseTypeEnum.Postgresql)
            {
                // Only the row under test holds the bad value; the other rows say false.
                await WithColumnAsideAsync(testDb, table, column, "TEXT DEFAULT 'false'", async () =>
                {
                    AssertEqual(1, await ExecuteAsync(testDb, "UPDATE " + table + " SET " + column + " = '" + _UnreadableFlag + "' WHERE id = '" + id + "'"), "one row was corrupted for the test");
                    await allFail();
                });
            }
            else
            {
                AssertEqual(1, await ExecuteAsync(testDb, "UPDATE " + table + " SET " + column + " = '" + _UnreadableFlag + "' WHERE id = '" + id + "'"), "one row was corrupted for the test");
                await allFail();
                AssertEqual(1, await ExecuteAsync(testDb, "UPDATE " + table + " SET " + column + " = 0 WHERE id = '" + id + "'"), "the row was repaired");
            }

            foreach (KeyValuePair<string, Func<Task<bool>>> read in reads)
                AssertTrue(await read.Value(), read.Key + " finds the repaired row");
        }

        /// <summary>
        /// SQLite stores text in an INTEGER column. A PostgreSQL BOOLEAN column refuses it, so there the case proves the
        /// refusal and then reads the value from a TEXT column of the same name.
        /// </summary>
        private static async Task AssertUnreadableFlagFailsAsync<T>(TestDatabase testDb, string table, string column, string id, Func<Task<T?>> read)
        {
            if (TestDatabaseConfig.Type == DatabaseTypeEnum.Postgresql)
            {
                await AssertWriteRefusedAsync(testDb, table, column, "'" + _UnreadableFlag + "'", _UnreadableFlag, id);
                await WithColumnAsideAsync(testDb, table, column, "TEXT DEFAULT '" + _UnreadableFlag + "'", () => AssertReadFailsAsync(read, column, id));
                return;
            }

            // 2 is an integer but neither on nor off.
            foreach (string stored in new string[] { "'" + _UnreadableFlag + "'", "2" })
            {
                AssertEqual(1, await ExecuteAsync(testDb, "UPDATE " + table + " SET " + column + " = " + stored + " WHERE id = '" + id + "'"), "one row was corrupted for the test");
                await AssertReadFailsAsync(read, column, id);
            }
        }

        private static async Task AssertWriteRefusedAsync(TestDatabase testDb, string table, string column, string value, string expected, string id)
        {
            try
            {
                await ExecuteAsync(testDb, "UPDATE " + table + " SET " + column + " = " + value + " WHERE id = '" + id + "'");
            }
            catch (DbException exception)
            {
                AssertContains(expected, exception.Message, "the write is refused because of this value");
                return;
            }

            throw new InvalidOperationException("Expected the schema to refuse " + value + " in " + column + ".");
        }

        /// <summary>
        /// Run the body while the column is renamed, with an optional replacement of the same name. The column is always put
        /// back, because every PostgreSQL case shares one database.
        /// </summary>
        private static async Task WithColumnAsideAsync(TestDatabase testDb, string table, string column, string? replacement, Func<Task> body)
        {
            string aside = column + "_aside";
            await ExecuteAsync(testDb, "ALTER TABLE " + table + " RENAME COLUMN " + column + " TO " + aside);
            try
            {
                if (replacement != null) await ExecuteAsync(testDb, "ALTER TABLE " + table + " ADD COLUMN " + column + " " + replacement);
                await body();
            }
            finally
            {
                if (replacement != null) await ExecuteAsync(testDb, "ALTER TABLE " + table + " DROP COLUMN IF EXISTS " + column);
                await ExecuteAsync(testDb, "ALTER TABLE " + table + " RENAME COLUMN " + aside + " TO " + column);
            }
        }

        private static async Task<int> ExecuteAsync(TestDatabase testDb, string sql)
        {
            using (DbConnection connection = CreateConnection(testDb))
            {
                await connection.OpenAsync();
                using (DbCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    return await command.ExecuteNonQueryAsync();
                }
            }
        }

        private static Task SetInvalidJsonAsync(TestDatabase testDb, string table, string column, string id)
        {
            return SetStoredTextAsync(testDb, table, column, "{invalid", id);
        }

        private static async Task SetStoredTextAsync(TestDatabase testDb, string table, string column, string stored, string id)
        {
            using (DbConnection connection = CreateConnection(testDb))
            {
                await connection.OpenAsync();
                using (DbCommand command = connection.CreateCommand())
                {
                    command.CommandText = "UPDATE " + table + " SET " + column + " = @value WHERE id = @id";
                    AddParameter(command, "@value", stored);
                    AddParameter(command, "@id", id);
                    AssertEqual(1, await command.ExecuteNonQueryAsync(), "one row was changed for the test");
                }
            }
        }

        private static async Task AssertStoredJsonAsync(TestDatabase testDb, string table, string column, string id)
        {
            using (DbConnection connection = CreateConnection(testDb))
            {
                await connection.OpenAsync();
                using (DbCommand command = connection.CreateCommand())
                {
                    command.CommandText = "SELECT " + column + " FROM " + table + " WHERE id = @id";
                    AddParameter(command, "@id", id);
                    object? stored = await command.ExecuteScalarAsync();
                    AssertEqual("{invalid", stored as string, "invalid stored text is unchanged");
                }
            }
        }

        private static DbConnection CreateConnection(TestDatabase testDb)
        {
            switch (TestDatabaseConfig.Type)
            {
                case DatabaseTypeEnum.Sqlite:
                    return new SqliteConnection(testDb.ConnectionString);
                case DatabaseTypeEnum.Postgresql:
                    return new NpgsqlConnection(testDb.ConnectionString);
                default:
                    throw new NotSupportedException("The configured database provider is not supported by this suite.");
            }
        }

        private static void AddParameter(DbCommand command, string name, string value)
        {
            DbParameter parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }

        private static async Task AssertReadFailsAsync<T>(Func<Task<T?>> read, string column, string id)
        {
            await ReadFailureAsync(read, column, id);
        }

        private static async Task<InvalidOperationException> ReadFailureAsync<T>(Func<Task<T?>> read, string column, string id)
        {
            try
            {
                await read();
            }
            catch (InvalidOperationException exception)
            {
                AssertContains(column, exception.Message, "exception names the column");
                AssertContains(id, exception.Message, "exception names the row id");
                AssertNotNull(exception.InnerException, "exception keeps its cause");
                return exception;
            }

            throw new InvalidOperationException("Expected the read to fail for " + column + " on " + id + ".");
        }

        private static TestCaseDescriptor CaseAsync(
            string caseId,
            string displayName,
            string tag,
            Func<Task> body,
            bool skip = false,
            string? skipReason = null)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag },
                skip: skip,
                skipReason: skipReason);
        }

        #endregion
    }
}
