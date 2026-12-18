from ..enums import OpenStrEnum


class ContainmentLevelEnum(OpenStrEnum):
    SEPARATE_ACCOUNT = "SeparateAccount"
    SHARED_ACCOUNT = "SharedAccount"
    UNKNOWN = "Unknown"
