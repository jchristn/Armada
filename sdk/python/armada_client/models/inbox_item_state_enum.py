from ..enums import OpenStrEnum


class InboxItemStateEnum(OpenStrEnum):
    DELIVERED = "Delivered"
    DONE = "Done"
    PENDING = "Pending"
