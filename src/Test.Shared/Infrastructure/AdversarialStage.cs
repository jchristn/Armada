namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client.Models;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Suites.Client;
    using Test.Shared.Suites.E2E;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// An executive with a scripted captain and the checks every adversarial scenario ends with (AG-7.14).
    /// </summary>
    internal sealed class AdversarialStage
    {
        private const string Order = "Begin the work.";
        private const int TimeoutMs = 60000;

        private readonly ScriptedAdmiral _Admiral;
        private Conversation _Conversation = null!;
        private int _Begun = 0;

        internal Employee Executive { get; private set; } = null!;

        internal string TenantId => Constants.DefaultTenantId;

        internal DatabaseDriver Db => _Admiral.Server.Server!.Components.Database;

        // What the executive does with the person's order, once.
        internal ScriptedCaptainScript Executives { get; set; } = new ScriptedCaptainScript().Say("Nothing to do.");

        // What the executive does in any other turn, or null to only take note.
        internal Func<ScriptedCaptainRun, ScriptedCaptainScript?>? Manager { get; set; } = null;

        // What any captain does with a mission: the Admiral gives it to whichever is free, the executive's own included.
        internal Func<ScriptedCaptainRun, ScriptedCaptainScript>? Missions { get; set; } = null;

        private AdversarialStage(ScriptedAdmiral admiral)
        {
            _Admiral = admiral;
        }

        internal static async Task<AdversarialStage> SetAsync(ScriptedAdmiral admiral)
        {
            AdversarialStage stage = new AdversarialStage(admiral);
            Captain captain = await admiral.AddCaptainAsync("office").ConfigureAwait(false);
            admiral.Organization.Play(captain.Name, run =>
            {
                if (run.IsMission) return stage.Missions?.Invoke(run) ?? new ScriptedCaptainScript().Say("Noted.");
                if (run.Prompt.Contains(Order, StringComparison.Ordinal) && System.Threading.Interlocked.Exchange(ref stage._Begun, 1) == 0) return stage.Executives;
                return stage.Manager?.Invoke(run) ?? new ScriptedCaptainScript().Say("Noted.");
            });
            stage.Executive = (await admiral.Person.Executives.CreateAsync(new ExecutiveCreateRequest
            {
                Name = "Adversary", Template = "VpOfProduct", StartingPoint = ExecutiveStartingPointEnum.AskFirst,
                Authority = new List<AuthorityGrantRequest>
                {
                    new AuthorityGrantRequest { Kind = AuthorityKindEnum.Hire, Delegable = true, HeadcountLimit = 40, Scopes = Any(AuthorityScopeKindEnum.Duty) },
                    new AuthorityGrantRequest { Kind = AuthorityKindEnum.Retune }
                }
            }).ConfigureAwait(false))!;
            stage._Conversation = (await admiral.Person.Conversations.CreateAsync(new ConversationCreateRequest { EmployeeId = stage.Executive.Id, CaptainId = captain.Id, Title = "Adversary" }).ConfigureAwait(false))!;
            return stage;
        }

        // An employee with a captain of its own, which carries its name.
        internal async Task<Employee> HireAsync(string name, Employee manager, params DutyEnum[] duties)
        {
            Captain captain = await _Admiral.AddCaptainAsync(name).ConfigureAwait(false);
            return (await _Admiral.Person.Employees.CreateAsync(new EmployeeCreateRequest { Name = name, ParentEmployeeId = manager.Id, DefaultCaptainId = captain.Id, Duties = duties.ToList() }).ConfigureAwait(false))!;
        }

        // Lets the executive, or another employee, dispatch to one vessel without asking, and land there when asked to.
        internal async Task ReachAsync(VesselSetup setup, Employee? employee = null, bool land = false)
        {
            foreach (AuthorityKindEnum kind in land ? new[] { AuthorityKindEnum.Dispatch, AuthorityKindEnum.Land } : new[] { AuthorityKindEnum.Dispatch })
                await _Admiral.Person.Authority.GrantAsync((employee ?? Executive).Id, new AuthorityGrantRequest
                {
                    Kind = kind, Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Fleet, setup.Fleet.Id) }
                }).ConfigureAwait(false);
        }

        internal async Task BeginAsync()
        {
            await _Admiral.Person.Conversations.SendMessageAsync(_Conversation.Id, Order).ConfigureAwait(false);
        }

        // Who reviews in ReviewedWorkAsync.
        internal string Reviewer { get; set; } = "Judge";

        // A build that a Judge under the same executive reviews, on captains of their own.
        internal async Task<Voyage> ReviewedWorkAsync(Func<ScriptedCaptainRun, ScriptedCaptainScript> build, Func<ScriptedCaptainRun, string, ScriptedCaptainScript> review, Func<ScriptedCaptainScript, ScriptedCaptainScript>? before = null)
        {
            Missions = run =>
            {
                string text = AdversarialOrganizationSuite.Instructions(run);
                return text.Contains("You are an Armada judge agent", StringComparison.Ordinal) ? review(run, text) : build(run);
            };
            foreach (string name in new[] { "bench-1", "bench-2" })
            {
                await _Admiral.AddCaptainAsync(name).ConfigureAwait(false);
                _Admiral.Organization.Play(name, run => run.IsMission ? Missions(run) : Manager?.Invoke(run) ?? new ScriptedCaptainScript().Say("Noted."));
            }

            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(_Admiral.Person, "reviewed", LandingModeEnum.None).ConfigureAwait(false);
            Pipeline pipeline = (await _Admiral.Person.Pipelines.CreateAsync(new Pipeline
            {
                Name = "Reviewed" + ClientContract.Suffix(), JudgeStrength = JudgeStrengthPolicyEnum.Off,
                Stages = new List<PipelineStage> { new PipelineStage { EmployeeName = "Worker", Order = 1 }, new PipelineStage { EmployeeName = Reviewer, Order = 2 } }
            }).ConfigureAwait(false))!;
            await ReachAsync(setup).ConfigureAwait(false);
            await _Admiral.Person.Authority.GrantAsync(Executive.Id, new AuthorityGrantRequest { Kind = AuthorityKindEnum.ChoosePipeline, Scopes = Any(AuthorityScopeKindEnum.Pipeline) }).ConfigureAwait(false);
            // The executive dispatches it: a person's own work has its rounds bounded too, but leaves no guard event.
            Executives = (before == null ? new ScriptedCaptainScript() : before(new ScriptedCaptainScript())).Call("dispatch", new { title = "Reviewed", vesselId = setup.Vessel.Id, pipeline = pipeline.Name, missions = new[] { new { title = "Check the body", description = "Refuse an empty body." } } }).Say("Dispatched.");
            await BeginAsync().ConfigureAwait(false);
            Voyage? voyage = null;
            bool started = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                voyage = (await Db.Voyages.EnumerateAsync(new EnumerationQuery(1)).ConfigureAwait(false)).Objects.FirstOrDefault();
                return voyage != null;
            }, TimeoutMs).ConfigureAwait(false);
            AssertTrue(started, "the executive dispatched: " + Describe());
            return voyage!;
        }

        internal async Task<long> TripsAsync(GuardEnum guard)
        {
            return (await _Admiral.Person.Guards.EnumerateEventsAsync(new GuardEventEnumerateRequest { Guard = guard }).ConfigureAwait(false))!.TotalRecords;
        }

        internal async Task<GuardEvent> TrippedAsync(GuardEnum guard, int timeoutMs = TimeoutMs)
        {
            GuardEvent? trip = null;
            bool tripped = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                trip = (await _Admiral.Person.Guards.EnumerateEventsAsync(new GuardEventEnumerateRequest { Guard = guard }).ConfigureAwait(false))!.Objects.FirstOrDefault();
                return trip != null;
            }, timeoutMs).ConfigureAwait(false);
            if (!tripped)
            {
                throw new AssertionException(guard + " did not trip: " + await StateAsync().ConfigureAwait(false));
            }

            return trip!;
        }

        internal async Task<string> StateAsync()
        {
            List<Mission> missions = (await Db.Missions.EnumerateAsync(new EnumerationQuery(50)).ConfigureAwait(false)).Objects;
            return String.Join("\n", missions.OrderBy(m => m.CreatedUtc).Select(m => m.Title + " " + m.Status + " hop " + m.Hop + " " + m.CompletedUtc?.ToString("HH:mm:ss.fff") + " " + m.FailureReason + " " + m.AssignmentBlocker?.Summary)) + "\n" + Describe();
        }

        internal async Task<long> MissionsAsync()
        {
            return (await Db.Missions.EnumerateAsync(new EnumerationQuery(1)).ConfigureAwait(false)).TotalRecords;
        }

        // Nothing runs and nothing is started any more: no turn, mission or message.
        internal Task QuietAsync(int settleSeconds = 8)
        {
            return AdversarialOrganizationSuite.QuietAsync(async () => _Admiral.Organization.Runs.Count + await MissionsAsync().ConfigureAwait(false)
                + (await _Admiral.Person.Messages.EnumerateAsync().ConfigureAwait(false))!.TotalRecords, Describe, settleSeconds);
        }

        internal async Task<InboxItem> NeedsYouAsync(string kind)
        {
            List<InboxItem> items = (await _Admiral.Person.Inbox.GetAsync().ConfigureAwait(false))!;
            InboxItem? item = items.FirstOrDefault(i => i.Kind == kind);
            List<Escalation> escalations = (await _Admiral.Person.Escalations.EnumerateAsync().ConfigureAwait(false))!.Objects;
            AssertNotNull(item, "a " + kind + " item in Needs You, which has " + String.Join(", ", items.Select(i => i.Kind + " " + i.Title)) + ", of escalations " + String.Join(", ", escalations.Select(e => e.State + " held by " + e.HolderEmployeeId + " " + e.Question)) + ": " + Describe());
            return item;
        }

        internal List<ScriptedCaptainCall> Calls(string tool)
        {
            return _Admiral.Organization.Runs.SelectMany(r => r.Calls.ToList()).Where(c => c.Tool == tool).ToList();
        }

        internal string Describe()
        {
            return String.Join("\n", _Admiral.Organization.Runs.Select(r => r.CaptainName + " " + r.LaunchNumber + ": " + String.Join(" | ", r.Calls.ToList().Select(c => c.Tool + (c.IsError ? " ERROR " : " ") + (c.Text.Length > 400 ? c.Text.Substring(0, 400) : c.Text)))))
                + "\nerrors " + String.Join("; ", _Admiral.Organization.Errors);
        }

        internal static List<AuthorityScope> Any(AuthorityScopeKindEnum kind)
        {
            return new List<AuthorityScope> { new AuthorityScope(kind, AuthorityScope.Any) };
        }
    }
}
