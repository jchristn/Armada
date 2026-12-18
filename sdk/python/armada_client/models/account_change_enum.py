from ..enums import OpenStrEnum


class AccountChangeEnum(OpenStrEnum):
    CREATED = "Created"
    EMAIL_CHANGED = "EmailChanged"
    PASSWORD_RESET = "PasswordReset"
    PROMOTED = "Promoted"
    REACTIVATED = "Reactivated"
