from ..enums import OpenStrEnum


class LandingModeEnum(OpenStrEnum):
    LOCAL_MERGE = "LocalMerge"
    MERGE_AND_PUSH = "MergeAndPush"
    MERGE_QUEUE = "MergeQueue"
    NONE = "None"
    PULL_REQUEST = "PullRequest"
