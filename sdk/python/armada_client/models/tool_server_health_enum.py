from ..enums import OpenStrEnum


class ToolServerHealthEnum(OpenStrEnum):
    HEALTHY = "Healthy"
    NOT_PROBED = "NotProbed"
    UNHEALTHY = "Unhealthy"
    UNKNOWN = "Unknown"
