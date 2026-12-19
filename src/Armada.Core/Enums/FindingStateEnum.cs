namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a finding stands between its author and its addressee (<see cref="Armada.Core.Services.FindingStates"/> holds the rules).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FindingStateEnum
    {
        /// <summary>
        /// Nobody has answered it yet. The addressee must.
        /// </summary>
        Open,

        /// <summary>
        /// The addressee answered it, and the author has not checked the answer yet.
        /// </summary>
        Answered,

        /// <summary>
        /// The author checked a fix and found it wanting, or a manager upheld the finding. The addressee must answer again.
        /// </summary>
        Reopened,

        /// <summary>
        /// The addressee rejected it, or deferred it although it blocks, and the author does not agree. A manager decides.
        /// </summary>
        Disputed,

        /// <summary>
        /// It is settled and changes no more.
        /// </summary>
        Closed
    }
}
