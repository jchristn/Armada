from ..enums import OpenStrEnum


class MissionNoteKindEnum(OpenStrEnum):
    INTEGRATION_MERGE = "IntegrationMerge"
    OUTPUT_REPAIR = "OutputRepair"
    PIPELINE_HANDOFF = "PipelineHandoff"
    PRIOR_JUDGE_FINDINGS = "PriorJudgeFindings"
    RESUME = "Resume"
    REVIEWER_GUIDANCE = "ReviewerGuidance"
    REVIEW_FEEDBACK = "ReviewFeedback"
    TIER_UP = "TierUp"
