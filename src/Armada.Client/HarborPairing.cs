namespace Armada.Client
{
    using System;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// What came of pairing a Harbor: the value of its own credential, or why there is none. Never write it to a log.
    /// </summary>
    public sealed class HarborPairing
    {
        /// <summary>
        /// The credential the Harbor presents as its access key, or null when pairing failed.
        /// </summary>
        public string? AccessKey { get; }

        /// <summary>
        /// The ID of the new credential, or null when pairing failed or the Admiral did not name it. Pass it to
        /// <see cref="HarborPersonSession.RevokeEarlierAsync"/> once the access key is saved.
        /// </summary>
        public string? CredentialId { get; }

        /// <summary>
        /// Why pairing failed, in English words for the person, or null.
        /// </summary>
        public string? Problem
        {
            get { return ProblemMessage?.Text; }
        }

        /// <summary>
        /// Why pairing failed, as a message the Harbor app words in its language, or null.
        /// </summary>
        public ServerMessage? ProblemMessage { get; }

        private HarborPairing(string? accessKey, string? credentialId, ServerMessage? problem)
        {
            AccessKey = accessKey;
            CredentialId = credentialId;
            ProblemMessage = problem;
        }

        internal static HarborPairing Paired(string accessKey, string? credentialId)
        {
            return new HarborPairing(accessKey, String.IsNullOrEmpty(credentialId) ? null : credentialId, null);
        }

        internal static HarborPairing Failed(ServerMessage problem)
        {
            return new HarborPairing(null, null, problem);
        }
    }
}
