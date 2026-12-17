from ..enums import OpenStrEnum


class DependencyDriftEnum(OpenStrEnum):
    MAJOR = "Major"
    MINOR = "Minor"
    NONE = "None"
    PATCH = "Patch"
