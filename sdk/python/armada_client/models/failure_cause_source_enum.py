from ..enums import OpenStrEnum


class FailureCauseSourceEnum(OpenStrEnum):
    JUDGE = "Judge"
    MANUAL = "Manual"
    NONE = "None"
    RULE = "Rule"
