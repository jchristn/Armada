from ..enums import OpenStrEnum


class StageSubmissionKindEnum(OpenStrEnum):
    PLAN = "Plan"
    RELEASE = "Release"
    REPORT = "Report"
    RESULT = "Result"
    TRIAGE = "Triage"
    VERDICT = "Verdict"
