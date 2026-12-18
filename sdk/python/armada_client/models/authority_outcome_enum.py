from ..enums import OpenStrEnum


class AuthorityOutcomeEnum(OpenStrEnum):
    ALLOWED = "Allowed"
    NEEDS_APPROVAL = "NeedsApproval"
    REFUSED = "Refused"
