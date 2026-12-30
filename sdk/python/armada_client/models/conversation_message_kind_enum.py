from ..enums import OpenStrEnum


class ConversationMessageKindEnum(OpenStrEnum):
    ACTION_PROPOSAL = "ActionProposal"
    ACTION_RESULT = "ActionResult"
    CLI_PERMISSION = "CliPermission"
    ERROR = "Error"
    QUESTION = "Question"
    SUMMARY = "Summary"
    TEXT = "Text"
    WORK_REPORT = "WorkReport"
    WORK_UPDATE = "WorkUpdate"
