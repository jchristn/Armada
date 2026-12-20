namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a person did.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AttentionActEnum
    {
        /// <summary>Allowed what was asked.</summary>
        Approved,

        /// <summary>Denied what was asked (the stored value stays Rejected).</summary>
        Rejected,

        /// <summary>Applied a suggested action.</summary>
        Applied,

        /// <summary>Put an item aside.</summary>
        Dismissed,

        /// <summary>Started finished or failed work again.</summary>
        Retried,

        /// <summary>Ended open work.</summary>
        Cancelled,

        /// <summary>Changed open work after it was first dispatched.</summary>
        Edited,

        /// <summary>Wrote to an employee or a captain.</summary>
        Messaged,

        /// <summary>Took an employee's definition back to an earlier revision.</summary>
        RolledBack,

        /// <summary>Released what a freeze held.</summary>
        Released,

        /// <summary>Closed it.</summary>
        Closed,

        /// <summary>Answered a question an employee raised, or decided a dispute.</summary>
        Answered
    }
}
