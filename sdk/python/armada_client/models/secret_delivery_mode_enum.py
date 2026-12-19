from ..enums import OpenStrEnum


class SecretDeliveryModeEnum(OpenStrEnum):
    BROKERED = "Brokered"
    ENVIRONMENT_VARIABLE = "EnvironmentVariable"
    FILE = "File"
