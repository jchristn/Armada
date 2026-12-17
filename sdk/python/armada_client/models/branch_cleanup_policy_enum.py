from ..enums import OpenStrEnum


class BranchCleanupPolicyEnum(OpenStrEnum):
    LOCAL_AND_REMOTE = "LocalAndRemote"
    LOCAL_ONLY = "LocalOnly"
    NONE = "None"
