from ..enums import OpenStrEnum


class ReviewDenyActionEnum(OpenStrEnum):
    FAIL_PIPELINE = "FailPipeline"
    RETRY_STAGE = "RetryStage"
