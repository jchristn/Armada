from ..enums import OpenStrEnum


class RuntimeFailureKindEnum(OpenStrEnum):
    AUTH_FAILURE = "AuthFailure"
    CLEAN = "Clean"
    CRASH = "Crash"
    MODEL_UNAVAILABLE = "ModelUnavailable"
    RUNTIME_LOGIN_UNAVAILABLE = "RuntimeLoginUnavailable"
    TASK_FAILURE = "TaskFailure"
    TRANSIENT = "Transient"
    UNCLASSIFIED = "Unclassified"
    USAGE_LIMIT = "UsageLimit"
