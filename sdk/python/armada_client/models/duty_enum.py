from ..enums import OpenStrEnum


class DutyEnum(OpenStrEnum):
    BUILD = "Build"
    GENERAL = "General"
    JUDGE = "Judge"
    LINT = "Lint"
    PLAN = "Plan"
    RECORD = "Record"
    REVIEW_USABILITY = "ReviewUsability"
    SPECIFY = "Specify"
    TEST = "Test"
