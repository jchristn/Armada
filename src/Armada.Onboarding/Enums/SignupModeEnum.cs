namespace Armada.Onboarding.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How new people may sign up.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SignupModeEnum
    {
        /// <summary>
        /// No sign-ups are accepted.
        /// </summary>
        Closed,

        /// <summary>
        /// A valid sign-up code is required (default).
        /// </summary>
        CodeRequired,

        /// <summary>
        /// Anyone may sign up; a code is optional and may grant a plan.
        /// </summary>
        Open
    }
}
