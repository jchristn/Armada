from ..enums import OpenStrEnum


class GetMissionsWaitingGate(OpenStrEnum):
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
