from ..enums import OpenStrEnum


class EndpointHealthStatusEnum(OpenStrEnum):
    HEALTHY = "Healthy"
    UNHEALTHY = "Unhealthy"
    UNKNOWN = "Unknown"
