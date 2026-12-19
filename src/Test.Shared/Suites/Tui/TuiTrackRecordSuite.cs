namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using Armada.Client.Models;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens;
    using Armada.Tui.Screens.Admin;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui.ActivitySystem;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The track record of an employee, the measurement that fills it and the minimum for reviewers in the TUI (AG-7.15).
    /// </summary>
    public sealed class TuiTrackRecordSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.TrackRecord";
        private const string Page = "/employees/emp_judge?tab=track-record";
        private const string Runs = "/api/v1/battery/reviewer-runs";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            foreach (int[] size in new[] { new[] { 80, 24 }, new[] { 120, 40 } })
            {
                string suffix = size[0] + "x" + size[1];
                cases.Add(TuiCase.Sync(Suite, "record_" + suffix, "Rates come with counts and a range, missing ones in words, at " + suffix, () =>
                {
                    using TuiTestHost host = TuiEntityFixtures.Open(TuiTrackRecordFixtures.Server(TuiTrackRecordFixtures.Record()), Page, size[0], size[1]);
                    AssertTrue(host.WaitForText("80% to 100%"), "record\n" + host.Screen());
                    host.SettleRequests();
                    string frame = Words(TuiUxCaptureSuite.Save(host, "track-record-" + suffix));
                    TuiCase.Contains(frame, "15 of 15, too few to be sure", "counts");
                    TuiCase.Contains(frame, "Not measured", "no clean change answered");
                    TuiCase.Contains(frame, "Ada, gpt-6.1", "captain and model");
                    TuiCase.Contains(frame, "Earlier definition", "definition");
                    if (size[1] < 40) return;
                    TuiCase.Contains(frame, "93% (140 of 150, likely 88% to 96%)", "findings");
                    TuiCase.Contains(frame, "Not settled yet: 1.", "unsettled");
                }));

                cases.Add(TuiCase.Sync(Suite, "measure_" + suffix, "M asks for the captain and the runs, shows what runs, and starts only on a yes, at " + suffix, () =>
                {
                    StubHttpHandler stub = TuiTrackRecordFixtures.Server(TuiTrackRecordFixtures.Nothing());
                    using TuiTestHost host = TuiEntityFixtures.Open(stub, Page, size[0], size[1]);
                    AssertTrue(host.WaitForText("Nobody has measured yet"), "nothing measured\n" + host.Screen());
                    TuiUxCaptureSuite.Save(host, "track-record-empty-" + suffix);
                    host.Press("M");
                    FormModal form = TuiOutsideFixtures.Form(host);
                    host.Pump();
                    TuiUxCaptureSuite.Save(host, "track-record-measure-" + suffix);
                    InputField runs = TuiOutsideFixtures.Field<InputField>(form, "Runs of each change");
                    AssertEqual("3", runs.Value);
                    runs.Value = "11";
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => !String.IsNullOrEmpty(form.Error)), "too many runs");
                    AssertEqual(0, stub.CountFor("POST", Runs), "nothing asked");
                    runs.Value = "3";
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => host.App.Modals.Top is ConfirmDialog), "what runs\n" + host.Screen());
                    host.Pump();
                    string frame = Words(TuiUxCaptureSuite.Save(host, "track-record-plan-" + suffix));
                    TuiCase.Contains(frame, "Judge, Ada: About 1.2M tokens", "run");
                    TuiCase.Contains(frame, "Reviews in all: 48.", "reviews");
                    AssertTrue(stub.Last("POST", Runs).BodyAs<ReviewerBatteryRequest>().Preview, "only a preview so far");
                    host.Press("y");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", Runs) == 2), "started");
                    ReviewerBatteryRequest sent = stub.Last("POST", Runs).BodyAs<ReviewerBatteryRequest>();
                    AssertFalse(sent.Preview);
                    AssertTrue(sent.CreateFixtureVessel);
                    AssertEqual("emp_judge", sent.Employees.Single());
                    AssertTrue(TuiToasts.WaitForSuccess(host, "The measurement is queued. Its results come to the track record as the reviews finish."), "toast");
                }));
            }

            cases.Add(TuiCase.Sync(Suite, "regular_person_reads", "A person who is no administrator reads the record and is offered no measurement", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(TuiTrackRecordFixtures.Server(TuiTrackRecordFixtures.Nothing(), true), Page, 120, 40);
                AssertTrue(host.WaitForText("Nobody has measured yet"), host.Screen());
                AssertFalse(host.Screen().Contains("Measure it", StringComparison.Ordinal), host.Screen());
            }));

            cases.Add(TuiCase.Sync(Suite, "battery_runs_measures_all", "Battery Runs measures every reviewer", () =>
            {
                StubHttpHandler stub = TuiTrackRecordFixtures.Server(TuiTrackRecordFixtures.Nothing());
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/captains?tab=battery-runs", 120, 40);
                AssertTrue(host.WaitForText("Measure the reviewers"), host.Screen());
                host.SettleRequests();
                host.Press("M");
                TuiOutsideFixtures.Form(host);
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => stub.CountFor("POST", Runs) == 1), "preview");
                AssertEqual(0, stub.Last("POST", Runs).BodyAs<ReviewerBatteryRequest>().Employees.Count);
            }));

            cases.Add(TuiCase.Sync(Suite, "minimum_is_not_set_until_a_person_sets_it", "The minimum for reviewers reads as not set, refuses a bad percent and saves every tier", () =>
            {
                StubHttpHandler stub = TuiServerSettingsSuite.Stub();
                string settings = TuiServerSettingsSuite.SettingsJson(null, false);
                string with = settings.Substring(0, settings.Length - 1) + ",\"Verification\":{\"MinDetectionRate\":{\"Economy\":null,\"Standard\":0.7,\"Premium\":null}}}";
                stub.Json("GET", "/api/v1/settings", with);
                stub.On("PUT", "/api/v1/settings", body => StubHttpHandler.Response(HttpStatusCode.OK, with));
                using TuiTestHost host = TuiCase.SignedIn(120, 40, "/server?tab=server", stub);
                ServerSettingsScreen? screen = null;
                AssertTrue(host.PumpUntil(() =>
                {
                    ScreenBase? top = host.Tui.Shell.Screen;
                    screen = (top is HubScreen hub ? hub.Content : top) as ServerSettingsScreen;
                    return screen?.Settings != null;
                }, 5000), "settings");
                AssertEqual("", screen!.MinimumPremium.Value);
                AssertEqual("Not set", screen.MinimumPremium.Placeholder);
                AssertEqual("70", screen.MinimumStandard.Value);
                screen.MinimumPremium.Value = "120";
                AssertNotNull(screen.MinimumPremium.FieldError, "out of range");
                screen.MinimumPremium.Value = "80";
                screen.Form.Scope.Focus(screen.MinimumPremium);
                host.Pump();
                TuiUxCaptureSuite.Save(host, "minimum-for-reviewers-120x40");
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => stub.CountFor("PUT", "/api/v1/settings") == 1), "saved");
                SettingsData sent = stub.Last("PUT", "/api/v1/settings").BodyAs<SettingsData>();
                AssertEqual((double?)0.8, sent.Verification!.MinDetectionRate.Premium);
                AssertEqual((double?)0.7, sent.Verification.MinDetectionRate.Standard);
                AssertNull(sent.Verification.MinDetectionRate.Economy);
                AssertNull(sent.Weathertop, "only this group");
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI track record", cases: cases);
        }

        // The frame as running text, without borders and line breaks.
        private static string Words(string frame)
        {
            return String.Join(" ", frame.Split(new[] { ' ', '\n', '\r', (char)0x2502, (char)0x2503 }, StringSplitOptions.RemoveEmptyEntries));
        }
    }
}
