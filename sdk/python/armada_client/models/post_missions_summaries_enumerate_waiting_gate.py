from ..enums import OpenStrEnum


class PostMissionsSummariesEnumerateWaitingGate(OpenStrEnum):
    BRANCHLOCK = "BranchLock"
    BROADSCOPE = "BroadScope"
    CAPTAINSLOT = "CaptainSlot"
    DEPENDENCY = "Dependency"
    ENDPOINTSLOT = "EndpointSlot"
    GLOBALSLOT = "GlobalSlot"
    INTEGRATIONBARRIER = "IntegrationBarrier"
    LAUNCHBACKOFF = "LaunchBackoff"
    OTHER = "Other"
    PARENT = "Parent"
    PLACEMENT = "Placement"
    RUNTIMESLOT = "RuntimeSlot"
    VESSELVOYAGESLOT = "VesselVoyageSlot"
    VOYAGEMISSIONSLOT = "VoyageMissionSlot"
