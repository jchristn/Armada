namespace Armada.Tui.Screens.Activity
{
    using Armada.Core.Enums;

    /// <summary>
    /// The words of a lineage: all work that came from one request. English, for translation. Thread-safe (stateless).
    /// </summary>
    public static class LineageText
    {
        #region Public-Methods

        /// <summary>
        /// What started it.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>Label.</returns>
        public static string Root(LineageRootKindEnum kind)
        {
            switch (kind)
            {
                case LineageRootKindEnum.Person: return "A person";
                case LineageRootKindEnum.Objective: return "An objective";
                case LineageRootKindEnum.Schedule: return "A schedule";
                case LineageRootKindEnum.Trigger: return "A trigger";
                case LineageRootKindEnum.Release: return "A release";
                default: return "Another organization";
            }
        }

        #endregion
    }
}
