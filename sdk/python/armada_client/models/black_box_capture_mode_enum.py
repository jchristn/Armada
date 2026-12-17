from ..enums import OpenStrEnum


class BlackBoxCaptureModeEnum(OpenStrEnum):
    BACKFILL = "Backfill"
    INLINE = "Inline"
    SWEEPER = "Sweeper"
    UNKNOWN = "Unknown"
