from ..enums import OpenStrEnum


class ContextLengthSourceEnum(OpenStrEnum):
    CONFIGURED = "Configured"
    DISCOVERED = "Discovered"
    MEASURED = "Measured"
