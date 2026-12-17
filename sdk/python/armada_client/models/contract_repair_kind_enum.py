from ..enums import OpenStrEnum


class ContractRepairKindEnum(OpenStrEnum):
    COMMIT_MISSING_RECOVERED_FROM_REPO = "CommitMissingRecoveredFromRepo"
    COMPLETION_LINE_MALFORMED = "CompletionLineMalformed"
    COMPLETION_LINE_MISSING = "CompletionLineMissing"
    FORMAT_REPAIR_TURN = "FormatRepairTurn"
    NONE = "None"
    PLAN_BLOCK_NON_CANONICAL = "PlanBlockNonCanonical"
    VERDICT_NON_CANONICAL = "VerdictNonCanonical"
