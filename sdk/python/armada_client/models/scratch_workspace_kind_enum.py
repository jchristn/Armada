from ..enums import OpenStrEnum


class ScratchWorkspaceKindEnum(OpenStrEnum):
    EPHEMERAL = "Ephemeral"
    MISSION = "Mission"
    PERSISTENT = "Persistent"
