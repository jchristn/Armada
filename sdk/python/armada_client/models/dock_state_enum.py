from ..enums import OpenStrEnum


class DockStateEnum(OpenStrEnum):
    AVAILABLE = "Available"
    FAILED = "Failed"
    LEASED = "Leased"
    PROVISIONING = "Provisioning"
    RECLAIMING = "Reclaiming"
