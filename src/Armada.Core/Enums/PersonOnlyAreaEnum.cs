namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The areas of the acts that only a person may do.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PersonOnlyAreaEnum
    {
        /// <summary>Approvals.</summary>
        Approvals,

        /// <summary>Versions and releases.</summary>
        Versions,

        /// <summary>Authority and the organization.</summary>
        Authority,

        /// <summary>Users, credentials and sign-in.</summary>
        Identity,

        /// <summary>Secrets, and permissions lent to tokens.</summary>
        Secrets,

        /// <summary>Guards, freezes and budgets.</summary>
        Guards,

        /// <summary>The evaluation that gates a retune.</summary>
        Evaluation,

        /// <summary>What outsiders can reach.</summary>
        Outside,

        /// <summary>Commands a person chooses on a Harbor or the Admiral's host.</summary>
        Hosts
    }
}
