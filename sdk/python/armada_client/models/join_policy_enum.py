from ..enums import OpenStrEnum


class JoinPolicyEnum(OpenStrEnum):
    ALL = "All"
    ANY = "Any"
    QUORUM = "Quorum"
