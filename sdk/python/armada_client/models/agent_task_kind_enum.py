from ..enums import OpenStrEnum


class AgentTaskKindEnum(OpenStrEnum):
    CONSULT = "Consult"
    MISSION = "Mission"
    OBJECTIVE = "Objective"
    QUESTION = "Question"
    VOYAGE = "Voyage"
