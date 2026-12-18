namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What the Agent Card lint reports (AG-3.10).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AgentCardLintCodeEnum
    {
        /// <summary>
        /// Neither the employee nor an override says what it does, so the card carries a generated sentence.
        /// </summary>
        MissingDescription,

        /// <summary>
        /// A skill on the card has no example.
        /// </summary>
        SkillWithoutExample,

        /// <summary>
        /// The card's JSON is larger than the limit.
        /// </summary>
        OverSizeLimit,

        /// <summary>
        /// The card lists no skill.
        /// </summary>
        NoSkills
    }
}
