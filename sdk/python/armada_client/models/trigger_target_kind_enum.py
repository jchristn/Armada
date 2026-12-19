from ..enums import OpenStrEnum


class TriggerTargetKindEnum(OpenStrEnum):
    EMPLOYEE = "Employee"
    INTAKE_RULE = "IntakeRule"
    PIPELINE = "Pipeline"
    STANDING_ORDER = "StandingOrder"
