from ..enums import OpenStrEnum


class SliceFitResultEnum(OpenStrEnum):
    FITS = "Fits"
    NO_CANDIDATE = "NoCandidate"
    TOO_LARGE = "TooLarge"
    UNKNOWN = "Unknown"
