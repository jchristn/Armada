from ..enums import OpenStrEnum


class RuntimeLoginSortEnum(OpenStrEnum):
    CREATED_UTC = "CreatedUtc"
    LAST_VERIFIED_UTC = "LastVerifiedUtc"
    LOGIN_EXPIRES_UTC = "LoginExpiresUtc"
    NAME = "Name"
    USAGE = "Usage"
