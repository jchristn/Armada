from ..enums import OpenStrEnum


class ReportHealthEnum(OpenStrEnum):
    AT_RISK = "AtRisk"
    HEALTHY = "Healthy"
    UNHEALTHY = "Unhealthy"
    UNKNOWN = "Unknown"
