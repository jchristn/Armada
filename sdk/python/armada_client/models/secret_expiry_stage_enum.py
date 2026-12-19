from ..enums import OpenStrEnum


class SecretExpiryStageEnum(OpenStrEnum):
    EXPIRED = "Expired"
    NONE = "None"
    NOTICE = "Notice"
    URGENT = "Urgent"
