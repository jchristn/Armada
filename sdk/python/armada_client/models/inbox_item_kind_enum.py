from ..enums import OpenStrEnum


class InboxItemKindEnum(OpenStrEnum):
    ASSIGNMENT = "Assignment"
    COMPLETION_NOTICE = "CompletionNotice"
    CONSULT_TICKET = "ConsultTicket"
    ESCALATION = "Escalation"
    ESCALATION_ANSWER = "EscalationAnswer"
    FINDING_NOTICE = "FindingNotice"
    MESSAGE = "Message"
    NOTE = "Note"
