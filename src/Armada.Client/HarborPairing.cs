namespace Armada.Client
{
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
        /// Why pairing failed, in words for the person, or null.
        /// </summary>
        public string? Problem { get; }

        private HarborPairing(string? accessKey, string? problem)
        {
            AccessKey = accessKey;
            Problem = problem;
        }

        internal static HarborPairing Paired(string accessKey)
        {
            return new HarborPairing(accessKey, null);
        }

        internal static HarborPairing Failed(string problem)
        {
            return new HarborPairing(null, problem);
        }
    }
}
