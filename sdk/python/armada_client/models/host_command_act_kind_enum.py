from ..enums import OpenStrEnum


class HostCommandActKindEnum(OpenStrEnum):
    CHECK_COMMAND = "CheckCommand"
    FLEET_ACTION_COMMAND = "FleetActionCommand"
    STORE_COMMAND = "StoreCommand"
