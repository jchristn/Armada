namespace Armada.Helm.Infrastructure
{
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Spectre.Console;

    /// <summary>
    /// The next step the CLI names, for somebody who may take it: a user without administrator rights starts no work of
    /// their own and releases few freezes, so they read whom to ask instead. Holds no state.
    /// </summary>
    internal static class MemberHints
    {
        /// <summary>
        /// How to start work.
        /// </summary>
        /// <param name="member">The signed-in user without administrator rights, or null for anybody else.</param>
        /// <param name="administrator">Markup an administrator reads.</param>
        /// <returns>Markup.</returns>
        internal static string Start(UserMaster? member, string administrator)
        {
            return member == null ? administrator : "Ask an executive to start work for you: [green]armada executive say <name> \"what you need\"[/].";
        }

        /// <summary>
        /// How to register or add something.
        /// </summary>
        /// <param name="member">The signed-in user without administrator rights, or null for anybody else.</param>
        /// <param name="administrator">Markup an administrator reads.</param>
        /// <returns>Markup.</returns>
        internal static string Add(UserMaster? member, string administrator)
        {
            return member == null ? administrator : "An administrator of your tenant adds them.";
        }

        /// <summary>
        /// How a freeze ends.
        /// </summary>
        /// <param name="freeze">The freeze, as the Admiral gave it to the person who reads this.</param>
        /// <returns>Markup.</returns>
        internal static string Release(Freeze freeze)
        {
            if (freeze.MayRelease == true) return "Release it with: [green]armada unfreeze " + Markup.Escape(freeze.Id) + "[/]";
            if (freeze.Scope == FreezeScopeEnum.Server) return "Only a global administrator can release it.";
            if (freeze.Scope == FreezeScopeEnum.Tenant) return "Only an administrator can release it.";
            return "An administrator or the people responsible for that work can release it" + (freeze.PlacedBy == FreezePlacerEnum.Guard ? ", signed in with: [green]armada login[/]" : ".");
        }
    }
}
