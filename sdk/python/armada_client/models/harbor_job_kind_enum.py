from ..enums import OpenStrEnum


class HarborJobKindEnum(OpenStrEnum):
    ASK_TURN = "AskTurn"
    CONTEXT_BUILD = "ContextBuild"
    MISSION = "Mission"
    MODEL_PROBE = "ModelProbe"
    OTHER = "Other"
    PLANNING = "Planning"
    REFINEMENT = "Refinement"
    UNKNOWN = "Unknown"
    USAGE_PROBE = "UsageProbe"
