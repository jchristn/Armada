namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client contract against a live server for employee inboxes and desks (AG-5.3, AG-5.4), reports (AG-5.10),
    /// notification endpoints (AG-5.11) and delivery preferences (AG-5.12).
    /// </summary>
    public sealed class ClientContractDeskSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.ContractDesk";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                ClientContract.Case(Suite, this, "inbox_desk_reports", "A person reads an employee's inbox and desk, and lists and reads its reports", DeskAsync),
                ClientContract.Case(Suite, this, "notification_endpoints", "A tenant admin lists events, adds, changes, tests, lists deliveries and removes an endpoint", EndpointsAsync),
                ClientContract.Case(Suite, this, "delivery_preferences", "A person reads and sets delivery preferences", PreferencesAsync)
            };
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: inboxes, desks, reports and notifications", cases: cases);
        }

        private static async Task DeskAsync(ArmadaClient c, E2EServerFixture fx)
        {
            Employee employee = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Desk " + ClientContract.Suffix() }))!;
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            EmployeeInboxItem filed = new EmployeeInboxItem { TenantId = employee.TenantId ?? String.Empty, EmployeeId = employee.Id, Kind = InboxItemKindEnum.Assignment, Body = "Contract work" };
            AssertTrue(await fx.Server.Database.EmployeeInbox.TryCreateAsync(filed), "filed");
            Report report = await new ReportService(fx.Server.Database, logging).FileAsync(employee, new ReportFiling { Title = "Contract status", Body = "On track.", Health = ReportHealthEnum.Healthy }, null, null);

            EnumerationResult<EmployeeInboxItem> inbox = (await c.EmployeeInbox.EnumerateAsync(employee.Id, new EmployeeInboxEnumerateRequest { MaxResults = 5 }))!;
            AssertEqual(filed.Id, inbox.Objects.Single().Id, "the filed item");
            Desk desk = (await c.EmployeeInbox.GetDeskAsync(employee.Name))!;
            AssertEqual(employee.Id, desk.EmployeeId, "a desk by name");
            await ClientContract.ExpectErrorAsync(() => c.EmployeeInbox.GetDeskAsync("emp_missing"), "unknown", 404, 404);

            EnumerationResult<Report> reports = (await c.Reports.EnumerateAsync(new ReportEnumerateRequest { EmployeeId = employee.Id, MaxResults = 5 }))!;
            AssertEqual(report.Id, reports.Objects.Single().Id, "filtered by employee");
            Report read = (await c.Reports.GetAsync(report.Id))!;
            AssertEqual("Contract status", read.Title);
            AssertEqual(ReportHealthEnum.Healthy, read.Health);
            await ClientContract.ExpectErrorAsync(() => c.Reports.GetAsync("rpt_missing"), "unknown", 404, 404);
        }

        private static async Task EndpointsAsync(ArmadaClient c, E2EServerFixture fx)
        {
            List<NotificationEventDefinition> events = (await c.NotificationEndpoints.ListEventsAsync())!;
            AssertTrue(events.Any(e => e.Name == NotificationEventCatalog.FreezePlaced), "the catalog");
            using NotificationListener listener = new NotificationListener();
            OutboundAllowedNetworksRequest allow = new OutboundAllowedNetworksRequest { Networks = new List<OutboundAllowedNetworkEntry>() };
            allow.Networks.Add(new OutboundAllowedNetworkEntry { Network = "127.0.0.1/32", Reason = "contract listener" });
            await c.Secrets.SetAllowedNetworksAsync(allow);
            try
            {
                await ClientContract.ExpectErrorAsync(() => c.NotificationEndpoints.CreateAsync(new NotificationEndpointRequest { Name = "x", Url = listener.Url, Events = new List<string> { "no.such" } }), "an unknown event", 400, 400);
                NotificationEndpointWriteResult created = (await c.NotificationEndpoints.CreateAsync(new NotificationEndpointRequest { Name = "contract-" + ClientContract.Suffix(), Url = listener.Url, Events = new List<string> { "*" } }))!;
                AssertStartsWith("nep_", created.Endpoint.Id, "id prefix");
                AssertStartsWith(NotificationSigner.SecretPrefix, created.SigningSecret!, "the secret, once");
                AssertTrue((await c.NotificationEndpoints.EnumerateAsync())!.Objects.Any(e => e.Id == created.Endpoint.Id), "listed");
                AssertEqual(created.Endpoint.Name, (await c.NotificationEndpoints.GetAsync(created.Endpoint.Id))!.Name);
                NotificationEndpointWriteResult changed = (await c.NotificationEndpoints.UpdateAsync(created.Endpoint.Id, new NotificationEndpointRequest { CooldownSeconds = 30 }))!;
                AssertEqual(30, changed.Endpoint.CooldownSeconds);
                AssertNull(changed.SigningSecret, "no new secret without rotation");

                NotificationTestResult test = (await c.NotificationEndpoints.TestAsync(created.Endpoint.Id))!;
                AssertTrue(test.Delivered, "the listener answered: " + test.Delivery.Error);
                NotificationRequest request = listener.Requests.Single();
                AssertTrue(NotificationSigner.Verify(created.SigningSecret!, request.Signature, request.Body, System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()), "signed");
                EnumerationResult<NotificationDelivery> log = (await c.NotificationEndpoints.EnumerateDeliveriesAsync(created.Endpoint.Id, new NotificationDeliveryQuery { MaxResults = 5 }))!;
                AssertEqual(test.Delivery.Id, log.Objects.Single().Id, "the test is logged");

                await c.NotificationEndpoints.DeleteAsync(created.Endpoint.Id);
                await ClientContract.ExpectErrorAsync(() => c.NotificationEndpoints.GetAsync(created.Endpoint.Id), "deleted", 404, 404);
            }
            finally
            {
                await c.Secrets.SetAllowedNetworksAsync(new OutboundAllowedNetworksRequest { Networks = new List<OutboundAllowedNetworkEntry>() });
            }
        }

        private static async Task PreferencesAsync(ArmadaClient c, E2EServerFixture fx)
        {
            DeliveryPreferences before = (await c.Inbox.GetPreferencesAsync())!;
            AssertEqual(3, before.Tiers.Count, "every tier");
            DeliveryPreferences set = (await c.Inbox.SetPreferencesAsync(new DeliveryPreferences
            {
                Tiers = new List<DeliveryTierPreference> { new DeliveryTierPreference { Tier = InboxTierEnum.Notice, Mode = DeliveryModeEnum.PushNow } },
                QuietHours = new QuietHours { TimeZone = "UTC", Start = "22:00", End = "07:00" }
            }))!;
            AssertEqual(DeliveryModeEnum.PushNow, set.Tiers.Single(t => t.Tier == InboxTierEnum.Notice).Mode);
            AssertEqual("22:00", (await c.Inbox.GetPreferencesAsync())!.QuietHours!.Start);
            await ClientContract.ExpectErrorAsync(() => c.Inbox.SetPreferencesAsync(new DeliveryPreferences { QuietHours = new QuietHours { TimeZone = "Nowhere/Never" } }), "an unknown time zone", 400, 400);
            await c.Inbox.SetPreferencesAsync(new DeliveryPreferences());
        }
    }
}
