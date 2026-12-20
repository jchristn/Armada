namespace Armada.Tui.Screens.Admin
{
    using Armada.Core.Enums;

    /// <summary>
    /// The English words (translation keys) of a standing approval, the same as the dashboard's.
    /// </summary>
    public static class StandingApprovalWords
    {
        /// <summary>
        /// What turning auto-approve on allows, in the words the dashboard shows above its list.
        /// </summary>
        public const string Explainer = "Employees cannot run or store a command on your hosts by themselves. They ask, and a person approves each request in Needs You. That is how it stays unless you turn auto-approve on here.";

        /// <summary>
        /// What each approval it gives means.
        /// </summary>
        public const string InYourName = "Each request is approved at once in your name. Nobody is asked, and a command can read everything the account of its host can read.";

        /// <summary>
        /// Where it never applies.
        /// </summary>
        public const string Limits = "It never applies while a freeze holds the work, while your account is held, to requests that came through remote access, or, on a server shared by several tenants, to commands on the Admiral's own host unless a server admin turned it on. Every request it approves names it and you, in Needs You and in the activity log. You can revoke it at any time, without a password.";

        /// <summary>
        /// What a kind of act lets the employees do without asking.
        /// </summary>
        /// <param name="act">Kind of act.</param>
        /// <returns>English text.</returns>
        public static string Act(HostCommandActKindEnum act)
        {
            switch (act)
            {
                case HostCommandActKindEnum.StoreCommand: return "Store commands that Armada runs later on your hosts";
                case HostCommandActKindEnum.CheckCommand: return "Run checks with a command of their own";
                default: return "Run fleet actions that run a command";
            }
        }

        /// <summary>
        /// Whose requests a scope answers.
        /// </summary>
        /// <param name="scope">Scope.</param>
        /// <returns>English text.</returns>
        public static string Scope(StandingApprovalScopeEnum scope)
        {
            switch (scope)
            {
                case StandingApprovalScopeEnum.Tenant: return "Every employee";
                case StandingApprovalScopeEnum.Team: return "An employee and its team";
                default: return "One employee";
            }
        }
    }
}
