from ..enums import OpenStrEnum


class VesselHealthStatusEnum(OpenStrEnum):
    FAIL = "Fail"
    NOT_APPLICABLE = "NotApplicable"
    PASS = "Pass"
    UNKNOWN = "Unknown"
    WARN = "Warn"
