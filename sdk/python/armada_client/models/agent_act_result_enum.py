from ..enums import OpenStrEnum


class AgentActResultEnum(OpenStrEnum):
    FAILED = "Failed"
    NOT_PERFORMED = "NotPerformed"
    STARTED = "Started"
    SUCCEEDED = "Succeeded"
