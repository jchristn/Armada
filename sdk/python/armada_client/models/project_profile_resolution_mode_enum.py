from ..enums import OpenStrEnum


class ProjectProfileResolutionModeEnum(OpenStrEnum):
    EXPLICIT = "Explicit"
    FLEET = "Fleet"
    GLOBAL = "Global"
    NONE = "None"
    VESSEL = "Vessel"
