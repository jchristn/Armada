from ..enums import OpenStrEnum


class VesselImportBatchStatusEnum(OpenStrEnum):
    COMPLETED = "Completed"
    COMPLETED_WITH_FAILURES = "CompletedWithFailures"
    DISCOVERED = "Discovered"
    DISCOVERING = "Discovering"
    FAILED = "Failed"
    IMPORTING = "Importing"
