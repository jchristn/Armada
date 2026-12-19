namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What became of an outward post (AG-8.18).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum OutwardPostStateEnum
    {
        /// <summary>Recorded, and being sent.</summary>
        Sending,

        /// <summary>The other side accepted it.</summary>
        Posted,

        /// <summary>The other side refused it, so nothing was posted.</summary>
        Failed,

        /// <summary>No answer came back, so it may have been posted. It is not sent again by itself.</summary>
        Unconfirmed
    }
}
