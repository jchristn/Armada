from ..enums import OpenStrEnum


class BlackBoxAutoRecoveryKindEnum(OpenStrEnum):
    DEFERRAL_RETRY = "DeferralRetry"
    DOCK_REPAIR = "DockRepair"
    LANDING_RETRY = "LandingRetry"
    ORPHAN_RECOVERY = "OrphanRecovery"
    OUTPUT_REPAIR = "OutputRepair"
    RECONCILE = "Reconcile"
    REDISPATCH = "Redispatch"
    RESCUE = "Rescue"
    UNKNOWN = "Unknown"
