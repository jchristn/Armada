from ..enums import OpenStrEnum


class CredentialKindEnum(OpenStrEnum):
    HARBOR = "Harbor"
    HARNESS = "Harness"
    PERSONAL = "Personal"
    PROVISIONING = "Provisioning"
    SESSION = "Session"
