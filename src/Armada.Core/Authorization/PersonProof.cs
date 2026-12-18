namespace Armada.Core.Authorization
{
    using System;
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
    }
}
