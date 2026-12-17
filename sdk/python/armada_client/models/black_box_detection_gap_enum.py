from ..enums import OpenStrEnum


class BlackBoxDetectionGapEnum(OpenStrEnum):
    CHECK_TOO_LATE = "CheckTooLate"
    MISSING_INVARIANT = "MissingInvariant"
    MISSING_RETRY = "MissingRetry"
    NONE = "None"
    NO_PREFLIGHT_CHECK = "NoPreflightCheck"
    RACE = "Race"
    STATE_NOT_PERSISTED = "StateNotPersisted"
    UNKNOWN = "Unknown"
