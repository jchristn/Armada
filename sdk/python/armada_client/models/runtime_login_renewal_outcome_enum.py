from ..enums import OpenStrEnum


class RuntimeLoginRenewalOutcomeEnum(OpenStrEnum):
    FAILED = "Failed"
    IN_USE = "InUse"
    NOT_NEEDED = "NotNeeded"
    REJECTED = "Rejected"
    RENEWED = "Renewed"
