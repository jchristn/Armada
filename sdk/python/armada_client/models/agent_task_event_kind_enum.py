from ..enums import OpenStrEnum


class AgentTaskEventKindEnum(OpenStrEnum):
    ARTIFACT = "Artifact"
    MESSAGE = "Message"
    STATE = "State"
