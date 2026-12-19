from ..enums import OpenStrEnum


class SecretWithheldEnum(OpenStrEnum):
    BROKERED = "Brokered"
    COMMAND_OVERRIDE = "CommandOverride"
    EMPLOYEE_INACTIVE = "EmployeeInactive"
    GRANT_ENDED = "GrantEnded"
    HOST_CANNOT = "HostCannot"
    NOT_DECLARED = "NotDeclared"
    NOT_STARTED_BY_PERSON = "NotStartedByPerson"
    NO_EMPLOYEE = "NoEmployee"
    RELEASE_BLOCKED = "ReleaseBlocked"
    REMOTE_EMPLOYEE = "RemoteEmployee"
    SECRET_EXPIRED = "SecretExpired"
    SHADOW_RUN = "ShadowRun"
    TURN = "Turn"
    UNAVAILABLE = "Unavailable"
    VARIABLE_TAKEN = "VariableTaken"
    WRONG_DUTY = "WrongDuty"
    WRONG_HOST = "WrongHost"
    WRONG_REGISTRY = "WrongRegistry"
    WRONG_VESSEL = "WrongVessel"
