from ..enums import OpenStrEnum


class AskMessageKindEnum(OpenStrEnum):
    ACTION_PROPOSAL = "ActionProposal"
    ACTION_RESULT = "ActionResult"
    CLI_PERMISSION = "CliPermission"
    ERROR = "Error"
    SUMMARY = "Summary"
    TEXT = "Text"
    WORK_REPORT = "WorkReport"
    WORK_UPDATE = "WorkUpdate"
