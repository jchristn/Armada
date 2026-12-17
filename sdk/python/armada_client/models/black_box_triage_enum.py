from ..enums import OpenStrEnum


class BlackBoxTriageEnum(OpenStrEnum):
    ARMADA_DEFECT = "ArmadaDefect"
    EXTERNAL = "External"
    MISSION_BRIEF = "MissionBrief"
    TRANSIENT = "Transient"
    UNKNOWN = "Unknown"
    USER_CONFIG = "UserConfig"
