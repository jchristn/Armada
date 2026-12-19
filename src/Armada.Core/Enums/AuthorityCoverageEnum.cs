namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What the authority items of an employee say about an act.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AuthorityCoverageEnum
    {
        /// <summary>No authority kind covers the act.</summary>
        NoKind,

        /// <summary>An item that applies now covers every part of it.</summary>
        Covered,

        /// <summary>The employee holds no item of the kind.</summary>
        NotGranted,

        /// <summary>It holds one, whose scope does not reach the act.</summary>
        OutOfScope,

        /// <summary>It holds one, and the act would pass its limit or the use cannot be counted.</summary>
        LimitReached,

        /// <summary>It holds one that reaches the act, and the run has read untrusted content, which the item does not allow.</summary>
        ReadUntrusted,

        /// <summary>The item that covered it has expired.</summary>
        Expired,

        /// <summary>The person the item rests on can no longer do the act.</summary>
        GrantorLostRights
    }
}
