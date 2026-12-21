namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Containment;
    using Armada.Core.Services.Localization;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Containment levels (AG-2.10): the level follows from facts and the weakest decides, the Admiral's open files are found, the
    /// doctor names authority that should wait and wide authority on a shared Harbor, and the authority preview says what the
    /// level protects.
    /// </summary>
    public sealed class ContainmentLevelSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.ContainmentLevel";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("weakest_fact_decides", "Each fact that breaks containment lowers the level, and what cannot be checked is Unknown", () =>
            {
                Expect(ContainmentLevelEnum.SeparateAccount, ServerMessages.ContainmentSeparate, f => { }, "another account");
                Expect(ContainmentLevelEnum.SeparateAccount, ServerMessages.ContainmentSeparate, f => { f.Harbors[0].Host!.MachineId = "other"; f.Harbors[0].Host!.Account = "admiral"; f.Harbors[0].Host!.Privileged = true; f.OpenPaths.Add("/data"); }, "another computer, where names and open files mean nothing");
                Expect(ContainmentLevelEnum.SeparateAccount, ServerMessages.ContainmentSeparate, f => { f.Hosted = true; f.Admiral.InContainer = true; }, "hosted in a container");
                Expect(ContainmentLevelEnum.SharedAccount, ServerMessages.ContainmentHarborNotRequired, f => f.HarborRequired = false, "Harbor not required");
                Expect(ContainmentLevelEnum.SharedAccount, ServerMessages.ContainmentCaptainInAdmiral, f => f.CaptainInAdmiral = "api", "captain in the Admiral");
                Expect(ContainmentLevelEnum.SharedAccount, ServerMessages.ContainmentVesselOnAdmiral, f => f.VesselOnAdmiral = "repo", "checkout on the Admiral");
                Expect(ContainmentLevelEnum.SharedAccount, ServerMessages.ContainmentSameAccount, f => f.Harbors[0].Host!.Account = "admiral", "same account");
                Expect(ContainmentLevelEnum.SharedAccount, ServerMessages.ContainmentPrivilegedHarbor, f => f.Harbors[0].Host!.Privileged = true, "administrator");
                Expect(ContainmentLevelEnum.SharedAccount, ServerMessages.ContainmentDataReadable, f => f.OpenPaths.Add("/data"), "open data");
                Expect(ContainmentLevelEnum.SharedAccount, ServerMessages.ContainmentSameAccount, f => f.Harbors.Add(Harbor("second", "admiral")), "one of two Harbors");
                Expect(ContainmentLevelEnum.SharedAccount, ServerMessages.ContainmentSameAccount, f => { f.Harbors[0].Host = null; f.Harbors.Add(Harbor("second", "admiral")); }, "a known weakness beats an unknown");
                Expect(ContainmentLevelEnum.Unknown, ServerMessages.ContainmentNoHarbor, f => f.Harbors.Clear(), "no Harbor");
                Expect(ContainmentLevelEnum.Unknown, ServerMessages.ContainmentHarborSilent, f => f.Harbors[0].Host = null, "older Harbor");
                Expect(ContainmentLevelEnum.Unknown, ServerMessages.ContainmentContainer, f => f.Harbors[0].Host!.InContainer = true, "container");
                Expect(ContainmentLevelEnum.Unknown, ServerMessages.ContainmentDataUnchecked, f => f.DataChecked = false, "Windows");
                return Task.CompletedTask;
            }));

            cases.Add(Case("open_files_are_found", "A file counts as open when another account can reach and read or change it, and new data directories are closed", () =>
            {
                if (OperatingSystem.IsWindows()) return Task.CompletedTask;
                const UnixFileMode closed = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
                string root = TestTemp.NewDirectory("containment");
                ArmadaSettings settings = new ArmadaSettings { DataDirectory = Path.Combine(root, "data") };
                settings.DatabasePath = Path.Combine(settings.DataDirectory, "armada.db");
                settings.LogDirectory = Path.Combine(settings.DataDirectory, "logs");
                settings.DocksDirectory = Path.Combine(settings.DataDirectory, "docks");
                settings.ReposDirectory = Path.Combine(settings.DataDirectory, "repos");
                settings.InitializeDirectories();
                AssertEqual(closed, File.GetUnixFileMode(settings.DataDirectory), "a new data directory is its owner's");
                File.WriteAllText(settings.DatabasePath, "");
                File.SetUnixFileMode(settings.DatabasePath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.OtherRead);
                AssertFalse(AdmiralDataAccess.IsOpen(settings.DatabasePath), "a closed folder protects an open file");
                AssertFalse(AdmiralDataAccess.IsOpen(Path.Combine(root, "missing")), "nothing there");

                // The temporary folder of a person may be closed to others itself, and then nothing in it is open.
                string above = Path.Combine(root, "open");
                Directory.CreateDirectory(above);
                File.SetUnixFileMode(above, closed | UnixFileMode.OtherExecute | UnixFileMode.OtherRead);
                if (!AdmiralDataAccess.IsOpen(above)) return Task.CompletedTask;
                File.SetUnixFileMode(settings.DataDirectory, closed | UnixFileMode.GroupRead | UnixFileMode.GroupExecute);
                List<string> open = AdmiralDataAccess.FindOpen(settings);
                AssertEqual(1, open.Count, "only the folder is named: " + String.Join(", ", open));
                AssertEqual(settings.DataDirectory, open[0], "the folder");
                settings.InitializeDirectories();
                AssertTrue(AdmiralDataAccess.IsOpen(settings.DataDirectory), "an existing directory keeps its permissions");
                return Task.CompletedTask;
            }));

            cases.Add(Case("this_process_has_an_identity", "The computer's own id is not sent, only a hash of it", () =>
            {
                HostIdentity host = HostIdentityReader.Current;
                AssertEqual(32, host.MachineId.Length, "a hash");
                AssertTrue(host.Account.Length > 0, "an account");
                AssertFalse(host.MachineId.Contains(Environment.MachineName, StringComparison.OrdinalIgnoreCase), "no name in it");
                return Task.CompletedTask;
            }));

            cases.Add(Case("preview_says_what_the_level_protects", "The authority preview states the level, and advises a separate account for landing on a protected branch", async () =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                ArmadaSettings settings = Settings();
                List<ContainmentHarbor> harbors = new List<ContainmentHarbor> { Harbor("near", "admiral") };
                fx.Grants.Containment = Service(fx, settings, harbors);

                ContainmentStatement plain = await PreviewAsync(fx, Draft(AuthorityKindEnum.Dispatch, new AuthorityScope(AuthorityScopeKindEnum.Vessel, fx.Vessel1.Id))).ConfigureAwait(false);
                AssertNotNull(plain, "a statement beside the preview");
                AssertEqual(ContainmentLevelEnum.SharedAccount, plain.Level, "level");
                AssertEqual(ServerMessages.ContainmentSharedProtects, plain.ProtectsKey, "what it protects");
                AssertEqual("Harbor \"near\" runs under the Admiral's own account.", plain.Reason, "why");
                AssertEqual("near", plain.ReasonParams!["harbor"], "values for a translation");
                AssertNull(plain.Recommendation, "a dispatch needs no more");

                AssertNull((await PreviewAsync(fx, Land(fx.Vessel1)).ConfigureAwait(false)).Recommendation, "no protected branch yet");
                fx.Vessel1.ProtectedBranchPatterns = new List<string> { "main" };
                await fx.Db.Vessels.UpdateAsync(fx.Vessel1).ConfigureAwait(false);
                AssertEqual(ServerMessages.ContainmentRecommendation, (await PreviewAsync(fx, Land(fx.Vessel1)).ConfigureAwait(false)).RecommendationKey, "a protected branch");
                AssertNull((await PreviewAsync(fx, Land(fx.Vessel2)).ConfigureAwait(false)).Recommendation, "another vessel");

                harbors[0] = Harbor("near", "runner");
                ContainmentStatement apart = await PreviewAsync(fx, Land(fx.Vessel1)).ConfigureAwait(false);
                if (AdmiralDataAccess.CanCheck)
                {
                    AssertEqual(ContainmentLevelEnum.SeparateAccount, apart.Level, "another account");
                    AssertNull(apart.Recommendation, "nothing left to advise");
                }
                else
                {
                    // On Windows Armada cannot check who reads the Admiral's data, says so, and goes on advising.
                    AssertEqual(ContainmentLevelEnum.Unknown, apart.Level, "another account, files unchecked");
                    AssertEqual(ServerMessages.ContainmentDataUnchecked, apart.ReasonKey, "why it is unknown");
                    AssertEqual(ServerMessages.ContainmentRecommendation, apart.RecommendationKey, "the advice stays");
                }
            }));

            cases.Add(Case("doctor_names_what_should_change", "The doctor states the level, and names authority that should wait and wide authority on a shared Harbor", async () =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                ArmadaSettings settings = Settings();
                List<ContainmentHarbor> harbors = new List<ContainmentHarbor> { Harbor("near", "admiral") };
                ContainmentService service = Service(fx, settings, harbors);
                AssertEqual(1, (await service.InspectAsync(EmployeeFixture.TenantA).ConfigureAwait(false)).Count, "nobody holds anything");

                fx.Vessel1.ProtectedBranchPatterns = new List<string> { "main" };
                await fx.Db.Vessels.UpdateAsync(fx.Vessel1).ConfigureAwait(false);
                await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Land, null, new AuthorityScope(AuthorityScopeKindEnum.Vessel, fx.Vessel1.Id)).ConfigureAwait(false);
                Captain captain = await fx.Db.Captains.CreateAsync(new Captain("everyone") { TenantId = EmployeeFixture.TenantA, UserId = fx.Admin.UserId, CliPermissionPolicy = CliPermissionPolicyEnum.Bypass }).ConfigureAwait(false);

                List<ContainmentFinding> findings = await service.InspectAsync(EmployeeFixture.TenantA).ConfigureAwait(false);
                ContainmentFinding level = findings.Single(f => f.Name == ContainmentFinding.LevelCheck);
                AssertContains("Level: Shared account", level.Message, "level");
                AssertEqual(DoctorCheckStatusEnum.Pass, level.Status, "a choice, and no fault");
                AssertContains("VP (Land)", findings.Single(f => f.Name == ContainmentFinding.RecommendationCheck).Message, "who should wait");
                ContainmentFinding shared = findings.Single(f => f.Name == ContainmentFinding.SharedHarborCheck);
                AssertContains("VP (Land) may run on Harbor near", shared.Message, "who shares");
                AssertContains("everyone", shared.Message, "with which captain");
                AssertEqual(1, (await service.InspectAsync(EmployeeFixture.TenantB).ConfigureAwait(false)).Count, "nothing of one tenant shows in another");

                await fx.Db.Captains.UpdateCliPermissionPolicyAsync(captain.Id, CliPermissionPolicyEnum.Refuse).ConfigureAwait(false);
                harbors[0] = Harbor("near", "runner");
                findings = await service.InspectAsync(EmployeeFixture.TenantA).ConfigureAwait(false);
                string all = String.Join(" | ", findings.Select(f => f.Message));
                AssertFalse(findings.Any(f => f.Name == ContainmentFinding.SharedHarborCheck), "no captain that runs everything: " + all);
                if (AdmiralDataAccess.CanCheck)
                {
                    AssertEqual(1, findings.Count, "a separate account, and no captain that runs everything: " + all);
                    AssertContains("Level: Separate account", findings[0].Message, "level");
                }
                else
                {
                    // On Windows Armada cannot check who reads the Admiral's data, so the level is unknown and the advice stays.
                    AssertEqual(2, findings.Count, "the level and the advice: " + all);
                    AssertContains("Level: unknown", findings[0].Message, "level");
                    AssertEqual(DoctorCheckStatusEnum.Warn, findings[0].Status, "worth a look");
                    AssertEqual(ContainmentFinding.RecommendationCheck, findings[1].Name, "the advice");
                }
                AssertEqual(3, ContainmentFinding.Select(new List<ContainmentFinding>
                {
                    new ContainmentFinding { Name = "Git" }, new ContainmentFinding { Name = ContainmentFinding.LevelCheck },
                    new ContainmentFinding { Name = ContainmentFinding.RecommendationCheck }, new ContainmentFinding { Name = ContainmentFinding.SharedHarborCheck }
                }).Count, "the CLI picks its lines");
            }));

            cases.Add(Case("other_tenants_are_not_named", "A weak point of another tenant lowers the level for everyone and is not named", async () =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                ContainmentHarbor foreign = Harbor("foreign-name", "admiral");
                foreign.TenantId = EmployeeFixture.TenantB;
                ContainmentService service = Service(fx, Settings(), new List<ContainmentHarbor> { foreign });
                ContainmentStatement seen = await service.AssessAsync(EmployeeFixture.TenantA).ConfigureAwait(false);
                AssertEqual(ContainmentLevelEnum.SharedAccount, seen.Level, "level");
                AssertFalse(seen.Reason.Contains("foreign-name", StringComparison.Ordinal), "name kept back");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Containment level", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static void Expect(ContainmentLevelEnum level, string reasonKey, Action<ContainmentFacts> change, string what)
        {
            ContainmentFacts facts = new ContainmentFacts { Admiral = Host("admiral"), HarborRequired = true, DataChecked = true, Harbors = new List<ContainmentHarbor> { Harbor("near", "runner") } };
            change(facts);
            ContainmentStatement statement = ContainmentRules.Decide(facts);
            AssertEqual(level, statement.Level, what);
            AssertEqual(reasonKey, statement.ReasonKey, what);
            AssertFalse(statement.Reason.Contains("{{", StringComparison.Ordinal), what + ": filled");
        }

        private static HostIdentity Host(string account)
        {
            return new HostIdentity { MachineId = "this", Account = account };
        }

        private static ContainmentHarbor Harbor(string name, string account)
        {
            return new ContainmentHarbor { Id = "hbr_" + name, TenantId = EmployeeFixture.TenantA, Name = name, Host = Host(account) };
        }

        // Nothing exists at these paths, so no file of the computer that runs the test counts.
        private static ArmadaSettings Settings()
        {
            string missing = Path.Combine(TestTemp.NewDirectory("containment"), "missing");
            return new ArmadaSettings
            {
                DataDirectory = missing, DatabasePath = Path.Combine(missing, "armada.db"), LogDirectory = Path.Combine(missing, "logs"), DocksDirectory = Path.Combine(missing, "docks"),
                ReposDirectory = Path.Combine(missing, "repos"), RequireHarborForLaunch = true
            };
        }

        // Pretends to be on the computer of the Harbors above.
        private static ContainmentService Service(AuthorityFixture fx, ArmadaSettings settings, List<ContainmentHarbor> harbors)
        {
            return new ContainmentService(fx.Db, settings, () => harbors.Select(h => new ContainmentHarbor { Id = h.Id, TenantId = h.TenantId, Name = h.Name, Host = h.Host }).ToList()) { Admiral = Host("admiral") };
        }

        private static AuthorityPreviewRequest Draft(AuthorityKindEnum kind, params AuthorityScope[] scopes)
        {
            return new AuthorityPreviewRequest { Drafts = new List<AuthorityGrantRequest> { new AuthorityGrantRequest { Kind = kind, Scopes = scopes.ToList() } } };
        }

        private static AuthorityPreviewRequest Land(Vessel vessel)
        {
            return Draft(AuthorityKindEnum.Land, new AuthorityScope(AuthorityScopeKindEnum.Vessel, vessel.Id));
        }

        private static async Task<ContainmentStatement> PreviewAsync(AuthorityFixture fx, AuthorityPreviewRequest request)
        {
            AuthorityResult<AuthorityPreview> result = await fx.Grants.PreviewAsync(fx.Grantor, fx.Builder.Id, request).ConfigureAwait(false);
            AssertNotNull(result.Value, "preview: " + result.Message);
            return result.Value!.Containment!;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<Task> body)
            => new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: token => body(), tags: new List<string> { TestTags.Positive });

        #endregion
    }
}
