namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What one step of a manifest apply does.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ManifestStepKindEnum
    {
        /// <summary>
        /// Hire an employee the manifest names and the organization does not have.
        /// </summary>
        Create,

        /// <summary>
        /// Change the definition, title or description of an employee.
        /// </summary>
        Change,

        /// <summary>
        /// Put an employee under another manager.
        /// </summary>
        Move,

        /// <summary>
        /// Retire an employee the manifest marks as retired.
        /// </summary>
        Retire,

        /// <summary>
        /// Grant an authority the manifest asks for.
        /// </summary>
        GrantAuthority,

        /// <summary>
        /// Create the prompt template that holds the instructions of an employee.
        /// </summary>
        CreateTemplate,

        /// <summary>
        /// Change the text of the prompt template that holds the instructions of an employee.
        /// </summary>
        ChangeTemplate,

        /// <summary>
        /// Replace the skills attached to an employee.
        /// </summary>
        SetSkills,

        /// <summary>
        /// Replace what is written over an employee's Agent Card.
        /// </summary>
        SetCard,

        /// <summary>
        /// Join the teams under two employees.
        /// </summary>
        ConnectTeams,

        /// <summary>
        /// Set a standing order.
        /// </summary>
        SetStandingOrder,

        /// <summary>
        /// Set an envelope.
        /// </summary>
        SetEnvelope
    }
}
