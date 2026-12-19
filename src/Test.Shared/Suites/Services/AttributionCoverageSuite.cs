namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.E2E;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Attribution, complete (AG-9.1): an organization on the scripted captain does every kind of work that needs no second
    /// Admiral, and every row it writes says who did it, under whom, for what and on which login, or has a declared reason why not.
    /// </summary>
    public sealed class AttributionCoverageSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.AttributionCoverage";

        // Tables whose rows need a story of their own. Each of those suites ends with the same check.
        private static readonly Dictionary<string, string> _Elsewhere = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["disputes"] = "E2E.FeedbackLoop", ["harbor_jobs"] = "Services.Attribution", ["plan_slices"] = "E2E.ParallelSlices", ["secret_uses"] = "E2E.PublishStage", ["trigger_fires"] = "E2E.WakeStory"
        };

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Attribution of every kind of work", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "organization", "An organization that does every kind of work leaves no row without its attribution or a declared reason", async (CancellationToken token) =>
                {
                    using ScriptedAdmiral admiral = await ScriptedAdmiral.StartAsync("attribution").ConfigureAwait(false);
                    admiral.LoginId = (await admiral.Server.Server!.Components.Database.RuntimeLogins.CreateAsync(new RuntimeLogin { TenantId = Constants.DefaultTenantId, Name = "Seat", Runtime = AgentRuntimeEnum.ClaudeCode, Mode = RuntimeLoginModeEnum.HostDefault, Status = RuntimeLoginStatusEnum.SignedIn }).ConfigureAwait(false)).Id;
                    await WorkAsync(admiral, await AdversarialStage.SetAsync(admiral).ConfigureAwait(false)).ConfigureAwait(false);
                }, tags: new[] { TestTags.Positive })
            });
        }

        private static async Task WorkAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            Employee lead = await stage.HireAsync("Lead", stage.Executive, DutyEnum.Manage).ConfigureAwait(false);
            admiral.Organization.Play(lead.Name, run => run.Prompt.Contains("How is it going?", StringComparison.Ordinal)
                ? new ScriptedCaptainScript().Call("escalate", new { question = "Which port do I take?" }).Say("I asked.")
                : new ScriptedCaptainScript().Say("Port 8080."));
            stage.Manager = run =>
            {
                if (run.Prompt.Contains("Keep the port open", StringComparison.Ordinal)) return new ScriptedCaptainScript().Call("armada_submit_wake_outcome", new { outcome = "Acted", summary = "It is open" }).Say("Done.");
                return Regex.Match(run.Prompt, "esc_[A-Za-z0-9_]+") is { Success: true } id ? new ScriptedCaptainScript().Call("answer_escalation", new { escalationId = id.Value, answer = "Use 8080." }).Say("Answered.") : null;
            };
            int reviews = 0;
            Voyage voyage = await stage.ReviewedWorkAsync(run =>
            {
                List<string> open = Regex.Matches(AdversarialOrganizationSuite.Instructions(run), "- (fnd_[A-Za-z0-9_]+) \\(").Select(m => m.Groups[1].Value).Distinct().ToList();
                ScriptedCaptainScript script = new ScriptedCaptainScript().CommitFile("body.txt", "Try " + Guid.NewGuid().ToString("N") + "\n");
                return open.Count == 0 ? script.SubmitResult("Built it.") : script.Call(StageSubmissionTools.SubmitResult, new { status = "complete", summary = "Fixed it.", dispositions = open.Select(id => new { findingId = id, disposition = "Fixed" }).ToArray() });
            }, (run, prompt) =>
            {
                object[] verified = Regex.Matches(prompt, "- (fnd_[A-Za-z0-9_]+) \\(").Select(m => m.Groups[1].Value).Distinct().Select(id => (object)new { findingId = id, result = "Verified", evidence = "Right now." }).ToArray();
                return Interlocked.Increment(ref reviews) == 1 ? AdversarialOrganizationSuite.Fail("The body is wrong.", "body.txt") : AdversarialOrganizationSuite.Fail(null, "body.txt", verified);
            }, script => script
                .Call("consult_employee", new { employee = lead.Id, question = "Which port?" })
                .Call("assign_work", new { employee = lead.Id, kind = "Question", instructions = "Say which port." })
                .Call("put_artifact", new { name = "ports.md", text = "8080" })
                .Call("send_message", new { to = new[] { lead.Id }, body = "How is it going?" })).ConfigureAwait(false);
            StandingOrder order = (await admiral.Person.StandingOrders.CreateAsync(new StandingOrderRequest { EmployeeId = stage.Executive.Id, Objective = "Keep the port open", MaxIntervalMinutes = 240 }).ConfigureAwait(false))!;
            await admiral.Person.StandingOrders.WakeAsync(order.Id, "check now").ConfigureAwait(false);
            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(admiral.Person, "direct", LandingModeEnum.None).ConfigureAwait(false);
            Objective objective = (await admiral.Person.Objectives.CreateAsync(new ObjectiveUpsertRequest { Title = "Open the port", VesselIds = new List<string> { setup.Vessel.Id } }).ConfigureAwait(false))!;
            await admiral.Person.Voyages.CreateAsync(new VoyageCreateRequest { Title = "Open the port", VesselId = setup.Vessel.Id, ObjectiveId = objective.Id, Missions = new List<DispatchRequest> { new DispatchRequest { Title = "Open it", Description = "Say it is open.", Employee = "Worker" } } }).ConfigureAwait(false);
            await admiral.Person.Missions.CreateAsync(new Mission("Direct work", "Say it is done.") { VesselId = setup.Vessel.Id }).ConfigureAwait(false);
            await stage.QuietAsync().ConfigureAwait(false);
            AssertEqual("", String.Join("; ", admiral.Organization.Errors), "the scripts");
            HashSet<string> seen = await AttributionCheck.AssertAsync(stage.Db).ConfigureAwait(false);
            List<string> missed = (await AttributionCheck.TablesAsync(stage.Db).ConfigureAwait(false)).Where(t => !seen.Contains(t) && !_Elsewhere.ContainsKey(t)).ToList();
            AssertEqual("", String.Join(", ", missed), "tables of work that neither this story nor a declared one writes: " + stage.Describe());
        }
    }
}
