from ..enums import OpenStrEnum


class AuthorityItemStateEnum(OpenStrEnum):
    ACTIVE = "Active"
    EXPIRED = "Expired"
    REVOKED = "Revoked"
    STOPPED = "Stopped"
