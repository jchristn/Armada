namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a credential is for. The server sets it from the route that creates the credential, and no request can claim one.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CredentialKindEnum
    {
        /// <summary>A session a person signed in to. The only kind that may do a person-only act.</summary>
        Session,

        /// <summary>A personal token: a script's credential with its owner's permissions.</summary>
        Personal,

        /// <summary>A harness token: accepted on the MCP endpoint only, with its owner's permissions.</summary>
        Harness,

        /// <summary>A Harbor credential: names one Harbor and is accepted on its link and status routes only.</summary>
        Harbor,

        /// <summary>The onboarding service's credential on a hosted Admiral: the provisioning calls and nothing else.</summary>
        Provisioning
    }
}
