namespace Armada.Core.Settings
{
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
        private GuardLimitSettings _ThreadSize = new GuardLimitSettings(200);
        private GuardLimitSettings _SendRate = new GuardLimitSettings(30);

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
        /// Hires by one manager in a day (UTC).
        /// </summary>
        public GuardLimitSettings HireRate
        {
            get => _HireRate;
            set => _HireRate = value ?? new GuardLimitSettings(10);
        }

        /// <summary>
        /// How many hops a message or a consult may be from the root of its lineage. Default 8.
        /// </summary>
        public GuardLimitSettings HopLimit
        {
            get => _HopLimit;
            set => _HopLimit = value ?? new GuardLimitSettings(8);
        }

        /// <summary>
        /// How many consults may nest inside each other. No employee appears twice in one chain. Default 2.
        /// </summary>
        public GuardLimitSettings ConsultStack
        {
            get => _ConsultStack;
            set => _ConsultStack = value ?? new GuardLimitSettings(2);
        }

        /// <summary>
        /// Minutes a consult may take before it closes as unanswered. Default 10.
        /// </summary>
        public GuardLimitSettings ConsultTime
        {
            get => _ConsultTime;
            set => _ConsultTime = value ?? new GuardLimitSettings(10);
        }

        /// <summary>
        /// How many messages a thread holds before it closes. Default 200.
        /// </summary>
        public GuardLimitSettings ThreadSize
        {
            get => _ThreadSize;
            set => _ThreadSize = value ?? new GuardLimitSettings(200);
        }

        /// <summary>
        /// How many messages and consults one employee sends in a minute. Default 30.
        /// </summary>
        public GuardLimitSettings SendRate
        {
            get => _SendRate;
            set => _SendRate = value ?? new GuardLimitSettings(30);
        }
    }
}
