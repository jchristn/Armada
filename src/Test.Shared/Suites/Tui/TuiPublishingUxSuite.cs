namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Text.RegularExpressions;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Releases;
    using Armada.Tui;
    using Armada.Tui.Approvals;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Admin;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Publishing;
    using Armada.Tui.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// UX pass of publishing in the terminal (AG-8.29) at 80x24 and 120x40, in English and German: empty, refused, long and many. Frames are written
    /// to ARMADA_TUI_UX_DIR when it is set.
    /// </summary>
    public sealed class TuiPublishingUxSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.PublishingUx";

        private static readonly string[] _Pages = new[]
        {
            "/server?tab=vault", "/server?tab=vault&section=grants", "/server?tab=vault&section=uses", "/registries", "/registries/reg_nuget", "/releases",
            "/releases/" + TuiPublishingFixtures.WaitingId, "/releases/" + TuiPublishingFixtures.ShippedId, "/inbox", "/fleets/flt_1", "/employees/emp_open?tab=secrets"
        };

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            foreach (int[] size in new[] { new[] { 80, 24 }, new[] { 120, 40 } })
            {
                int width = size[0];
                int height = size[1];
                foreach (string locale in new[] { "en", "de" })
                {
                    bool german = locale == "de";
                    string suffix = locale + "-" + width;
                    cases.Add(TuiCase.Sync(Suite, "pages_" + suffix, "Every page and dialog of publishing at " + width + "x" + height + " in " + locale, () =>
                    {
                        using TuiTestHost host = TuiEntityFixtures.Open(TuiPublishingFixtures.Server(), "/missions", width, height);
                        if (german) TuiPlanningFixtures.InGerman(host);
                        foreach (string page in _Pages)
                        {
                            host.Tui.Context.Navigate(page);
                            host.SettleRequests();
                            for (int i = 0; i < (page.StartsWith("/fleets", StringComparison.Ordinal) ? 2 : 0); i++) host.Press("]");
                            host.SettleRequests();
                            string frame = TuiUxCaptureSuite.Save(host, suffix + Name(page));
                            if (german) foreach (string english in new[] { "Loading", "Secret ", "Waiting" }) TuiCase.NotContains(frame, english, page);
                        }

                        Dialogs(host, suffix);
                    }));
                }

                cases.Add(TuiCase.Sync(Suite, "empty_and_refused_" + width, "Empty lists say what to do, and a refused read says why, at " + width + "x" + height, () =>
                {
                    StubHttpHandler stub = TuiPublishingFixtures.Server();
                    TuiPublishingFixtures.Empty(stub);
                    stub.Json("GET", "/api/v1/releases/" + TuiPublishingFixtures.WaitingId + "/run", "{\"Error\":\"NotFound\"}", HttpStatusCode.NotFound);
                    using TuiTestHost host = TuiEntityFixtures.Open(stub, "/missions", width, height);
                    foreach (string page in _Pages.Take(4).Append("/releases/" + TuiPublishingFixtures.WaitingId).Append("/fleets/flt_1"))
                    {
                        host.Tui.Context.Navigate(page);
                        host.SettleRequests();
                        for (int i = 0; i < (page.StartsWith("/fleets", StringComparison.Ordinal) ? 2 : page.StartsWith("/releases", StringComparison.Ordinal) ? 1 : 0); i++) host.Press("]");
                        TuiUxCaptureSuite.Save(host, "empty-" + width + Name(page));
                    }

                    foreach (string path in new[] { "secrets", "secret-grants", "secret-uses", "registries" }) stub.Json("POST", "/api/v1/" + path + "/enumerate", "{\"Error\":\"Forbidden\",\"Message\":\"Your role may not read this.\"}", HttpStatusCode.Forbidden);
                    foreach (string page in _Pages.Take(4))
                    {
                        host.Tui.Context.Navigate("/missions");
                        host.Tui.Context.Navigate(page);
                        host.SettleRequests();
                        TuiCase.Contains(TuiUxCaptureSuite.Save(host, "refused-" + width + Name(page)), "Your role may not read this.", page);
                    }
                }));

                cases.Add(TuiCase.Sync(Suite, "long_and_many_" + width, "Forty grants and registries with long names, and a card with two hundred changes, stay readable at " + width + "x" + height, () =>
                {
                    StubHttpHandler stub = TuiPublishingFixtures.Server();
                    List<string> grants = new List<string>();
                    List<string> registries = new List<string>();
                    for (int i = 1; i <= 40; i++)
                    {
                        SecretGrant grant = TuiPublishingFixtures.Grants()[0];
                        grant.Id = "grt_" + i;
                        grant.SecretName = "signing-certificate-of-the-billing-and-settlement-platform-" + i;
                        grant.GranteeName = "Principal Data Platform Engineer for Billing and Settlement";
                        grants.Add(ArmadaJson.Serialize(grant));
                        PackageRegistry registry = TuiPublishingFixtures.Registries()[0];
                        registry.Id = "reg_" + i;
                        registry.Name = "The internal registry of the billing and settlement platform " + i;
                        registries.Add(ArmadaJson.Serialize(registry));
                    }

                    stub.Page("/api/v1/secret-grants/enumerate", "[" + String.Join(",", grants) + "]");
                    stub.Page("/api/v1/registries/enumerate", "[" + String.Join(",", registries) + "]");
                    using TuiTestHost host = TuiEntityFixtures.Open(stub, "/server?tab=vault&section=grants", width, height);
                    foreach (string page in new[] { "/server?tab=vault&section=grants", "/registries" })
                    {
                        host.Tui.Context.Navigate(page);
                        host.SettleRequests();
                        host.Press("end");
                        TuiUxCaptureSuite.Save(host, "many-" + width + Name(page));
                    }

                    ReleaseApproval card = TuiPublishingFixtures.Approval();
                    card.PermanenceNote += " PyPI: A file of this package can never be replaced or uploaded a second time, even after it is deleted. Container registry: A container tag can be moved, but whoever pulled the image keeps it.";
                    for (int i = 1; i <= 200; i++) card.Lines.Add(new ReleaseApprovalLine { Ordinal = 100 + i, Kind = ReleaseApprovalLineKindEnum.Breaking, Label = "Remove the old way to read invoice number " + i + " that other repositories may still call", Reference = "4b825dc642cb" });
                    for (int i = 1; i <= 6; i++) card.Lines.Add(new ReleaseApprovalLine { Ordinal = 400 + i, Kind = ReleaseApprovalLineKindEnum.Package, Label = "Billing.Settlement.Reporting.Exports.Part" + i, Detail = "NuGet, the internal registry of the billing platform" });
                    ReleaseApprovalDialogs dialogs = new ReleaseApprovalDialogs(host.Tui.Context);
                    FormModal form = dialogs.Approve(card);
                    host.Pump();
                    string first = TuiUxCaptureSuite.Save(host, "many-" + width + "-approve");
                    TuiCase.Contains(first, "cannot be called back", "what cannot be undone is seen before any field");
                    form.Form.Scope.Focus(TuiOutsideFixtures.Field<Armada.Tui.Widgets.InputField>(form, "Type the version"));
                    host.Pump();
                    TuiCase.Contains(TuiUxCaptureSuite.Save(host, "many-" + width + "-approve-end"), "Type the version", "the field is reached");
                    host.Press("esc");
                    while (host.App.Modals.Top != null) host.Press("y");
                    dialogs.Show(card);
                    host.Pump();
                    TuiUxCaptureSuite.Save(host, "many-" + width + "-card");
                }));
            }

            cases.Add(TuiCase.Sync(Suite, "spoken_translated", "What these screens say by value is in every catalog locale", () =>
            {
                string path = System.IO.Path.Combine(Test.Shared.Infrastructure.ApiSurface.ApiSurfaceFiles.FindRepositoryRoot(), "src", "Armada.Core", "Resources", "i18n", "armada.json");
                I18nCatalog catalog = ArmadaJson.Deserialize<I18nCatalog>(System.IO.File.ReadAllText(path)) ?? throw new AssertionException("catalog");
                List<string> missing = catalog.Locales.SelectMany(l => Spoken().Where(w => String.IsNullOrWhiteSpace(l.Value.Phrases?.GetValueOrDefault(w) ?? l.Value.Terms?.GetValueOrDefault(w))).Select(w => l.Key + ": " + w)).ToList();
                if (missing.Count > 0) throw new AssertionException("untranslated: " + String.Join("; ", missing));
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI publishing UX", cases: cases);
        }

        private static void Dialogs(TuiTestHost host, string suffix)
        {
            TuiContext context = host.Tui.Context;
            ReleaseRunDialogs runs = new ReleaseRunDialogs(context);
            ReleaseApprovalDialogs approvals = new ReleaseApprovalDialogs(context);
            SecretGrantDialogs grants = new SecretGrantDialogs(context);
            PublishingNames names = new PublishingNames();
            names.Vessels["vsl_lib"] = "Billing.Core";
            names.Registries["reg_nuget"] = "nuget.org";
            Dictionary<string, Action> dialogs = new Dictionary<string, Action>
            {
                { "approve", () => approvals.Approve(TuiPublishingFixtures.Approval()) },
                { "withdrawal", () => approvals.Approve(TuiPublishingFixtures.Approval(true)) },
                { "reject", () => approvals.Reject(TuiPublishingFixtures.Approval()) },
                { "card", () => approvals.Show(TuiPublishingFixtures.Approval()) },
                { "plan", () => context.Modals.Show(new ReleasePlanModal(context, "Billing.Core", TuiPublishingFixtures.Preview(), () => { })) },
                { "start", () => runs.Start("vsl_lib", "Billing.Core", TuiPublishingFixtures.Preview()) },
                { "retry", () => runs.Retry(TuiPublishingFixtures.Stopped()) },
                { "accept", () => runs.Accept(TuiPublishingFixtures.Stopped()) },
                { "cancel", () => runs.Cancel(TuiPublishingFixtures.Building()) },
                { "withdraw", () => runs.Withdraw(TuiPublishingFixtures.Shipped()) },
                { "settle", () => runs.Settle(TuiPublishingFixtures.Dependents()) },
                { "audit", () => runs.Audit(TuiPublishingFixtures.ShippedId) },
                { "posts", () => runs.Posts(TuiPublishingFixtures.ShippedId) },
                { "grant", () => grants.Open("sec_key", "emp_open") },
                { "grant-show", () => grants.Show(TuiPublishingFixtures.Grants()[0], names) },
                { "grant-take", () => grants.TakeBack(TuiPublishingFixtures.Grants()[0]) },
                { "registry", () => new RegistryDialogs(context).Open(TuiPublishingFixtures.Registries()[0]) },
                { "registry-package", () => new RegistryDialogs(context).Package(TuiPublishingFixtures.Registries()[0], null, names.Vessels) },
                { "registry-remove", () => new RegistryDialogs(context).Remove(TuiPublishingFixtures.Registries()[0], () => { }) },
                { "registry-probe", () => new RegistryDialogs(context).Probe(TuiPublishingFixtures.Registries()[0]) },
                { "secret-new", () => new SecretDialogs(context).Create(null) },
                { "secret-show", () => new SecretDialogs(context).Show(TuiPublishingFixtures.Secrets()[0], true) },
                { "secret-far", () => new SecretDialogs(context).Show(TuiPublishingFixtures.Secrets()[1], true) },
                { "settings", () => new VesselPublishingDialogs(context).Open("vsl_lib", "Billing.Core") },
                { "tools", () => ToolchainsDialog.Show(context) }
            };
            foreach (KeyValuePair<string, Action> dialog in dialogs)
            {
                dialog.Value();
                host.SettleRequests();
                AssertTrue(host.App.Modals.Top != null, dialog.Key + " opens\n" + host.Screen());
                TuiUxCaptureSuite.Save(host, suffix + "-dialog-" + dialog.Key);
                for (int i = 0; i < 4 && host.App.Modals.Top != null; i++) host.Press("esc");
                AssertNull(host.App.Modals.Top, dialog.Key + " closes");
            }
        }

        private static string Name(string page)
        {
            return Regex.Replace(page.Replace("rel_01k9x2m4n6p8q0r2s4t6v8w", "r", StringComparison.Ordinal), "[^a-z0-9]+", "-");
        }

        // Read from the enums, so that a new value is caught.
        private static IEnumerable<string> Spoken()
        {
            List<string> words = new List<string>();
            foreach (ReleaseStageEnum stage in Enum.GetValues<ReleaseStageEnum>())
            {
                words.Add(PublishingText.Stage(stage));
                foreach (ReleaseRunStateEnum state in Enum.GetValues<ReleaseRunStateEnum>()) words.Add(PublishingText.StageState(new ReleaseRun { Stage = ReleaseStageEnum.Publish, State = state }, stage, out _));
            }

            foreach (ReleaseRunStateEnum state in Enum.GetValues<ReleaseRunStateEnum>()) words.Add(PublishingText.RunState(state));
            foreach (PublishIntentStateEnum state in Enum.GetValues<PublishIntentStateEnum>()) words.Add(PublishingText.Intent(state));
            foreach (RegistryVersionStateEnum state in Enum.GetValues<RegistryVersionStateEnum>()) words.Add(PublishingText.Answer(state));
            foreach (ReleaseConditionEnum condition in Enum.GetValues<ReleaseConditionEnum>()) words.Add(PublishingText.Condition(condition));
            foreach (ReleaseApprovalLineKindEnum kind in Enum.GetValues<ReleaseApprovalLineKindEnum>()) words.Add(PublishingText.Lines(kind));
            foreach (VersionBumpEnum bump in Enum.GetValues<VersionBumpEnum>()) words.Add(PublishingText.Bump(bump));
            foreach (PropagationTargetStateEnum state in Enum.GetValues<PropagationTargetStateEnum>())
                foreach (PropagationHoldReasonEnum? hold in Enum.GetValues<PropagationHoldReasonEnum>().Select(h => (PropagationHoldReasonEnum?)h).Append(null)) words.Add(PublishingText.Dependent(new PropagationTarget { State = state, HoldReason = hold }, out _));
            foreach (RegistryKindEnum kind in Enum.GetValues<RegistryKindEnum>()) words.Add(RegistryKindRules.For(kind).Permanence);
            foreach (SecretGrantStateEnum state in Enum.GetValues<SecretGrantStateEnum>()) words.Add(SecretText.State(state));
            foreach (SecretDeliveryModeEnum mode in Enum.GetValues<SecretDeliveryModeEnum>()) words.Add(SecretText.Delivery(mode));
            foreach (string kind in new[] { InboxItemKinds.ReleaseApproval, InboxItemKinds.KeyExpiry, InboxItemKinds.PropagationLeft })
            {
                words.Add(PublishingInbox.Label(kind)!);
                words.AddRange(PublishingInbox.Keys(new InboxItem { Kind = kind, RegistryKey = TuiPublishingFixtures.Key() }).Select(k => k.Value));
            }

            return words.Where(w => w.Length > 0).Distinct();
        }
    }
}
