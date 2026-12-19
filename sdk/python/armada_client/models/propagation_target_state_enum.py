from ..enums import OpenStrEnum


class PropagationTargetStateEnum(OpenStrEnum):
    FAILED = "Failed"
    LEFT_FOR_PERSON = "LeftForPerson"
    RUNNING = "Running"
    SKIPPED = "Skipped"
    UPDATED = "Updated"
    WAITING = "Waiting"
