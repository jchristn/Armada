from ..enums import OpenStrEnum


class PostExecutivesEnumerateDuty(OpenStrEnum):
    BUILD = "Build"
    GENERAL = "General"
    JUDGE = "Judge"
    LINT = "Lint"
    PLAN = "Plan"
    RECORD = "Record"
    REVIEWUSABILITY = "ReviewUsability"
    SPECIFY = "Specify"
    TEST = "Test"
