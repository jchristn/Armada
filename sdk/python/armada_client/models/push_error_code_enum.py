from ..enums import OpenStrEnum


class PushErrorCodeEnum(OpenStrEnum):
    DEVICE_NOT_REGISTERED = "DeviceNotRegistered"
    INVALID_CREDENTIALS = "InvalidCredentials"
    MESSAGE_RATE_EXCEEDED = "MessageRateExceeded"
    MESSAGE_TOO_BIG = "MessageTooBig"
    MISMATCH_SENDER_ID = "MismatchSenderId"
    UNKNOWN = "Unknown"
