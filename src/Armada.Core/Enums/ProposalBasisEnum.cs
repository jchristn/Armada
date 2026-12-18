namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What an approval is based on. When it has moved by the time of the answer, the answer is not applied.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ProposalBasisEnum
    {
        /// <summary>
        /// The commit at the head of a mission's branch.
        /// </summary>
        BranchHead,

        /// <summary>
        /// The run of a mission, by the time it started.
        /// </summary>
        MissionRun,

        /// <summary>
        /// The revision of an employee's definition.
        /// </summary>
        EmployeeRevision
    }
}
