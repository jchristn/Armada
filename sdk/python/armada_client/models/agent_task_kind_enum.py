from ..enums import OpenStrEnum


class AgentTaskKindEnum(OpenStrEnum):
    MISSION = "Mission"
    OBJECTIVE = "Objective"
    QUESTION = "Question"
    VOYAGE = "Voyage"
