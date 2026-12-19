from ..enums import OpenStrEnum


class PostReportsEnumerateHealth(OpenStrEnum):
    ATRISK = "AtRisk"
    HEALTHY = "Healthy"
    UNHEALTHY = "Unhealthy"
    UNKNOWN = "Unknown"
