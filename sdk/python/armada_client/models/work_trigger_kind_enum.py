from ..enums import OpenStrEnum


class WorkTriggerKindEnum(OpenStrEnum):
    EMPLOYEE = "Employee"
    EVENT = "Event"
    PERSON = "Person"
    REMOTE_TASK = "RemoteTask"
    STANDING_ORDER = "StandingOrder"
    SYSTEM = "System"
    UNATTRIBUTED = "Unattributed"
