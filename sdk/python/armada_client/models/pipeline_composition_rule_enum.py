from ..enums import OpenStrEnum


class PipelineCompositionRuleEnum(OpenStrEnum):
    DUTY_NOT_A_STAGE = "DutyNotAStage"
    DUTY_REPEATS = "DutyRepeats"
    DUTY_UNREACHABLE = "DutyUnreachable"
    EMPTY = "Empty"
    NO_VERIFIER_BEFORE_LANDING = "NoVerifierBeforeLanding"
    TOO_MANY_STAGES = "TooManyStages"
    VERIFIER_NOT_INDEPENDENT = "VerifierNotIndependent"
