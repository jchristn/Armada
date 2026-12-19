namespace Armada.Tui.Screens.Organization
{
    using Armada.Core.Enums;

    /// <summary>
    /// English labels (catalog keys) of a revision's state and origin. Thread-safe (stateless).
    /// </summary>
    public static class EmployeeRevisionLabels
    {
        /// <summary>
        /// Label of a state.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>Label.</returns>
        public static string State(EmployeeRevisionStateEnum state)
        {
            return state == EmployeeRevisionStateEnum.RolledBack ? "Rolled back" : state.ToString();
        }

        /// <summary>
        /// Label of an origin.
        /// </summary>
        /// <param name="origin">Origin.</param>
        /// <returns>Label.</returns>
        public static string Origin(EmployeeRevisionOriginEnum origin)
        {
            switch (origin)
            {
                case EmployeeRevisionOriginEnum.Person: return "A person";
                case EmployeeRevisionOriginEnum.PersonDirected: return "An agent, directed by a person";
                case EmployeeRevisionOriginEnum.SelfInitiated: return "An employee, on its own";
                case EmployeeRevisionOriginEnum.Manifest: return "A manifest";
                default: return "Armada (installation or upgrade)";
            }
        }
    }
}
