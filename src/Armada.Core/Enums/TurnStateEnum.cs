namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// State of a turn. Changes go through <see cref="Armada.Core.Services.TurnStateMachine"/>.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TurnStateEnum
    {
        /// <summary>Stored, and waiting for the dispatcher to admit it.</summary>
        Queued,

        /// <summary>Admitted: it holds a slot of its captain and the model may be running.</summary>
        Running,

        /// <summary>Ended with a reply.</summary>
        Finished,

        /// <summary>Ended with an error.</summary>
        Failed,

        /// <summary>Stopped by a person, or it gave up waiting.</summary>
        Cancelled,

        /// <summary>The Admiral stopped while the turn was open. It is never run again.</summary>
        Interrupted
    }
}
