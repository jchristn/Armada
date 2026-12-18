from ..enums import OpenStrEnum


class NotificationDeliveryStateEnum(OpenStrEnum):
    DELIVERED = "Delivered"
    FAILED = "Failed"
    PENDING = "Pending"
    SUPPRESSED = "Suppressed"
