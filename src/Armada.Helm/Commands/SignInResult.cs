namespace Armada.Helm.Commands
{
    /// <summary>
    /// What <c>armada login --json</c> and <c>armada logout --json</c> print. The session value is in neither.
    /// </summary>
    public sealed class SignInResult
    {
        /// <summary>
        /// Admiral the session belongs to.
        /// </summary>
        public string Admiral { get; set; } = "";

        /// <summary>
        /// Whether a session is stored now.
        /// </summary>
        public bool SignedIn { get; set; } = false;

        /// <summary>
        /// Who is signed in, or null.
        /// </summary>
        public string? Email { get; set; } = null;

        /// <summary>
        /// Where the session is kept, or null.
        /// </summary>
        public string? Store { get; set; } = null;

        /// <summary>
        /// For a sign-out: whether the Admiral ended the session too.
        /// </summary>
        public bool? EndedOnAdmiral { get; set; } = null;
    }
}
