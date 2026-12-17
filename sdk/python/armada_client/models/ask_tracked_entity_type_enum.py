from ..enums import OpenStrEnum


class AskTrackedEntityTypeEnum(OpenStrEnum):
    BLACK_BOX = "BlackBox"
    FLEET_ACTION_RUN = "FleetActionRun"
    JOB = "Job"
    MISSION = "Mission"
    VESSEL_IMPORT_BATCH = "VesselImportBatch"
    VOYAGE = "Voyage"
