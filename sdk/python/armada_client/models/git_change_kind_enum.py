from ..enums import OpenStrEnum


class GitChangeKindEnum(OpenStrEnum):
    ADDED = "Added"
    COPIED = "Copied"
    DELETED = "Deleted"
    MODIFIED = "Modified"
    RENAMED = "Renamed"
    TYPE_CHANGED = "TypeChanged"
    UNKNOWN = "Unknown"
    UNMERGED = "Unmerged"
