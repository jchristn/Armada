from ..enums import OpenStrEnum


class FreezableWorkKindEnum(OpenStrEnum):
    BATTERY_RUN = "BatteryRun"
    CHECK_RUN = "CheckRun"
    FLEET_ACTION_RUN = "FleetActionRun"
    MISSION = "Mission"
    PLANNING_SESSION = "PlanningSession"
    REFINEMENT_SESSION = "RefinementSession"
    TURN = "Turn"
