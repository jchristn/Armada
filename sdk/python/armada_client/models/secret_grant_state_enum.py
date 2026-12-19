from ..enums import OpenStrEnum


class SecretGrantStateEnum(OpenStrEnum):
    ACTIVE = "Active"
    ENDED = "Ended"
    EXPIRED = "Expired"
    REVOKED = "Revoked"
