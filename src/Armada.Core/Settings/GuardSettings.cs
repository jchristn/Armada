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
    }
}
