namespace Armada.Tui.Screens.Admin
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where the setup wizard's first question stands.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SetupFirstAnswerStateEnum
    {
        /// <summary>Nothing was asked yet.</summary>
        Idle,

        /// <summary>The conversation is being opened and the question sent.</summary>
        Asking,

        /// <summary>The question is stored and the answer has not arrived.</summary>
        Waiting,

        /// <summary>The executive answered.</summary>
        Answered,

        /// <summary>The question could not be sent, or the turn ended in an error.</summary>
        Failed
    }
}
