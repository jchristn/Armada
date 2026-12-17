from ..enums import OpenStrEnum


class StageOverrunActionEnum(OpenStrEnum):
    FAIL = "Fail"
    REROUTE_THEN_TIER_UP = "RerouteThenTierUp"
    WARN_ONLY = "WarnOnly"
