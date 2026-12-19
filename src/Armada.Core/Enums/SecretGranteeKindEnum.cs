namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who holds a secret grant (AG-8.4).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SecretGranteeKindEnum
    {
        /// <summary>
        /// An employee: its missions, and the checks its stages run.
        /// </summary>
        Employee,

        /// <summary>
        /// A tool server granted to an employee: the runs of that employee that start the server.
        /// </summary>
        ToolServer,

        /// <summary>
        /// A workflow profile: the checks that people start themselves.
        /// </summary>
        WorkflowProfile
    }
}
