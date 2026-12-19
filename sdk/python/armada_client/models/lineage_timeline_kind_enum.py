from ..enums import OpenStrEnum


class LineageTimelineKindEnum(OpenStrEnum):
    ESCALATION = "Escalation"
    FINDING = "Finding"
    GUARD = "Guard"
    HUMAN_ACT = "HumanAct"
    MISSION = "Mission"
    TURN = "Turn"
