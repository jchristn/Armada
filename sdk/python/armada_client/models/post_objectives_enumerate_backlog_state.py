from ..enums import OpenStrEnum


class PostObjectivesEnumerateBacklogState(OpenStrEnum):
    DISPATCHED = "Dispatched"
    INBOX = "Inbox"
    READYFORDISPATCH = "ReadyForDispatch"
    READYFORPLANNING = "ReadyForPlanning"
    REFINING = "Refining"
    TRIAGED = "Triaged"
