namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Admin;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Vault and A2A tabs of Settings (AG-4.27): secrets without values, a value after a reason and for a short time, and the keys that sign Agent Cards.
    /// </summary>
    public sealed class TuiVaultSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Vault";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "list_never_shows_values", "The list shows name, kind and who wrote it, and the details which tokens may show it and who saw it", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/server?tab=vault");
                AssertTrue(host.WaitForText("partner-token"), "listed\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "admin@armada", "who wrote it");
                host.Press("enter");
                AssertTrue(host.WaitForText("Tokens that may show it"), "details\n" + host.Screen());
                string frame = host.Screen();
                TuiCase.Contains(frame, "Deploy bot", "the token by name");
                TuiCase.Contains(frame, "Moving the partner to a new host", "who saw it and why");
                TuiCase.NotContains(frame, "Another thing", "only this secret");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/secrets/sec_1/reveal"), "no value read");
            }));

            cases.Add(TuiCase.Sync(Suite, "reveal_after_a_reason", "A value is shown only after a reason, with who saw it before, and closes by itself", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/server?tab=vault");
                AssertTrue(host.WaitForText("partner-token"), "listed");
                TuiEntityFixtures.Screen<VaultScreen>(host).Secrets.Reveals.ShownFor = TimeSpan.FromMilliseconds(600);
                host.Press("v");
                FormModal form = TuiOutsideFixtures.Form(host);
                host.Press("enter");
                AssertTrue(host.PumpUntil(() => form.Error == "A reason is required."), "a reason first");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/secrets/sec_1/reveal"), "not read");
                TuiOutsideFixtures.Field<InputField>(form, "Reason").Value = "Setting up the new host";
                host.Press("enter");
                AssertTrue(host.WaitForText("value-of-the-secret"), "the value\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "Moving the partner to a new host", "who saw it before");
                TuiCase.Contains(stub.Last("POST", "/api/v1/secrets/sec_1/reveal").Body, "Setting up the new host", "the reason sent");
                AssertTrue(host.PumpUntil(() => !host.Screen().Contains("value-of-the-secret", StringComparison.Ordinal)), "gone by itself");
            }));

            cases.Add(TuiCase.Sync(Suite, "reveal_refused", "A refused reveal stays on the form with the reason", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                stub.Json("POST", "/api/v1/secrets/sec_1/reveal", "{\"Error\":\"Forbidden\",\"Message\":\"Keys are never shown.\"}", HttpStatusCode.Forbidden);
                using TuiTestHost host = TuiCase.SignedIn(140, 44, "/organization?tab=peers", stub);
                FormModal form = new SecretDialogs(host.Tui.Context).Reveal(TuiOutsideFixtures.Secret());
                host.Pump();
                TuiOutsideFixtures.Field<InputField>(form, "Reason").Value = "Checking";
                form.RunSubmit();
                AssertTrue(host.WaitForText("Keys are never shown."), "why\n" + host.Screen());
                AssertTrue(host.App.Modals.Top is FormModal, "still asking");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "store_replace_delete", "Storing and replacing mask the value; deleting asks first", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/server?tab=vault");
                AssertTrue(host.WaitForText("partner-token"), "listed");
                host.Press("n");
                FormModal form = TuiOutsideFixtures.Form(host);
                TuiOutsideFixtures.Field<InputField>(form, "Name").Value = "two words";
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Enter a name of letters, digits, dots, dashes and underscores."), "name");
                TuiOutsideFixtures.Field<InputField>(form, "Name").Value = "second-token";
                TuiOutsideFixtures.Field<InputField>(form, "Value").Value = "typed-in-value";
                host.Pump();
                TuiCase.NotContains(host.Screen(), "typed-in-value", "masked");
                host.Press("ctrl+s");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/secrets") == 1, "stored");
                AssertEqual("typed-in-value", stub.LastBody<SecretWriteRequest>("POST", "/api/v1/secrets").Value, "value");
                AssertTrue(host.PumpUntil(() => host.App.Modals.Top == null), "form closed");
                host.Press("e");
                form = TuiOutsideFixtures.Form(host);
                TuiOutsideFixtures.Field<InputField>(form, "New value").Value = "next-value";
                host.Press("ctrl+s");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("PUT", "/api/v1/secrets/sec_1") == 1, "replaced");
                AssertNull(stub.LastBody<SecretWriteRequest>("PUT", "/api/v1/secrets/sec_1").Name, "nothing but the value changes");
                AssertTrue(host.PumpUntil(() => host.App.Modals.Top == null), "form closed");
                host.SettleRequests();
                host.Press("del");
                AssertTrue(host.WaitForText("Delete this secret?"), "asked\n" + host.Screen());
                AssertEqual(0, stub.CountFor("DELETE", "/api/v1/secrets/sec_1"), "nothing yet");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("DELETE", "/api/v1/secrets/sec_1") == 1, "deleted");
            }));

            cases.Add(TuiCase.Sync(Suite, "administrators_only", "Somebody who administers nothing sees the names and is offered no value and no change; the A2A tab is not theirs", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server(true);
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/server?tab=vault");
                AssertTrue(host.WaitForText("partner-token"), "listed\n" + host.Screen());
                foreach (string key in new[] { "v", "e", "n", "del" })
                {
                    host.Press(key);
                    host.SettleRequests();
                    AssertNull(host.App.Modals.Top, key + " does nothing");
                }

                host.Press("enter");
                AssertTrue(host.WaitForText("Value written by"), "details\n" + host.Screen());
                TuiCase.NotContains(host.Screen(), "Tokens that may show it", "what the server withholds is not shown as none");
                TuiCase.NotContains(host.Screen(), " A2A ", "no A2A tab");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/reveals/enumerate"), "the list of reveals is not asked for");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "reveals_name_secrets", "The list of reveals names a secret as a secret", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(TuiOutsideFixtures.Server(), "/server?tab=vault");
                AssertTrue(host.WaitForText("partner-token"), "listed");
                TuiEntityFixtures.Screen<VaultScreen>(host).ShowReveals();
                AssertTrue(host.WaitForText("Another thing"), "listed\n" + host.Screen());
                TuiCase.Contains(host.Screen().Split('\n').First(l => l.Contains("Moving the partner", StringComparison.Ordinal)), "partner-token", "by name");
                TuiCase.Contains(host.Screen(), "Token crd_9", "another kind");
            }));

            cases.Add(TuiCase.Sync(Suite, "signing_keys", "The A2A tab lists the keys in words and makes a new one after a confirmation", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/server?tab=a2a");
                AssertTrue(host.WaitForText("Signs new cards"), "listed\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "Still verifies older cards", "the one before");
                AssertEqual(2, TuiEntityFixtures.Screen<A2AScreen>(host).Grid.Rows.Count, "keys");
                host.Press("r");
                AssertTrue(host.WaitForText("Make a new signing key?"), "asked\n" + host.Screen());
                AssertEqual(0, stub.CountFor("POST", "/api/v1/a2a/signing-keys/rotate"), "nothing yet");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/a2a/signing-keys/rotate") == 1, "made");
                AssertTrue(TuiToasts.WaitForSuccess(host, "New cards are signed with the new key."), "said");
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI vault and signing keys", cases: cases);
        }
    }
}
