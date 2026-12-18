from ..enums import OpenStrEnum


class ManifestStepOutcomeEnum(OpenStrEnum):
    APPLIED = "Applied"
    FAILED = "Failed"
    NOT_REVERTED = "NotReverted"
    PLANNED = "Planned"
    REFUSED = "Refused"
    REQUESTED = "Requested"
    REVERTED = "Reverted"
