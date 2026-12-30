namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.ApiSurface;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Localization;
    using Armada.Core.Services.Push;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Words the server writes (AG-2.29): every declared sentence is translated in every shipped locale with the same
    /// values, every inbox item and push carries its key, and the files that build them cannot assign plain text.
    /// </summary>
    public sealed class ServerMessagesSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.ServerMessages";

        // The files that build inbox items, pushes and push test results, and the text properties a literal may not reach.
        private static readonly string[] _Builders =
        {
            "src/Armada.Core/Services/InboxService.cs",
            "src/Armada.Core/Services/JobActivity.cs",
            "src/Armada.Core/Services/StageOverrunHandler.cs",
            "src/Armada.Core/Services/Push/PushNotificationService.cs"
        };

        private static readonly Regex _LiteralText = new Regex("\\b(?:Title|Detail|Body|Message)\\s*=\\s*(?!\\s*=)[^;,\\n]*\\$?@?\"[^\"]*[A-Za-z]{2,}[^\"]*\"", RegexOptions.Compiled);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("every_locale_has_every_sentence", "Every declared server sentence is translated in every shipped locale, with the same placeholders", () =>
            {
                ServerMessageCatalog catalog = Catalog();
                List<string> locales = PersonLocale.EnglishNames.Keys.Where(l => l != PersonLocale.Default).ToList();
                AssertEqual(String.Join(",", locales.OrderBy(l => l, StringComparer.Ordinal)), String.Join(",", catalog.Locales.OrderBy(l => l, StringComparer.Ordinal)), "the server's locales are the catalog's");
                List<string> problems = new List<string>();
                foreach (string locale in locales)
                {
                    foreach (KeyValuePair<string, string> template in ServerMessages.Templates)
                    {
                        string? phrase = catalog.Template(locale, template.Key);
                        if (phrase == null) problems.Add(locale + " lacks: " + template.Key);
                        else if (Names(phrase) != Names(template.Value)) problems.Add(locale + " changes the placeholders of: " + template.Key);
                    }
                }

                AssertEqual(0, problems.Count, "add the translations to armada.json:\n" + String.Join("\n", problems.Take(30)));
            }));

            cases.Add(Case("upgrade_findings_have_words", "A removed setting whose replacement is words has a sentence of its own, and a finding carries the values of both its texts", () =>
            {
                List<string> generic = RetiredSurface.Entries.Where(e => e.Kind == RetiredSurfaceKindEnum.Setting && !LeftoverSettings.IsSecret(e) && e.Replacement.Contains(' ')
                    && UpgradeMessages.Ignored(e).Key == UpgradeMessages.SettingIgnored).Select(e => e.Replacement).Distinct().ToList();
                AssertEqual("", String.Join("; ", generic), "declare the sentence in UpgradeMessages");
                UpgradeFinding finding = new UpgradeFinding(UpgradeFindingKindEnum.CaptainPreference, UpgradeFindingSeverityEnum.Warning, new ServerMessage(UpgradeMessages.SubjectCaptainsOf, "employee", "Judge"),
                    new ServerMessage(UpgradeMessages.PreferenceLost, "employee", "Judge", "captains", "a, b"));
                UpgradeFinding stored = JsonSerializer.Deserialize<UpgradeFinding>(JsonSerializer.Serialize(finding))!;
                AssertEqual("Captains von Judge", ServerMessage.Fill(Catalog().Template("de", stored.SubjectKey!)!, stored.MessageParams!));
                AssertEqual(stored.Message, ServerMessage.Fill(stored.MessageKey!, stored.MessageParams!));
            }));

            cases.Add(Case("no_plain_text_in_builders", "The files that build inbox items and pushes assign no literal title, detail or body", () =>
            {
                string root = ApiSurfaceFiles.FindRepositoryRoot();
                List<string> found = new List<string>();
                foreach (string file in _Builders)
                {
                    string[] lines = File.ReadAllLines(Path.Combine(root, file));
                    for (int i = 0; i < lines.Length; i++)
                        if (!lines[i].TrimStart().StartsWith("//", StringComparison.Ordinal) && _LiteralText.IsMatch(lines[i])) found.Add(file + ":" + (i + 1) + " " + lines[i].Trim());
                }

                AssertEqual(0, found.Count, "declare the sentence in ServerMessages instead:\n" + String.Join("\n", found));
                AssertTrue(_LiteralText.IsMatch("occurrence.Body = \"Mission \" + name;"), "the guard finds a literal");
                AssertTrue(_LiteralText.IsMatch("Title = $\"Failed: {name}\","), "the guard finds an interpolated literal");
                AssertFalse(_LiteralText.IsMatch("item.Title = title.Text;"), "the guard allows a message");
            }));

            cases.Add(Case("message_rules", "A message needs a declared key and exactly its values, and a value is never filled again", () =>
            {
                AssertThrows<ArgumentException>(() => new ServerMessage("Something nobody declared."));
                AssertThrows<ArgumentException>(() => new ServerMessage(ServerMessages.MissionFailedBody));
                AssertThrows<ArgumentException>(() => new ServerMessage(ServerMessages.MissionFailedBody, "voyage", "x"));
                AssertEqual("Merge failed: {{target}} -> main", new ServerMessage(ServerMessages.InboxMergeFailed, "subject", "{{target}}", "target", "main").Text);
                ServerMessageCatalog catalog = Catalog();
                ServerMessage failed = new ServerMessage(ServerMessages.MissionFailedBody, "mission", "Fix");
                AssertEqual("Die Mission \"Fix\" ist fehlgeschlagen.", catalog.Word(failed, "de-AT"));
                AssertEqual(failed.Text, catalog.Word(failed, null), "no locale reads English");
                AssertEqual(failed.Text, catalog.Word(failed, "tlh"), "an unknown locale reads English");
            }));

            cases.Add(Case("every_push_has_words", "Every push kind carries its keys and values, and its English text is the filled key", () =>
            {
                List<PushOccurrence> pushes = AllPushes();
                string[] missing = typeof(PushNotificationKinds).GetFields().Where(f => f.IsLiteral && f.Name != nameof(PushNotificationKinds.ApproveDenyCategoryId))
                    .Select(f => (string)f.GetRawConstantValue()!).Except(pushes.Select(p => p.Kind)).Except(new[] { PushNotificationKinds.Test, PushNotificationKinds.Withdrawn }).ToArray();
                AssertEqual("", String.Join(",", missing), "a push kind this suite does not build");
                PushMessage withdrawal = PushedEntities.Withdrawal(new PushDevice { ExpoPushToken = "ExponentPushToken[x]" }, "msn_1");
                AssertEqual("", withdrawal.Title + withdrawal.Body, "a withdrawal is silent and carries no words");
                AssertEqual(PushNotificationKinds.Withdrawn, withdrawal.Data.Kind);
                ServerMessageCatalog catalog = Catalog();
                foreach (PushOccurrence push in pushes)
                {
                    PushDevice device = new PushDevice { ExpoPushToken = "ExponentPushToken[x]", Locale = "ja-JP" };
                    PushRecipient recipient = new PushRecipient { TenantId = "ten_1", UserId = "usr_1", IsOwner = true, Locale = "fr" };
                    PushMessage english = PushNotificationService.BuildMessage(push, recipient, device, 1);
                    AssertNotNull(english.Data.TitleKey, push.Kind + " title key");
                    AssertNotNull(english.Data.MessageKey, push.Kind + " message key");
                    AssertEqual(PushContentFormatter.Body(ServerMessage.Fill(english.Data.MessageKey!, english.Data.MessageParams ?? new Dictionary<string, string>())), english.Body, push.Kind);
                    PushMessage japanese = PushNotificationService.BuildMessage(push, recipient, device, 1, catalog);
                    AssertTrue(japanese.Title != english.Title && (japanese.Body != english.Body || !HasWords(english.Data.MessageKey!)), push.Kind + " is worded in the device's language: " + japanese.Title + " / " + japanese.Body);
                    device.Locale = null;
                    AssertEqual(PushContentFormatter.Title(catalog.Word(push.TitleMessage!, "fr")), PushNotificationService.BuildMessage(push, recipient, device, 1, catalog).Title, "a device without a language uses the person's");
                    AssertTrue(JsonSerializer.Serialize(japanese.Data).Length < 3000, push.Kind + " payload stays well under the 4 KB limit");
                }
            }));

            cases.Add(Case("order_pushes_in_every_locale", "A wake that needs a person and a paused standing order are worded in every shipped locale with their values", OrderPushes));

            cases.Add(CaseAsync("every_inbox_item_has_words", "Every inbox kind carries its keys, and the English text is the filled key; a stored failure reason is quoted as written", async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                await db.Missions.CreateAsync(new Mission { TenantId = Constants.DefaultTenantId, Title = "Review me", Status = MissionStatusEnum.Review }).ConfigureAwait(false);
                await db.Missions.CreateAsync(new Mission { TenantId = Constants.DefaultTenantId, Title = "Late", Status = MissionStatusEnum.Review, ReviewDeadlineUtc = DateTime.UtcNow.AddHours(-1) }).ConfigureAwait(false);
                await db.Missions.CreateAsync(new Mission { TenantId = Constants.DefaultTenantId, Title = "Broken", Status = MissionStatusEnum.Failed, FailureReason = "exit code 3" }).ConfigureAwait(false);
                await db.Missions.CreateAsync(new Mission { TenantId = Constants.DefaultTenantId, Title = "Broken too", Status = MissionStatusEnum.Failed }).ConfigureAwait(false);
                await db.Missions.CreateAsync(new Mission { TenantId = Constants.DefaultTenantId, Title = "Adrift", Status = MissionStatusEnum.LandingFailed }).ConfigureAwait(false);
                await db.Captains.CreateAsync(new Captain { TenantId = Constants.DefaultTenantId, Name = "Ada", State = CaptainStateEnum.Stalled }).ConfigureAwait(false);
                await db.MergeEntries.CreateAsync(new MergeEntry { TenantId = Constants.DefaultTenantId, BranchName = "feature", TargetBranch = "main", Status = MergeStatusEnum.Failed, TestOutput = "2 tests failed" }).ConfigureAwait(false);
                await db.MergeEntries.CreateAsync(new MergeEntry { TenantId = Constants.DefaultTenantId, BranchName = "other", TargetBranch = "main", Status = MergeStatusEnum.Failed }).ConfigureAwait(false);
                foreach (DeploymentStatusEnum status in new[] { DeploymentStatusEnum.PendingApproval, DeploymentStatusEnum.Failed, DeploymentStatusEnum.VerificationFailed })
                    await db.Deployments.CreateAsync(new Deployment { TenantId = Constants.DefaultTenantId, Title = "Release", EnvironmentName = "production", Status = status }).ConfigureAwait(false);
                await db.Jobs.CreateAsync(new Job { TenantId = Constants.DefaultTenantId, Kind = JobKindEnum.Report, Name = "Nightly", Status = JobStatusEnum.Failed, ErrorReason = "disk full" }).ConfigureAwait(false);
                await db.ModelAlerts.CreateAsync(new ModelAlert { TenantId = Constants.DefaultTenantId, ProfileId = "mpr_1", Model = "m", EmployeeName = "Worker", Rule = ModelAlertRuleEnum.TierUpsInARow, Count = 3, Title = "t", Detail = "d" }, "key").ConfigureAwait(false);
                await db.CliPermissionRequests.CreateAsync(new CliPermissionRequest { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, ToolName = "Bash", SummaryText = "ls", ExpiresUtc = DateTime.UtcNow.AddMinutes(5) }).ConfigureAwait(false);

                LoggingModule logging = LocalLogging.Create();
                AuthContext admin = AuthContext.Authenticated(Constants.DefaultTenantId, Constants.DefaultUserId, true, true, "Test");
                List<InboxItem> items = (await new InboxService(db, logging, new ArmadaSettings()).EnumerateAsync(admin, new EnumerationQuery { MaxResults = 100 }).ConfigureAwait(false)).Objects;
                // Ask proposals and selection waits need rows of other services; their builders are covered by the source guard.
                foreach (string kind in new[] { InboxItemKinds.Review, InboxItemKinds.Failed, InboxItemKinds.LandingFailed, InboxItemKinds.StalledCaptain, InboxItemKinds.MergeFailed,
                    InboxItemKinds.DeploymentApproval, InboxItemKinds.DeploymentFailed, InboxItemKinds.BackgroundJobFailed, InboxItemKinds.ModelAlert, InboxItemKinds.CliPermission })
                    AssertTrue(items.Any(i => i.Kind == kind), "the inbox holds a " + kind);
                foreach (InboxItem item in items)
                {
                    Dictionary<string, string> values = item.MessageParams ?? new Dictionary<string, string>();
                    AssertTrue(item.TitleKey != null && ServerMessages.Templates.ContainsKey(item.TitleKey), item.Kind + " title key: " + item.TitleKey);
                    AssertEqual(item.Title, ServerMessage.Fill(ServerMessages.Templates[item.TitleKey!], values), item.Kind);
                    if (item.MessageKey == null) AssertEqual("exit code 3", item.Detail, "only a stored reason has no key: " + item.Kind);
                    else AssertEqual(item.Detail, ServerMessage.Fill(ServerMessages.Templates[item.MessageKey], values), item.Kind);
                }
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Words the server writes", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static List<PushOccurrence> AllPushes()
        {
            List<PushOccurrence> pushes = new List<PushOccurrence>();
            foreach (MissionStatusEnum status in new[] { MissionStatusEnum.Review, MissionStatusEnum.LandingFailed, MissionStatusEnum.Failed })
                pushes.Add(PushNotificationService.FromMission(new Mission { Title = "Fix the login", Status = status })!);
            Mission mission = new Mission { Title = "Fix the login", TierUpCount = 1 };
            pushes.Add(PushNotificationService.FromTierUp(mission, null));
            pushes.Add(PushNotificationService.FromTierUp(mission, "Ada"));
            pushes.Add(PushNotificationService.FromRecoveryExhausted(mission, 3));
            pushes.Add(PushNotificationService.FromVoyage(new Voyage { Title = "Trip", Status = VoyageStatusEnum.Complete })!);
            pushes.Add(PushNotificationService.FromVoyage(new Voyage { Title = "Trip", Status = VoyageStatusEnum.Failed })!);
            pushes.Add(PushNotificationService.FromCaptain(new Captain { Name = "Ada", State = CaptainStateEnum.Stalled })!);
            pushes.Add(PushNotificationService.FromDeployment(new Deployment { EnvironmentName = "production", Status = DeploymentStatusEnum.PendingApproval })!);
            pushes.Add(PushNotificationService.FromCliPermission(new CliPermissionRequest { ToolName = "Bash", SummaryText = "ls", CaptainName = "Ada" }));
            pushes.Add(PushNotificationService.FromCliPermission(new CliPermissionRequest { ToolName = "Bash", SummaryText = "" }));
            foreach (ModelAlertRuleEnum rule in Enum.GetValues<ModelAlertRuleEnum>())
                pushes.Add(PushNotificationService.FromModelAlert(new ModelAlert { ProfileId = "mpr_1", EmployeeName = "Worker", Rule = rule, Count = 2, Of = 9, Value = 1, Threshold = 2 }));
            RuntimeLogin login = new RuntimeLogin { Name = "work", Status = RuntimeLoginStatusEnum.Expired };
            pushes.Add(PushNotificationService.FromRuntimeLoginSignedOut(login));
            ArmadaEvent renewal = new ArmadaEvent(RuntimeLoginService.RenewalFailingEventType, "raw") { EntityId = login.Id, Payload = JsonSerializer.Serialize(new RuntimeLoginChange(login, RuntimeLoginChangeKindEnum.StatusChanged)) };
            pushes.Add(PushNotificationService.FromRuntimeLoginRenewalFailed(renewal));
            AssertEqual("work", pushes[^1].BodyMessage!.Params["login"], "the renewal push names the login");
            foreach (ReleaseApprovalKindEnum kind in Enum.GetValues<ReleaseApprovalKindEnum>())
                pushes.Add(PushNotificationService.FromReleaseApproval(new ReleaseApproval { Kind = kind, ReleaseId = "rel_1", CurrentVersion = "1.0.0", ProposedVersion = "1.1.0" }, "Widgets"));
            foreach (ReleaseRunStateEnum state in new[] { ReleaseRunStateEnum.Completed, ReleaseRunStateEnum.Failed, ReleaseRunStateEnum.WaitingForPerson })
                pushes.Add(PushNotificationService.FromReleaseRun(new ReleaseRun { ReleaseId = "rel_1", ApprovedVersion = "1.1.0", Stage = ReleaseStageEnum.Publish, State = state }, "Widgets")!);
            foreach (RegistryKeyWindowEnum window in new[] { RegistryKeyWindowEnum.Decision, RegistryKeyWindowEnum.Expired })
                pushes.Add(PushNotificationService.FromKeyExpiry("ten_1", new RegistryKeyStatus { SecretId = "sec_1", SecretName = "nuget-key", Window = window, ExpiresUtc = DateTime.UtcNow }));
            pushes.Add(PushNotificationService.FromKeyExpiry("ten_1", new RegistryKeyStatus { SecretId = "sec_1", SecretName = "nuget-key", State = RegistryKeyStateEnum.Suspect }));
            pushes.Add(PushNotificationService.FromAskProposal(new Proposal { ToolName = "create_mission", SummaryText = "Create a mission" }));
            pushes.Add(PushNotificationService.FromBrief(new Report { Title = "Weekly brief", EmployeeName = "Vera", Kind = ReportKindEnum.Brief }, "usr_1"));
            StandingOrder order = new StandingOrder { EmployeeId = "emp_1", Definition = new StandingOrderDefinition { Title = "Keep main green" } };
            pushes.Add(PushNotificationService.FromWakeAttention(order, new Wake { Condition = "The build is red" }, "Vera"));
            pushes.Add(PushNotificationService.FromStandingOrderPaused(order, "Vera"));
            foreach (StageOverrunTriggerEnum trigger in Enum.GetValues<StageOverrunTriggerEnum>())
                foreach (WorkRecoveryActionEnum action in new[] { WorkRecoveryActionEnum.NoAction, WorkRecoveryActionEnum.Fail, WorkRecoveryActionEnum.Reroute, WorkRecoveryActionEnum.HoldForPerson })
                    pushes.Add(new PushOccurrence
                    {
                        Kind = PushNotificationKinds.TieredUp,
                        TitleMessage = StageOverrunMessages.Title(action),
                        BodyMessage = StageOverrunMessages.Body(new StageOverrunVerdict { Trigger = trigger, Action = action, ElapsedMinutes = 21 }, "Build", "Ada")
                    });
            pushes.Add(PushNotificationService.FromEscalation(new Escalation { Question = "Which port?" }, "Ada"));
            pushes.Add(PushNotificationService.FromQuestions(new ConversationQuestionSet { Questions = new List<ConversationQuestion> { new ConversationQuestion { Question = "Which port?" } } }, "Ada"));
            pushes.Add(PushNotificationService.FromDispute(new Dispute { Subject = "No test" }, "Ada", "Ben"));
            foreach (GuardEnum guard in new[] { GuardEnum.LineageAge, GuardEnum.RunsPerDay })
                pushes.Add(PushNotificationService.FromGuardFreeze(new Freeze { PlacedBy = FreezePlacerEnum.Guard, Guard = guard, Reason = "x" }, null)!);
            return pushes;
        }

        private static void OrderPushes()
        {
            ServerMessageCatalog catalog = Catalog();
            foreach (PushOccurrence push in AllPushes().Where(p => p.Kind == PushNotificationKinds.WakeAttention || p.Kind == PushNotificationKinds.StandingOrderPaused))
            {
                string english = catalog.Word(push.BodyMessage!, "en");
                AssertEqual(push.BodyMessage!.Text, english);
                foreach (string locale in catalog.Locales)
                {
                    string title = catalog.Word(push.TitleMessage!, locale);
                    string body = catalog.Word(push.BodyMessage!, locale);
                    AssertFalse((title + body).Contains('{'), push.Kind + " " + locale + " fills every value: " + title + " / " + body);
                    AssertContains("Keep main green", body, push.Kind + " " + locale);
                    AssertContains(push.Kind == PushNotificationKinds.WakeAttention ? "The build is red" : "Vera", body, push.Kind + " " + locale);
                    if (push.Kind == PushNotificationKinds.WakeAttention) AssertContains("Vera", title, push.Kind + " " + locale);
                    AssertTrue(title != push.TitleMessage!.Text && (body != english || !HasWords(push.BodyMessage!.Key)), push.Kind + " is worded in " + locale + ": " + title + " / " + body);
                }
            }
        }

        // "{order}: {condition}" holds only values, so it reads the same in every language.
        private static bool HasWords(string template)
        {
            return Regex.Replace(template, "\\{[^}]*\\}", "").Any(Char.IsLetter);
        }

        private static string Names(string template)
        {
            return String.Join(",", ServerMessage.Placeholders(template).OrderBy(n => n, StringComparer.Ordinal));
        }

        private static ServerMessageCatalog Catalog()
        {
            return new ServerMessageCatalog(Test.Shared.Infrastructure.CatalogFiles.Open);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Action body)
        {
            return CaseAsync(caseId, displayName, () => { body(); return Task.CompletedTask; });
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: _ => body());
        }

        #endregion
    }
}
