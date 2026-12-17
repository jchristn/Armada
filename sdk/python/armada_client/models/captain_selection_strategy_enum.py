from ..enums import OpenStrEnum


class CaptainSelectionStrategyEnum(OpenStrEnum):
    FASTEST = "Fastest"
    FIRST_AVAILABLE = "FirstAvailable"
    MOST_REMAINING_ALLOWANCE = "MostRemainingAllowance"
    MOST_USED_ALLOWANCE = "MostUsedAllowance"
