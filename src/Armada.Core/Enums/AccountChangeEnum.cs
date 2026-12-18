namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// What was done to an administrator's account from outside its tenant.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AccountChangeEnum
    {
        /// <summary>The account was created as an administrator.</summary>
        [EnumMember(Value = "Created")]
        Created,

        /// <summary>An account was made an administrator, or a global administrator.</summary>
        [EnumMember(Value = "Promoted")]
        Promoted,

        /// <summary>The account got a new password.</summary>
        [EnumMember(Value = "PasswordReset")]
        PasswordReset,

        /// <summary>An account that was off was turned on again.</summary>
        [EnumMember(Value = "Reactivated")]
        Reactivated,

        /// <summary>The account got another email address. It is told at the old one, and is not held back.</summary>
        [EnumMember(Value = "EmailChanged")]
        EmailChanged
    }
}
