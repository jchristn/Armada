from ..enums import OpenStrEnum


class StageSubmissionKindEnum(OpenStrEnum):
    PLAN = "Plan"
    REPORT = "Report"
    RESULT = "Result"
    TRIAGE = "Triage"
    VERDICT = "Verdict"
