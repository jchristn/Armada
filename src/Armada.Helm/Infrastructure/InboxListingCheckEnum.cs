namespace Armada.Helm.Infrastructure
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How an inbox item compares with what <c>armada inbox</c> last listed of it.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum InboxListingCheckEnum
    {
        /// <summary>
        /// It is as it was listed.
        /// </summary>
        Same,

        /// <summary>
        /// It changed since it was listed.
        /// </summary>
        Changed,

        /// <summary>
        /// It waits, but this machine never listed it.
        /// </summary>
        NotListed,

        /// <summary>
        /// It no longer waits: the answer tells what became of it.
        /// </summary>
        NotWaiting
    }
}
