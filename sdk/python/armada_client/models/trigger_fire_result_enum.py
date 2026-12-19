from ..enums import OpenStrEnum


class TriggerFireResultEnum(OpenStrEnum):
    FAILED = "Failed"
    PREVIEWED = "Previewed"
    SKIPPED = "Skipped"
    STARTED = "Started"
    WAITING = "Waiting"
