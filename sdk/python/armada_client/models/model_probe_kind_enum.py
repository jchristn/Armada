from ..enums import OpenStrEnum


class ModelProbeKindEnum(OpenStrEnum):
    ASCII_FORMAT = "AsciiFormat"
    DETERMINISM = "Determinism"
    OUTPUT_CONTRACT = "OutputContract"
    SERVED_CONTEXT = "ServedContext"
    SPEED = "Speed"
    TOOL_CALLING = "ToolCalling"
