namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who makes a call, as the authority rules see it.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AuthorityCallerEnum
    {
        /// <summary>A session that a person signed in to.</summary>
        Person,

        /// <summary>A harness token, on MCP.</summary>
        Harness,

        /// <summary>A personal token, or a caller with no known kind.</summary>
        Personal,

        /// <summary>A Harbor credential.</summary>
        Harbor,

        /// <summary>The onboarding service of a hosted Admiral.</summary>
        Provisioning,

        /// <summary>A run of an employee.</summary>
        Employee
    }
}
