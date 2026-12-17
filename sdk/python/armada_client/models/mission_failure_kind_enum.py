from ..enums import OpenStrEnum


class MissionFailureKindEnum(OpenStrEnum):
    BLOCKED = "Blocked"
    BOUNDARY = "Boundary"
    COMPILE = "Compile"
    CRASH = "Crash"
    DEPENDENCY_FAILED = "DependencyFailed"
    INFRA = "Infra"
    INVALID_OUTPUT = "InvalidOutput"
    JUDGE_REJECTED = "JudgeRejected"
    LANDING_CONFLICT = "LandingConflict"
    MAX_RUNTIME_EXCEEDED = "MaxRuntimeExceeded"
    NO_OP = "NoOp"
    OPERATOR_ACTION = "OperatorAction"
    PARENT_FAILED = "ParentFailed"
    REVIEW_DENIED = "ReviewDenied"
    SCOPE_VIOLATION = "ScopeViolation"
    STALL_RECOVERY_EXHAUSTED = "StallRecoveryExhausted"
    TEST_FAIL = "TestFail"
    TIMEOUT = "Timeout"
    UNKNOWN = "Unknown"
