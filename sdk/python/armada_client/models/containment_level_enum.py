from ..enums import OpenStrEnum


class ContainmentLevelEnum(OpenStrEnum):
    SEPARATE_ACCOUNT = "SeparateAccount"
    SEPARATE_HOST = "SeparateHost"
    SHARED_ACCOUNT = "SharedAccount"
    UNKNOWN = "Unknown"
