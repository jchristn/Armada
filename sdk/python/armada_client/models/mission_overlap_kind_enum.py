from ..enums import OpenStrEnum


class MissionOverlapKindEnum(OpenStrEnum):
    ACTIVE_MISSION = "ActiveMission"
    HOTSPOT = "Hotspot"
    RESERVATION = "Reservation"
    UNKNOWN = "Unknown"
