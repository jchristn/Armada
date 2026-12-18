namespace Armada.Core.Services.Interfaces
{
    using Armada.Core.Models;

    /// <summary>
    /// Proof that the person of a session is present (AG-2.7). Elevations live in memory, so a restart ends them.
    /// </summary>
    public interface IElevationService
    {
        /// <summary>
        /// Elevate a session whose person has just proved they are present. Replaces the elevation it had.
        /// </summary>
        /// <param name="credentialId">Credential id of the session.</param>
        /// <returns>The elevation.</returns>
        ElevationResult Issue(string credentialId);

        /// <summary>
        /// Set <see cref="AuthContext.ElevatedUntilUtc"/> when a call carries the elevation of its own session.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="elevation">Value of the X-Armada-Elevation header, or null.</param>
        void Apply(AuthContext caller, string? elevation);

        /// <summary>
        /// Decide whether a caller may do an act that only a person may do, and extend the elevation that allows it.
        /// </summary>
        /// <param name="caller">Caller, after <see cref="Apply"/>.</param>
        /// <param name="fromAnyClient">True for the acts that need an elevation whatever client opened the session (identity,
        /// secrets and tokens, a version approval, "allow this from now on"). False for the other person-only acts, which need
        /// one only from a client that keeps its session on disk.</param>
        /// <returns>Null when the caller may, otherwise the refusal.</returns>
        ActRefusal? Check(AuthContext caller, bool fromAnyClient);

        /// <summary>
        /// End the elevation of a session, for a sign-out or a revocation.
        /// </summary>
        /// <param name="credentialId">Credential id of the session.</param>
        void End(string credentialId);
    }
}
