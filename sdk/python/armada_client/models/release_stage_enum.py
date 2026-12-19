from ..enums import OpenStrEnum


class ReleaseStageEnum(OpenStrEnum):
    APPROVE_VERSION = "ApproveVersion"
    BUILD_AND_TEST = "BuildAndTest"
    CONFIRM = "Confirm"
    FINISHED = "Finished"
    NONE = "None"
    PREPARE = "Prepare"
    PROPAGATE = "Propagate"
    PUBLISH = "Publish"
    TAG_AND_NOTES = "TagAndNotes"
    VERIFY = "Verify"
