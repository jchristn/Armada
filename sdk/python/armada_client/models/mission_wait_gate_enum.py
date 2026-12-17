from ..enums import OpenStrEnum


class MissionWaitGateEnum(OpenStrEnum):
    BRANCH_LOCK = "BranchLock"
    BROAD_SCOPE = "BroadScope"
    CAPTAIN_SLOT = "CaptainSlot"
    DEPENDENCY = "Dependency"
    ENDPOINT_SLOT = "EndpointSlot"
    GLOBAL_SLOT = "GlobalSlot"
    INTEGRATION_BARRIER = "IntegrationBarrier"
    LAUNCH_BACKOFF = "LaunchBackoff"
    OTHER = "Other"
    PARENT = "Parent"
    PLACEMENT = "Placement"
    RUNTIME_SLOT = "RuntimeSlot"
    VESSEL_VOYAGE_SLOT = "VesselVoyageSlot"
    VOYAGE_MISSION_SLOT = "VoyageMissionSlot"
