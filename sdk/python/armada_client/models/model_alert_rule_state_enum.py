from ..enums import OpenStrEnum


class ModelAlertRuleStateEnum(OpenStrEnum):
    CLEAR = "Clear"
    CROSSED = "Crossed"
    MINIMUM_NOT_MET = "MinimumNotMet"
    UNAVAILABLE = "Unavailable"
