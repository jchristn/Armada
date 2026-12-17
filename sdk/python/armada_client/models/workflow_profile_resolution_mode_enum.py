from ..enums import OpenStrEnum


class WorkflowProfileResolutionModeEnum(OpenStrEnum):
    EXPLICIT = "Explicit"
    FLEET = "Fleet"
    GLOBAL = "Global"
    VESSEL = "Vessel"
