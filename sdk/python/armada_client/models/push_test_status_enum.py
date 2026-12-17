from ..enums import OpenStrEnum


class PushTestStatusEnum(OpenStrEnum):
    DEVICE_INACTIVE = "DeviceInactive"
    DEVICE_NOT_REGISTERED = "DeviceNotRegistered"
    DISABLED = "Disabled"
    FAILED = "Failed"
    RATE_LIMITED = "RateLimited"
    SENT = "Sent"
