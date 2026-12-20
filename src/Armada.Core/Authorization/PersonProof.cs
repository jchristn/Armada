namespace Armada.Core.Authorization
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Holds a person-only act to a signed-in person where the act depends on more than the request, so that the gate in front
    /// of the routes and tools cannot see it. Every other act is declared in <see cref="PersonOnlyActs"/>.
    /// </summary>
    public static class PersonProof
    {
        /// <summary>
        /// Refuse a caller that is not a signed-in person, or whose session needs an elevation and has none.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="act">What only a person may do, as the end of "Only a signed-in person may ...".</param>
        /// <param name="fromAnyClient">Whether the act needs an elevation from every client. An act that does not still needs
        /// one from a client that keeps its session on disk.</param>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the caller is refused, with the code of the refusal.</exception>
        public static void Require(AuthContext caller, string act, bool fromAnyClient = false)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (!CallerKinds.IsPerson(caller)) throw new PersonOnlyException("Only a signed-in person may " + act + ". Sign in to Armada and do it there.");
            if (!fromAnyClient && !CallerKinds.KeepsSessionOnDisk(caller.CredentialClient)) return;
            if (!CallerKinds.IsElevated(caller, DateTime.UtcNow))
                throw new PersonOnlyException("To " + act + " needs fresh proof that you are present. Enter your password again and retry.", ActRefusal.ElevationRequired);
        }

        /// <summary>
        /// Refuse an act that stays at the Admiral (<see cref="PersonOnlyAct.StaysAtAdmiral"/>) unless a signed-in person with an
        /// elevation asks for it, directly and not through the remote-access Proxy, and nobody outside the tenant just changed
        /// their account. The same rule as the rows of <see cref="AuthorityDecisionTable"/>, for a service where only the
        /// stored record says whether a call performs the act.
        /// </summary>
        /// <param name="database">Database, which holds the accounts that are held back.</param>
        /// <param name="caller">Caller.</param>
        /// <param name="act">What only a person may do, as the end of "Only a signed-in person may ...".</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the database or the caller is null.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the caller is refused, with the code of the refusal.</exception>
        public static async Task RequireAtAdmiralAsync(DatabaseDriver database, AuthContext caller, string act, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(caller);
            if (caller.IsRelayed) throw new PersonOnlyException("You cannot " + act + " through the remote-access Proxy. Open the Admiral directly to do this.");
            Require(caller, act, true);
            ActRefusal? held = await AccountChangeService.ReadHoldAsync(database, caller, DateTime.UtcNow, token).ConfigureAwait(false);
            if (held != null) throw new PersonOnlyException(held.Message, held.Code);
        }
    }
}
