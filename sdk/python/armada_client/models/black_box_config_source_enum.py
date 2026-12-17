from ..enums import OpenStrEnum


class BlackBoxConfigSourceEnum(OpenStrEnum):
    CAPTAIN = "Captain"
    DEFAULT = "Default"
    EMPLOYEE = "Employee"
    GLOBAL = "Global"
    MISSION = "Mission"
    UNKNOWN = "Unknown"
    VESSEL = "Vessel"
    VOYAGE = "Voyage"
    WORKFLOW_PROFILE = "WorkflowProfile"
