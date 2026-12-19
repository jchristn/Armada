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
        /// <param name="member">The signed-in user without administrator rights, or null for anybody else.</param>
        /// <param name="freezeId">The freeze.</param>
        /// <param name="scope">What it holds, or null when that is not known.</param>
        /// <returns>Markup.</returns>
        internal static string Release(UserMaster? member, string freezeId, FreezeScopeEnum? scope = null)
        {
            if (member == null) return "Release it with: [green]armada unfreeze " + Markup.Escape(freezeId) + "[/]";
            return scope == FreezeScopeEnum.Server || scope == FreezeScopeEnum.Tenant
                ? "Only an administrator can release it."
                : "An administrator or the people responsible for that work can release it.";
        }
    }
}
