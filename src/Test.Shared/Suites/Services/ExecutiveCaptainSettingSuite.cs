namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Localization;
    using Armada.Core.Settings;
    using Armada.Server.Ask;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The server setting for the captains of conversations and disputes: what it changes in the candidates of a turn, what
    /// goes before it, which entries may be saved, and how a settings file that holds a wrong value is read.
    /// </summary>
    public sealed class ExecutiveCaptainSettingSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.ExecutiveCaptainSetting";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("empty_setting_changes_nothing", "Without a list every usable captain is a candidate, the least busy first and then the longest unchanged, whatever the exhaustion says", () =>
            {
                ArmadaSettings settings = new ArmadaSettings();
                AssertEqual(0, settings.Executives.CaptainPriorities.Count, "the default list");
                AssertEqual(EmployeePriorityExhaustionEnum.Wait, settings.Executives.PriorityExhaustion, "the default exhaustion");
                foreach (EmployeePriorityExhaustionEnum exhaustion in Enum.GetValues<EmployeePriorityExhaustionEnum>())
                {
                    settings.Executives.PriorityExhaustion = exhaustion;
                    AssertEqual("selfhosted,claude,codex", Names(null, TurnKindEnum.Message, settings), "order with " + exhaustion);
                    AssertFalse(ExecutiveCaptainRouter.IsLimitedByServerSetting(null, settings), "no limit");
                }
            }));

            cases.Add(Case("setting_keeps_its_order", "The listed captains are tried in the order of the list, and with Wait nobody else is", () =>
            {
                ArmadaSettings settings = Listed(AgentRuntimeEnum.Codex, AgentRuntimeEnum.ClaudeCode);
                AssertEqual("codex,claude", Names(null, TurnKindEnum.Message, settings), "codex first although it is the busiest");
                AssertEqual("codex,claude", Names(Executive(), TurnKindEnum.Message, settings), "the same for an executive without routing");
                settings.Executives.CaptainPriorities.Reverse();
                AssertEqual("claude,codex", Names(null, TurnKindEnum.Message, settings), "and the other way round");
                settings.Executives.CaptainPriorities = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { CaptainId = "cpt_deleted" } };
                AssertEqual("", Names(null, TurnKindEnum.Message, settings), "a deleted captain matches nobody, and nobody takes its place");
            }));

            cases.Add(Case("use_eligible_captain_falls_back", "With UseEligibleCaptain the others follow after the listed ones", () =>
            {
                ArmadaSettings settings = Listed(AgentRuntimeEnum.Codex);
                settings.Executives.PriorityExhaustion = EmployeePriorityExhaustionEnum.UseEligibleCaptain;
                AssertEqual("codex,selfhosted,claude", Names(null, TurnKindEnum.Message, settings));
                AssertFalse(ExecutiveCaptainRouter.IsLimitedByServerSetting(null, settings), "the setting orders and does not limit");
            }));

            cases.Add(Case("employee_routing_wins", "An employee with captain priorities or a default captain keeps its own routing", () =>
            {
                ArmadaSettings settings = Listed(AgentRuntimeEnum.Codex);
                Employee own = Executive();
                own.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Mux });
                AssertEqual("selfhosted", Names(own, TurnKindEnum.Message, settings), "its priorities");
                Employee preferred = Executive();
                preferred.DefaultCaptainId = "cpt_claude";
                AssertEqual("claude,selfhosted,codex", Names(preferred, TurnKindEnum.Message, settings), "its default captain, then any, as without the setting");
                AssertFalse(ExecutiveCaptainRouter.FollowsServerSetting(own, settings) || ExecutiveCaptainRouter.FollowsServerSetting(preferred, settings), "neither follows the setting");
            }));

            cases.Add(Case("consult_stays_read_only", "A consult gets only a listed captain whose runtime can be held to reading, with either exhaustion", () =>
            {
                ArmadaSettings settings = Listed(AgentRuntimeEnum.Mux, AgentRuntimeEnum.Codex);
                AssertEqual("codex", Names(null, TurnKindEnum.Consult, settings), "Mux is listed and left out");
                settings.Executives.PriorityExhaustion = EmployeePriorityExhaustionEnum.UseEligibleCaptain;
                AssertEqual("codex,claude", Names(null, TurnKindEnum.Consult, settings), "and it does not come back as a fallback");
                settings = Listed(AgentRuntimeEnum.Antigravity);
                AssertEqual("", Names(null, TurnKindEnum.Message, settings), "a runtime that cannot hold a tool call is never used, listed or not");
            }));

            cases.Add(Case("invalid_entry_matches_nobody", "An entry that is not valid is passed over, and never lets every captain through", () =>
            {
                ArmadaSettings settings = Listed(AgentRuntimeEnum.Codex);
                settings.Executives.CaptainPriorities.Insert(0, new EmployeeCaptainPriority());
                settings.Executives.CaptainPriorities.Insert(0, null!);
                settings.Executives.CaptainPriorities.Insert(0, new EmployeeCaptainPriority { Runtime = (AgentRuntimeEnum)999 });
                AssertEqual("codex", Names(null, TurnKindEnum.Message, settings));
                settings.Executives.CaptainPriorities.RemoveAt(3);
                AssertEqual("", Names(null, TurnKindEnum.Message, settings), "only invalid entries: the limit stays");
            }));

            cases.Add(Case("reader_counts_the_same_captains", "The captains an executive may use are counted with the setting, and without it for one with its own routing", () =>
            {
                ArmadaSettings settings = Listed(AgentRuntimeEnum.Codex);
                AssertEqual(1, ExecutiveCaptainReader.Read(Executive(), Fleet(), settings).SupportApproval, "the listed one");
                AssertEqual(1, ExecutiveCaptainReader.Read(Executive(), Fleet(), settings).Allowed, "of the listed one");
                Employee own = Executive();
                own.DefaultCaptainId = "cpt_claude";
                AssertEqual(3, ExecutiveCaptainReader.Read(own, Fleet(), settings).SupportApproval, "the setting does not apply");
                settings.Executives.PriorityExhaustion = EmployeePriorityExhaustionEnum.UseEligibleCaptain;
                AssertEqual(3, ExecutiveCaptainReader.Read(Executive(), Fleet(), settings).SupportApproval, "the others may answer too");
                AssertEqual(3, ExecutiveCaptainReader.Read(Executive(), Fleet(), new ArmadaSettings()).SupportApproval, "no setting");
            }));

            cases.Add(CaseAsync("named_captain_wins", "The captain a turn names is its only candidate, listed or not", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Captain named = await db.Driver.Captains.CreateAsync(new Captain("named", AgentRuntimeEnum.Mux) { TenantId = Constants.DefaultTenantId }, token).ConfigureAwait(false);
                ArmadaSettings settings = Listed(AgentRuntimeEnum.Codex);
                Turn turn = new Turn { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, CaptainId = named.Id };
                AssertEqual(named.Id, (await ExecutiveCaptainRouter.ReadCandidatesAsync(db.Driver, settings, turn, token).ConfigureAwait(false)).Single().Id);
            }));

            cases.Add(CaseAsync("readiness_and_consults_agree", "The readiness of an employee and the refusal of a consult follow the setting, and the refusal and the inbox name it", async token =>
            {
                using ContactFixture f = await ContactFixture.CreateAsync(false).ConfigureAwait(false);
                await f.CaptainAsync("free-claude", AgentRuntimeEnum.ClaudeCode).ConfigureAwait(false);
                TurnReadinessReader reader = new TurnReadinessReader(f.Db, f.Settings, () => new DatabaseRuntimeLoginRoutingFacts(f.Db));
                ConsultTurns consults = new ConsultTurns(f.Db, f.Runner, new StubTurnDispatcher(f.Db), null, null, f.Lineages, f.Settings, f.Logging);
                AuthContext admin = AuthContext.Authenticated(f.Peer.TenantId!, f.Peer.OwnerUserId ?? Constants.DefaultUserId, false, true, "Test");
                Consult consult = new Consult { TenantId = f.Peer.TenantId, AskerUserId = admin.UserId, EmployeeId = f.Peer.Id };
                AssertEqual(TurnReadinessEnum.Ready, (await reader.ReadAsync(admin, f.Peer, null, token).ConfigureAwait(false)).State, "without the setting");
                AssertNull(await consults.FindRefusalAsync(consult, token).ConfigureAwait(false), "and a consult may run");

                f.Settings.Executives.CaptainPriorities = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Codex } };
                AssertEqual(TurnReadinessEnum.NoCaptain, (await reader.ReadAsync(admin, f.Peer, null, token).ConfigureAwait(false)).State, "the free captain is not listed");
                AssertContains(ExecutiveCaptainRouter.ServerSettingName, (await consults.FindRefusalAsync(consult, token).ConfigureAwait(false))!, "the refusal names the setting");

                await f.Db.Turns.CreateAsync(new Turn { TenantId = f.Peer.TenantId!, UserId = "usr_waits", EmployeeId = f.Peer.Id, WaitReason = MissionAssignmentBlockerReasonEnum.NoEligibleCaptain, WaitDetail = "x", CreatedUtc = DateTime.UtcNow.AddMinutes(-30) }, token).ConfigureAwait(false);
                AssertEqual(ServerMessages.InboxTurnWaitingServerCaptains, (await WaitingTurnInbox.ReadAsync(f.Db, admin, f.Settings, token).ConfigureAwait(false)).Single().Detail, "and so does the item of the administrator");
                f.Settings.Executives.CaptainPriorities.Clear();
                AssertEqual(ServerMessages.InboxTurnWaitingNoCaptain, (await WaitingTurnInbox.ReadAsync(f.Db, admin, f.Settings, token).ConfigureAwait(false)).Single().Detail, "not without the setting");
            }));

            cases.Add(CaseAsync("entries_are_checked_on_save", "Invalid entries and unknown captains and logins are refused, deleted ones already saved are not, and a hosted Admiral takes only runtimes and models", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Captain captain = await db.Driver.Captains.CreateAsync(new Captain("real", AgentRuntimeEnum.Codex) { TenantId = Constants.DefaultTenantId }, token).ConfigureAwait(false);
                RuntimeLogin login = await db.Driver.RuntimeLogins.CreateAsync(new RuntimeLogin { TenantId = Constants.DefaultTenantId, Name = "real-login" }, token).ConfigureAwait(false);
                List<EmployeeCaptainPriority> none = new List<EmployeeCaptainPriority>();
                async Task<string?> Check(EmployeeCaptainPriority entry, bool hosted = false, List<EmployeeCaptainPriority>? saved = null)
                {
                    return await ExecutiveCaptainSettingsValidator.ValidateAsync(db.Driver, new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Codex }, entry }, saved ?? none, hosted, token).ConfigureAwait(false);
                }

                AssertNull(await Check(new EmployeeCaptainPriority { CaptainId = captain.Id }).ConfigureAwait(false), "a captain that is there");
                AssertNull(await Check(new EmployeeCaptainPriority { LoginId = login.Id }).ConfigureAwait(false), "a login that is there");
                AssertContains("CaptainPriorities[1] requires at least one matching field", (await Check(new EmployeeCaptainPriority()).ConfigureAwait(false))!);
                AssertContains("captain cpt_gone, which does not exist", (await Check(new EmployeeCaptainPriority { CaptainId = "cpt_gone" }).ConfigureAwait(false))!);
                AssertContains("login rlg_gone, which does not exist", (await Check(new EmployeeCaptainPriority { LoginId = "rlg_gone" }).ConfigureAwait(false))!);
                AssertNull(await Check(new EmployeeCaptainPriority { CaptainId = "cpt_gone" }, false, new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { CaptainId = "cpt_gone" } }).ConfigureAwait(false), "deleted after it was saved");

                AssertNull(await Check(new EmployeeCaptainPriority { Model = "opus" }, true).ConfigureAwait(false), "hosted, a model");
                AssertContains("belong to one tenant", (await Check(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Codex, CaptainId = captain.Id }, true).ConfigureAwait(false))!);
                AssertContains("belong to one tenant", (await Check(new EmployeeCaptainPriority { LoginId = login.Id }, true).ConfigureAwait(false))!);
                AssertContains("must name a runtime or a model", (await Check(new EmployeeCaptainPriority { MinimumTier = CaptainTierEnum.Premium }, true).ConfigureAwait(false))!);
            }));

            cases.Add(CaseAsync("settings_file_with_wrong_values_loads", "A settings file without the fields, and one whose entries cannot be read, both load; what cannot be read matches nobody", async token =>
            {
                string directory = TestTemp.NewDirectory("executive_captains_file");
                string path = Path.Combine(directory, "settings.json");
                await File.WriteAllTextAsync(path, "{\"executives\":{\"historyTurns\":33}}", token).ConfigureAwait(false);
                ArmadaSettings old = await ArmadaSettings.LoadAsync(path).ConfigureAwait(false);
                AssertEqual("33 0 Wait", old.Executives.HistoryTurns + " " + old.Executives.CaptainPriorities.Count + " " + old.Executives.PriorityExhaustion, "a file of an earlier version");

                await File.WriteAllTextAsync(path, "{\"maxCaptains\":9,\"Executives\":{\"historyTurns\":33,\"captainPriorities\":[{\"runtime\":\"NoSuchRuntime\"},{\"runtime\":\"Codex\"},7],\"priorityExhaustion\":\"Whatever\"}}", token).ConfigureAwait(false);
                ArmadaSettings wrong = await ArmadaSettings.LoadAndUpgradeAsync(path).ConfigureAwait(false);
                AssertEqual("9 33 3 Wait", wrong.MaxCaptains + " " + wrong.Executives.HistoryTurns + " " + wrong.Executives.CaptainPriorities.Count + " " + wrong.Executives.PriorityExhaustion, "everything else is kept");
                AssertEqual("codex", Names(null, TurnKindEnum.Message, wrong), "the entry that can be read still works");

                await File.WriteAllTextAsync(path, "{\"executives\":{\"captainPriorities\":\"ClaudeCode\"}}", token).ConfigureAwait(false);
                AssertEqual("", Names(null, TurnKindEnum.Message, await ArmadaSettings.LoadAsync(path).ConfigureAwait(false)), "a list that is no list limits to nobody");
                await File.WriteAllTextAsync(path, "{\"executives\":{\"captainPriorities\":null,\"priorityExhaustion\":99}}", token).ConfigureAwait(false);
                ArmadaSettings numbers = await ArmadaSettings.LoadAsync(path).ConfigureAwait(false);
                AssertEqual("0 Wait", numbers.Executives.CaptainPriorities.Count + " " + numbers.Executives.PriorityExhaustion);
                await File.WriteAllTextAsync(path, "{\"maxCaptains\":\"many\"}", token).ConfigureAwait(false);
                await AssertThrowsAsync<System.Text.Json.JsonException>(() => ArmadaSettings.LoadAsync(path), "another wrong value is still reported").ConfigureAwait(false);
            }));

            cases.Add(Case("listed_captains_of_others_stay_out", "An entry that names a runtime never reaches a captain of another tenant, of another person, or one that is inactive, with either exhaustion", () =>
            {
                ArmadaSettings settings = Listed(AgentRuntimeEnum.Codex);
                List<Captain> captains = new List<Captain>
                {
                    new Captain("foreign", AgentRuntimeEnum.Codex) { Id = "cpt_foreign", TenantId = "ten_other" },
                    new Captain("private", AgentRuntimeEnum.Codex) { Id = "cpt_private", TenantId = Constants.DefaultTenantId, UserId = "usr_somebody_else" },
                    new Captain("inactive", AgentRuntimeEnum.Codex) { Id = "cpt_inactive", TenantId = Constants.DefaultTenantId, Active = false },
                    new Captain("unlisted", AgentRuntimeEnum.ClaudeCode) { Id = "cpt_unlisted", TenantId = Constants.DefaultTenantId }
                };
                Turn turn = new Turn { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId };
                AssertEqual(0, ExecutiveCaptainRouter.Candidates(Executive(), turn, captains, settings).Count, "none of the listed ones may answer, and the other one is not listed");
                settings.Executives.PriorityExhaustion = EmployeePriorityExhaustionEnum.UseEligibleCaptain;
                AssertEqual("unlisted", ExecutiveCaptainRouter.Candidates(Executive(), turn, captains, settings).Single().Name, "the fallback adds only a captain that may answer");
                captains.Add(new Captain("mine", AgentRuntimeEnum.Codex) { Id = "cpt_mine", TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId });
                AssertEqual("mine,unlisted", String.Join(",", ExecutiveCaptainRouter.Candidates(Executive(), turn, captains, settings).Select(c => c.Name)), "the captain of the person who asks is found by the same entry");
            }));

            cases.Add(CaseAsync("milestone_texts_follow_the_setting", "A milestone text is written by a listed captain only; with none idle the plain sentence is used, unless others may take over", async token =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                await h.Db.Driver.Captains.CreateAsync(new Captain("idle-claude", AgentRuntimeEnum.ClaudeCode) { TenantId = Constants.DefaultTenantId }, token).ConfigureAwait(false);
                Conversation conversation = await h.Threads.CreateConversationAsync(AskTestHarness.User("usr_milestone"), new ConversationCreateRequest()).ConfigureAwait(false);
                AssertNull(conversation.CaptainId, "the conversation names no captain");
                TrackedWorkSnapshot snapshot = new TrackedWorkSnapshot { EntityType = TrackedEntityTypeEnum.Job, EntityId = "job_1", Title = "Health", Status = "Running" };
                h.Runner.Reply = "Underway.";
                AssertEqual("Underway.", await h.Turns.NarrateAsync(conversation, "Started.", snapshot, token).ConfigureAwait(false), "without the setting the idle captain writes it");
                int calls = h.Runner.Calls.Count;
                AssertTrue(calls > 0, "the runner sees a call when there is one");

                h.Settings.Executives.CaptainPriorities = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Codex } };
                AssertNull(await h.Turns.NarrateAsync(conversation, "Started.", snapshot, token).ConfigureAwait(false), "the idle captain is not listed");
                AssertEqual(calls, h.Runner.Calls.Count, "and was not started");
                h.Settings.Executives.PriorityExhaustion = EmployeePriorityExhaustionEnum.UseEligibleCaptain;
                AssertEqual("Underway.", await h.Turns.NarrateAsync(conversation, "Started.", snapshot, token).ConfigureAwait(false), "now it may take over");
            }));

            cases.Add(CaseAsync("blank_and_misplaced_values_are_refused", "Blank, unknown and misplaced values of an entry are refused with the field that holds them", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                foreach ((EmployeeCaptainPriority? entry, string expected) in new (EmployeeCaptainPriority?, string)[]
                {
                    (null, "Executives.CaptainPriorities[0] must not be null"),
                    (new EmployeeCaptainPriority { Model = "" }, "Executives.CaptainPriorities[0].Model must not be blank"),
                    (new EmployeeCaptainPriority { Model = "  " }, "Executives.CaptainPriorities[0].Model must not be blank"),
                    (new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Codex, CaptainId = "" }, "Executives.CaptainPriorities[0].CaptainId must not be blank"),
                    (new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Codex, LoginId = " " }, "Executives.CaptainPriorities[0].LoginId must not be blank"),
                    (new EmployeeCaptainPriority { Runtime = (AgentRuntimeEnum)999 }, "Executives.CaptainPriorities[0].Runtime is invalid"),
                    (new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Codex, Endpoint = "http://x" }, "Executives.CaptainPriorities[0].Endpoint requires Runtime")
                })
                    foreach (bool hosted in new[] { false, true })
                        AssertContains(expected, await ExecutiveCaptainSettingsValidator.ValidateAsync(db.Driver, new List<EmployeeCaptainPriority> { entry! }, new List<EmployeeCaptainPriority>(), hosted, token).ConfigureAwait(false) ?? "accepted", "hosted " + hosted);
                AssertNull(await ExecutiveCaptainSettingsValidator.ValidateAsync(db.Driver, new List<EmployeeCaptainPriority>(), new List<EmployeeCaptainPriority>(), true, token).ConfigureAwait(false), "an empty list clears the setting");
            }));

            cases.Add(CaseAsync("settings_file_keeps_explicit_values", "Empty, blank and explicit values of the settings file are read as they are, and a saved setting comes back the same", async token =>
            {
                string path = Path.Combine(TestTemp.NewDirectory("executive_captains_values"), "settings.json");
                foreach ((string group, string expected) in new (string, string)[]
                {
                    ("{}", "selfhosted,claude,codex"),
                    ("{\"captainPriorities\":[]}", "selfhosted,claude,codex"),
                    ("{\"captainPriorities\":null}", "selfhosted,claude,codex"),
                    ("{\"captainPriorities\":[{\"runtime\":\"Codex\",\"model\":\" \"}]}", ""),
                    ("{\"captainPriorities\":[{}]}", ""),
                    ("{\"captainPriorities\":[{}],\"priorityExhaustion\":\"UseEligibleCaptain\"}", "selfhosted,claude,codex"),
                    ("{\"captainPriorities\":[{\"runtime\":\"Codex\"}],\"priorityExhaustion\":\"UseEligibleCaptain\"}", "codex,selfhosted,claude"),
                    ("{\"captainPriorities\":[{\"runtime\":\"Codex\"}],\"priorityExhaustion\":\"\"}", "codex")
                })
                {
                    await File.WriteAllTextAsync(path, "{\"executives\":" + group + "}", token).ConfigureAwait(false);
                    AssertEqual(expected, Names(null, TurnKindEnum.Message, await ArmadaSettings.LoadAsync(path).ConfigureAwait(false)), group);
                }

                ArmadaSettings saved = Listed(AgentRuntimeEnum.Codex, AgentRuntimeEnum.ClaudeCode);
                saved.Executives.CaptainPriorities[1].Model = "opus";
                saved.Executives.PriorityExhaustion = EmployeePriorityExhaustionEnum.UseEligibleCaptain;
                await saved.SaveAsync(path).ConfigureAwait(false);
                ArmadaSettings read = await ArmadaSettings.LoadAndUpgradeAsync(path).ConfigureAwait(false);
                AssertEqual("Codex/,ClaudeCode/opus UseEligibleCaptain", String.Join(",", read.Executives.CaptainPriorities.Select(p => p.Runtime + "/" + p.Model)) + " " + read.Executives.PriorityExhaustion);
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Captains for conversations and disputes", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static Employee Executive()
        {
            return new Employee("Product", EmployeeSeedService.ExecutiveTemplateName) { TenantId = Constants.DefaultTenantId, HasOffice = true };
        }

        private static ArmadaSettings Listed(params AgentRuntimeEnum[] runtimes)
        {
            ArmadaSettings settings = new ArmadaSettings();
            settings.Executives.CaptainPriorities = runtimes.Select(r => new EmployeeCaptainPriority { Runtime = r }).ToList();
            return settings;
        }

        // A self-hosted captain that is free, one of each vendor that is busier, and one that cannot hold a tool call.
        private static List<Captain> Fleet()
        {
            DateTime now = DateTime.UtcNow;
            return new List<Captain>
            {
                new Captain("codex", AgentRuntimeEnum.Codex) { Id = "cpt_codex", TenantId = Constants.DefaultTenantId, ActiveTurnCount = 2, LastUpdateUtc = now },
                new Captain("claude", AgentRuntimeEnum.ClaudeCode) { Id = "cpt_claude", TenantId = Constants.DefaultTenantId, ActiveTurnCount = 1, LastUpdateUtc = now },
                new Captain("selfhosted", AgentRuntimeEnum.Mux) { Id = "cpt_selfhosted", TenantId = Constants.DefaultTenantId, LastUpdateUtc = now },
                new Captain("gravity", AgentRuntimeEnum.Antigravity) { Id = "cpt_gravity", TenantId = Constants.DefaultTenantId, LastUpdateUtc = now }
            };
        }

        private static string Names(Employee? executive, TurnKindEnum kind, ArmadaSettings settings)
        {
            Turn turn = new Turn { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, Kind = kind };
            return String.Join(",", ExecutiveCaptainRouter.Candidates(executive, turn, Fleet(), settings).Select(c => c.Name));
        }

        private static TestCaseDescriptor Case(string id, string name, Action body)
        {
            return CaseAsync(id, name, _ => { body(); return Task.CompletedTask; });
        }

        private static TestCaseDescriptor CaseAsync(string id, string name, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: id, displayName: name, executeAsync: body, tags: new List<string> { TestTags.Positive });
        }

        #endregion
    }
}
