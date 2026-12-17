from ..enums import OpenStrEnum


class ObjectiveBacklogStateEnum(OpenStrEnum):
    DISPATCHED = "Dispatched"
    INBOX = "Inbox"
    READY_FOR_DISPATCH = "ReadyForDispatch"
    READY_FOR_PLANNING = "ReadyForPlanning"
    REFINING = "Refining"
    TRIAGED = "Triaged"
