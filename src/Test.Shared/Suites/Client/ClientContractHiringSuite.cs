namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client contract for hiring and employee templates (AG-3.21).
    /// </summary>
    public sealed class ClientContractHiringSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.ContractHiring";
        private const int LiveTimeoutMs = 60000;
        private readonly StubCaptainBehavior _Behavior = new StubCaptainBehavior();

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                ClientContract.Case(Suite, this, "hire_from_the_library", "A library role is added, read, previewed as a hire and hired; templates are written, changed and removed", HireAsync),
                ClientContract.Case(Suite, this, "hire_requests", "A captain's hire in a conversation waits as a hire request that is read, approved with an edit, and denied", RequestsAsync, fx => StubCaptainRuntime.Install(fx.Server, _Behavior))
            };
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: hiring and templates", cases: cases);
        }

        private static async Task HireAsync(ArmadaClient c, E2EServerFixture fx)
        {
            string suffix = ClientContract.Suffix();
            EnumerationResult<EmployeeTemplateLibraryEntry> library = (await c.EmployeeTemplates.EnumerateLibraryAsync(new PagedQuery { MaxResults = 50 }))!;
            AssertEqual(31L, library.TotalRecords, "the library");
            AssertContains("---", (await c.EmployeeTemplates.GetLibraryEntryAsync("data-analyst"))!.Markdown!, "the file");

            EmployeeTemplate? added = (await c.EmployeeTemplates.EnumerateAsync(new EmployeeTemplateEnumerateRequest { Source = EmployeeTemplateSourceEnum.Library, MaxResults = 100 }))!.Objects.FirstOrDefault(t => t.LibraryName == "data-analyst");
            added ??= await c.EmployeeTemplates.ImportAsync(new EmployeeTemplateImportRequest { LibraryName = "data-analyst" });
            AssertStartsWith("etp_", added!.Id, "id prefix");
            AssertEqual(added.Id, (await c.EmployeeTemplates.GetAsync(added.Id))!.Id);

            HireRequest hire = new HireRequest { Name = "Analyst " + suffix, TemplateId = added.Id };
            HirePreview preview = (await c.Hiring.PreviewAsync(hire))!;
            AssertEqual(HireOutcomeEnum.Hired, preview.Outcome);
            AssertEqual(added.Title, preview.Employee.Title, "from the template");
            HireResult hired = (await c.Hiring.HireAsync(hire))!;
            AssertEqual(HireOutcomeEnum.Hired, hired.Outcome);
            AssertStartsWith("emp_", hired.Employee!.Id, "employee");
            AssertNotNull((await c.Hiring.EnumerateRequestsAsync())!, "hire requests list");

            EmployeeTemplate written = (await c.EmployeeTemplates.CreateAsync(new EmployeeTemplateRequest { Name = "contract-" + suffix, Title = "Contract", Duties = new List<DutyEnum> { DutyEnum.Build } }))!;
            AssertEqual("Contract two", (await c.EmployeeTemplates.UpdateAsync(written.Id, new EmployeeTemplateRequest { Title = "Contract two" }))!.Title);
            AssertEqual(written.Id, (await c.EmployeeTemplates.DeleteAsync(written.Id))!.Id);
            await c.Employees.RetireAsync(hired.Employee.Id);
        }

        private async Task RequestsAsync(ArmadaClient c, E2EServerFixture fx)
        {
            string suffix = ClientContract.Suffix();
            Captain captain = await LiveServerSetup.CreateCaptainAsync(c, "contract-hire");
            _Behavior.OnTurn = async turn =>
            {
                if (!turn.Prompt.Contains("HIRE-NOW", StringComparison.Ordinal)) return "Noted.";
                await turn.CallToolAsync("hire_employee", JsonSerializer.Serialize(new Dictionary<string, string> { ["name"] = "Asked " + Guid.NewGuid().ToString("N").Substring(0, 8), ["templateId"] = "etp_builtin_test" })).ConfigureAwait(false);
                return "Asked.";
            };
            Conversation thread = (await c.Conversations.CreateAsync(new ConversationCreateRequest { Title = "Contract hire " + suffix, CaptainId = captain.Id }))!;

            HireRequestRecord toApprove = await AskAsync(c, thread.Id);
            AssertEqual(toApprove.Id, (await c.Hiring.GetRequestAsync(toApprove.Id))!.Id, "read");
            AssertEqual(ProposalStatusEnum.Pending, toApprove.Status);
            HireRequest edited = toApprove.Hire;
            edited.Name = "Approved " + suffix;
            HireRequestRecord approved = (await c.Hiring.ApproveRequestAsync(toApprove.Id, new HireRequestAnswer { Hire = edited, Reason = "Yes" }))!;
            AssertTrue(approved.Status == ProposalStatusEnum.Executed || approved.Status == ProposalStatusEnum.Approved, "approved: " + approved.Status + " " + approved.ResultText);
            Employee? hired = await c.Employees.GetByNameAsync("Approved " + suffix);
            AssertNotNull(hired, "hired under the edited name");

            HireRequestRecord toDeny = await AskAsync(c, thread.Id);
            AssertEqual(ProposalStatusEnum.Rejected, (await c.Hiring.DenyRequestAsync(toDeny.Id, "Not now"))!.Status, "denied");
            await c.Employees.RetireAsync(hired!.Id);
        }

        private static async Task<HireRequestRecord> AskAsync(ArmadaClient c, string conversationId)
        {
            List<string> before = (await c.Hiring.EnumerateRequestsAsync(new HireRequestEnumerateRequest { Status = ProposalStatusEnum.Pending, MaxResults = 1000 }))!.Objects.Select(p => p.Id).ToList();
            bool sent = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                try
                {
                    await c.Conversations.SendMessageAsync(conversationId, "Please HIRE-NOW");
                    return true;
                }
                catch (ArmadaApiException ex) when (ex.StatusCode == 409)
                {
                    return false;
                }
            }, LiveTimeoutMs);
            AssertTrue(sent, "the conversation took the message");
            HireRequestRecord? found = null;
            AssertTrue(await LiveServerSetup.WaitUntilAsync(async () =>
            {
                found = (await c.Hiring.EnumerateRequestsAsync(new HireRequestEnumerateRequest { Status = ProposalStatusEnum.Pending, MaxResults = 1000 }))!.Objects.FirstOrDefault(p => !before.Contains(p.Id));
                return found != null;
            }, LiveTimeoutMs), "a hire request");
            return found!;
        }
    }
}
