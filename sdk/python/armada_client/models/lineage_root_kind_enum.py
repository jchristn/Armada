from ..enums import OpenStrEnum


class LineageRootKindEnum(OpenStrEnum):
    OBJECTIVE = "Objective"
    PEER = "Peer"
    PERSON = "Person"
    RELEASE = "Release"
    SCHEDULE = "Schedule"
    TRIGGER = "Trigger"
