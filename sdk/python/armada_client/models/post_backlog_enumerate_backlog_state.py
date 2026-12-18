from ..enums import OpenStrEnum


class PostBacklogEnumerateBacklogState(OpenStrEnum):
    DISPATCHED = "Dispatched"
    INBOX = "Inbox"
    READYFORDISPATCH = "ReadyForDispatch"
    READYFORPLANNING = "ReadyForPlanning"
    REFINING = "Refining"
    TRIAGED = "Triaged"
