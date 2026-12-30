namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Why a granted secret is not handed to a run (AG-8.5).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SecretWithheldEnum
    {
        /// <summary>
        /// No signed-in person started the turn: an outside party did, or a wake, or Armada itself.
        /// </summary>
        Turn,

        /// <summary>
        /// A shadow run only reads, so it receives no secrets.
        /// </summary>
        ShadowRun,

        /// <summary>
        /// The run works for no employee of the tenant.
        /// </summary>
        NoEmployee,

        /// <summary>
        /// The employee is paused or retired.
        /// </summary>
        EmployeeInactive,

        /// <summary>
        /// The employee runs outside Armada. A remote employee never receives a secret.
        /// </summary>
        RemoteEmployee,

        /// <summary>
        /// The grant has expired, was revoked, or the grant it was passed down from ended.
        /// </summary>
        GrantEnded,

        /// <summary>
        /// The expiry date of the secret has passed.
        /// </summary>
        SecretExpired,

        /// <summary>
        /// The vessel is outside the scope of the grant.
        /// </summary>
        WrongVessel,

        /// <summary>
        /// The run does not publish to a registry of the grant.
        /// </summary>
        WrongRegistry,

        /// <summary>
        /// The duty is outside the scope of the grant.
        /// </summary>
        WrongDuty,

        /// <summary>
        /// The value is on another host, or the grant does not name the Harbor the run is on.
        /// </summary>
        WrongHost,

        /// <summary>
        /// The host of the run cannot take a delivery: its Harbor is older or not connected.
        /// </summary>
        HostCannot,

        /// <summary>
        /// A check started with a command override receives no secret.
        /// </summary>
        CommandOverride,

        /// <summary>
        /// The check does not declare a reference to the secret.
        /// </summary>
        NotDeclared,

        /// <summary>
        /// A workflow profile holds a grant for the checks that people start themselves.
        /// </summary>
        NotStartedByPerson,

        /// <summary>
        /// The value stays with Armada, and a tool uses it for the run.
        /// </summary>
        Brokered,

        /// <summary>
        /// A condition of the release does not hold yet.
        /// </summary>
        ReleaseBlocked,

        /// <summary>
        /// Another grant already gives the run that variable.
        /// </summary>
        VariableTaken,

        /// <summary>
        /// The value could not be read where it lives.
        /// </summary>
        Unavailable
    }
}
