from ..enums import OpenStrEnum


class InsightVerdictEnum(OpenStrEnum):
    BETTER = "Better"
    NOT_COMPARED = "NotCompared"
    NOT_ENOUGH_DATA = "NotEnoughData"
    NO_MEASURABLE_CHANGE = "NoMeasurableChange"
    UNAVAILABLE = "Unavailable"
    WORSE = "Worse"
