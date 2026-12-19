from ..enums import OpenStrEnum


class DisputeDecisionEnum(OpenStrEnum):
    AMEND_PLAN = "AmendPlan"
    AMEND_SPECIFICATION = "AmendSpecification"
    ESCALATE = "Escalate"
    OVERRULE = "Overrule"
    UPHOLD = "Uphold"
