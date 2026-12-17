from ..enums import OpenStrEnum


class BlackBoxPhaseEnum(OpenStrEnum):
    COMPLETION = "Completion"
    DISPATCH = "Dispatch"
    EXECUTION = "Execution"
    EXTERNAL = "External"
    HANDOFF = "Handoff"
    LANDING = "Landing"
    MERGE_QUEUE = "MergeQueue"
    PROVISION = "Provision"
    RECOVERY = "Recovery"
    REVIEW = "Review"
    UNKNOWN = "Unknown"
    VOYAGE = "Voyage"
