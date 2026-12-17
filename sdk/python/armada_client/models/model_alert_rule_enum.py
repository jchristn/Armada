from ..enums import OpenStrEnum


class ModelAlertRuleEnum(OpenStrEnum):
    COST_PER_ACCEPTED_RESULT = "CostPerAcceptedResult"
    FIRST_PASS_SUCCESS = "FirstPassSuccess"
    PROTOCOL_REPAIR_RATE = "ProtocolRepairRate"
    TIER_SUGGESTION = "TierSuggestion"
    TIER_UPS_IN_A_ROW = "TierUpsInARow"
