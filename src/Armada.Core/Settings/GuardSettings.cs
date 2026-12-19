namespace Armada.Core.Settings
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Limits that stop work which employees hand to each other from going on forever. They never apply to work that a person
    /// dispatched and no employee handed on.
    /// </summary>
    public class GuardSettings
    {
        private GuardLimitSettings _LineageWork = new GuardLimitSettings(200);
        private GuardLimitSettings _LineageAge = new GuardLimitSettings(7);
        private GuardLimitSettings _ObjectiveAge = new GuardLimitSettings(30);
        private GuardLimitSettings _RootsOpened = new GuardLimitSettings(200);
        private GuardLimitSettings _RunsPerDay = new GuardLimitSettings(2000);
        private GuardLimitSettings _DelegationDepth = new GuardLimitSettings(4);
        private GuardLimitSettings _RetuneInterval = new GuardLimitSettings(24);
        private GuardLimitSettings _RetuneEvidence = new GuardLimitSettings(10);
        private GuardLimitSettings _RetuneOscillation = new GuardLimitSettings(1);
        private GuardLimitSettings _ShadowReplays = new GuardLimitSettings(20);
        private GuardLimitSettings _TreeDepth = new GuardLimitSettings(5);
        private GuardLimitSettings _Span = new GuardLimitSettings(12);
        private GuardLimitSettings _Headcount = new GuardLimitSettings(50);
        private GuardLimitSettings _HireRate = new GuardLimitSettings(10);
        private GuardLimitSettings _HopLimit = new GuardLimitSettings(8);
        private GuardLimitSettings _ConsultStack = new GuardLimitSettings(2);
        private GuardLimitSettings _ConsultTime = new GuardLimitSettings(10);
        private GuardLimitSettings _FanOutWidth = new GuardLimitSettings(8);
        private GuardLimitSettings _RepeatEscalation = new GuardLimitSettings(1);
        private GuardLimitSettings _NoProgress = new GuardLimitSettings(2);
        private GuardLimitSettings _PingPong = new GuardLimitSettings(6);
        private GuardLimitSettings _ThreadSize = new GuardLimitSettings(200);
        private GuardLimitSettings _SendRate = new GuardLimitSettings(30);
        private GuardLimitSettings _WakeRate = new GuardLimitSettings(12);
        private GuardLimitSettings _EscalationServiceTime = new GuardLimitSettings(30);
        private GuardLimitSettings _ReEscalation = new GuardLimitSettings(2);
        private GuardLimitSettings _InboundPeerRate = new GuardLimitSettings(60);
        private GuardLimitSettings _InboundPeerConcurrent = new GuardLimitSettings(5);
        private GuardLimitSettings _InboundPeerDaily = new GuardLimitSettings(500);
        private GuardLimitSettings _ChatPostRate = new GuardLimitSettings(120);
        private GuardLimitSettings _ChatReplies = new GuardLimitSettings(20);

        /// <summary>
        /// Turns and missions under one root.
        /// </summary>
        public GuardLimitSettings LineageWork
        {
            get => _LineageWork;
            set => _LineageWork = value ?? new GuardLimitSettings(200);
        }

        /// <summary>
        /// Days a lineage stays open.
        /// </summary>
        public GuardLimitSettings LineageAge
        {
            get => _LineageAge;
            set => _LineageAge = value ?? new GuardLimitSettings(7);
        }

        /// <summary>
        /// Days a lineage of an objective stays open. It is on when <see cref="LineageAge"/> is on.
        /// </summary>
        public GuardLimitSettings ObjectiveAge
        {
            get => _ObjectiveAge;
            set => _ObjectiveAge = value ?? new GuardLimitSettings(30);
        }

        /// <summary>
        /// Lineages that an organization opens by itself in a day (UTC).
        /// </summary>
        public GuardLimitSettings RootsOpened
        {
            get => _RootsOpened;
            set => _RootsOpened = value ?? new GuardLimitSettings(200);
        }

        /// <summary>
        /// Turns and missions of an organization in a day (UTC).
        /// </summary>
        public GuardLimitSettings RunsPerDay
        {
            get => _RunsPerDay;
            set => _RunsPerDay = value ?? new GuardLimitSettings(2000);
        }

        /// <summary>
        /// Assignments nested inside assignments: a manager's assignment counts one, and an assignment its report makes while
        /// working on it counts two.
        /// </summary>
        public GuardLimitSettings DelegationDepth
        {
            get => _DelegationDepth;
            set => _DelegationDepth = value ?? new GuardLimitSettings(4);
        }

        /// <summary>
        /// Hours between two self-initiated retunes of one employee. Default 24.
        /// </summary>
        public GuardLimitSettings RetuneInterval
        {
            get => _RetuneInterval;
            set => _RetuneInterval = value ?? new GuardLimitSettings(24);
        }

        /// <summary>
        /// Finished missions an employee needs before its manager may retune it by itself. It is on when
        /// <see cref="RetuneInterval"/> is on. Default 10.
        /// </summary>
        public GuardLimitSettings RetuneEvidence
        {
            get => _RetuneEvidence;
            set => _RetuneEvidence = value ?? new GuardLimitSettings(10);
        }

        /// <summary>
        /// A retune back to the definition of any earlier revision needs a person's approval. The limit is not used.
        /// </summary>
        public GuardLimitSettings RetuneOscillation
        {
            get => _RetuneOscillation;
            set => _RetuneOscillation = value ?? new GuardLimitSettings(1);
        }

        /// <summary>
        /// Missions replayed in one shadow run. Default 20.
        /// </summary>
        public GuardLimitSettings ShadowReplays
        {
            get => _ShadowReplays;
            set => _ShadowReplays = value ?? new GuardLimitSettings(20);
        }

        /// <summary>
        /// Levels below a root executive that an employee may hire into.
        /// </summary>
        public GuardLimitSettings TreeDepth
        {
            get => _TreeDepth;
            set => _TreeDepth = value ?? new GuardLimitSettings(5);
        }

        /// <summary>
        /// Direct reports of one manager.
        /// </summary>
        public GuardLimitSettings Span
        {
            get => _Span;
            set => _Span = value ?? new GuardLimitSettings(12);
        }

        /// <summary>
        /// Employees in one organization, not counting retired ones.
        /// </summary>
        public GuardLimitSettings Headcount
        {
            get => _Headcount;
            set => _Headcount = value ?? new GuardLimitSettings(50);
        }

        /// <summary>
        /// Hands from agent to agent in one causal chain, counted from its root, across Admirals too. Default 8.
        /// </summary>
        public GuardLimitSettings HopLimit
        {
            get => _HopLimit;
            set => _HopLimit = value ?? new GuardLimitSettings(8);
        }

        /// <summary>
        /// Hires by one manager in a day (UTC).
        /// </summary>
        public GuardLimitSettings HireRate
        {
            get => _HireRate;
            set => _HireRate = value ?? new GuardLimitSettings(10);
        }

        /// <summary>
        /// Consults in progress within one run. Default 2.
        /// </summary>
        public GuardLimitSettings ConsultStack
        {
            get => _ConsultStack;
            set => _ConsultStack = value ?? new GuardLimitSettings(2);
        }

        /// <summary>
        /// Minutes one consult may take before it closes as unanswered. Default 10.
        /// </summary>
        public GuardLimitSettings ConsultTime
        {
            get => _ConsultTime;
            set => _ConsultTime = value ?? new GuardLimitSettings(10);
        }

        /// <summary>
        /// Parallel assignments from one act of assign_work (fan-out). Default 8.
        /// </summary>
        public GuardLimitSettings FanOutWidth
        {
            get => _FanOutWidth;
            set => _FanOutWidth = value ?? new GuardLimitSettings(8);
        }

        /// <summary>
        /// Times one run may raise the same question while it is open. Default 1.
        /// </summary>
        public GuardLimitSettings RepeatEscalation
        {
            get => _RepeatEscalation;
            set => _RepeatEscalation = value ?? new GuardLimitSettings(1);
        }

        /// <summary>
        /// Review rounds in a row with the same findings and the same diff that stop the rounds. Default 2.
        /// </summary>
        public GuardLimitSettings NoProgress
        {
            get => _NoProgress;
            set => _NoProgress = value ?? new GuardLimitSettings(2);
        }

        /// <summary>
        /// Exchanges between one pair of employees on one subject with no new state that hold their thread. Default 6.
        /// </summary>
        public GuardLimitSettings PingPong
        {
            get => _PingPong;
            set => _PingPong = value ?? new GuardLimitSettings(6);
        }

        /// <summary>
        /// Messages in one thread. Default 200.
        /// </summary>
        public GuardLimitSettings ThreadSize
        {
            get => _ThreadSize;
            set => _ThreadSize = value ?? new GuardLimitSettings(200);
        }

        /// <summary>
        /// Messages and consults sent by one employee in a minute. Default 30.
        /// </summary>
        public GuardLimitSettings SendRate
        {
            get => _SendRate;
            set => _SendRate = value ?? new GuardLimitSettings(30);
        }

        /// <summary>
        /// Wakes of one employee in an hour, over all its standing orders and triggers. A wake over the limit is skipped and
        /// counted. Default 12.
        /// </summary>
        public GuardLimitSettings WakeRate
        {
            get => _WakeRate;
            set => _WakeRate = value ?? new GuardLimitSettings(12);
        }

        /// <summary>
        /// Minutes an agent manager has to answer an escalation before it passes up one level. Default 30.
        /// </summary>
        public GuardLimitSettings EscalationServiceTime
        {
            get => _EscalationServiceTime;
            set => _EscalationServiceTime = value ?? new GuardLimitSettings(30);
        }

        /// <summary>
        /// Times one issue may be raised again after an answer before it skips a level. Default 2.
        /// </summary>
        public GuardLimitSettings ReEscalation
        {
            get => _ReEscalation;
            set => _ReEscalation = value ?? new GuardLimitSettings(2);
        }

        /// <summary>
        /// A2A tasks from one peer in an hour. Default 60.
        /// </summary>
        public GuardLimitSettings InboundPeerRate
        {
            get => _InboundPeerRate;
            set => _InboundPeerRate = value ?? new GuardLimitSettings(60);
        }

        /// <summary>
        /// A2A tasks of one peer open at once. It is on when <see cref="InboundPeerRate"/> is on. Default 5.
        /// </summary>
        public GuardLimitSettings InboundPeerConcurrent
        {
            get => _InboundPeerConcurrent;
            set => _InboundPeerConcurrent = value ?? new GuardLimitSettings(5);
        }

        /// <summary>
        /// A2A tasks from one peer in a day (UTC). It is on when <see cref="InboundPeerRate"/> is on. Default 500.
        /// </summary>
        public GuardLimitSettings InboundPeerDaily
        {
            get => _InboundPeerDaily;
            set => _InboundPeerDaily = value ?? new GuardLimitSettings(500);
        }

        /// <summary>
        /// Posts in one chat channel in an hour. Default 120.
        /// </summary>
        public GuardLimitSettings ChatPostRate
        {
            get => _ChatPostRate;
            set => _ChatPostRate = value ?? new GuardLimitSettings(120);
        }

        /// <summary>
        /// Posts of employees in one chat thread without a message of a person between them. Default 20.
        /// </summary>
        public GuardLimitSettings ChatReplies
        {
            get => _ChatReplies;
            set => _ChatReplies = value ?? new GuardLimitSettings(20);
        }

        /// <summary>
        /// Judge and rework rounds on one piece of work. The setting is JudgeReworkRounds, so this is filled in from it when the
        /// limits in force are read, and is never written to settings.json.
        /// </summary>
        [JsonIgnore]
        public GuardLimitSettings ReviewRounds { get; set; } = new GuardLimitSettings(2);
    }
}
