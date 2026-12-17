from ..enums import OpenStrEnum


class VesselImportOutcomeEnum(OpenStrEnum):
    CREATED = "Created"
    FAILED = "Failed"
    PENDING = "Pending"
    SKIPPED_EXISTING = "SkippedExisting"
    SKIPPED_NOT_SELECTED = "SkippedNotSelected"
