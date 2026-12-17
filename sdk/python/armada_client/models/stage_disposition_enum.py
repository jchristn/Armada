from ..enums import OpenStrEnum


class StageDispositionEnum(OpenStrEnum):
    CANCELLED = "Cancelled"
    COMPLETED = "Completed"
    FAILED = "Failed"
    INTERRUPTED = "Interrupted"
    OUTPUT_REPAIR = "OutputRepair"
    PENDING = "Pending"
    RELAUNCHED = "Relaunched"
    TIERED_UP = "TieredUp"
