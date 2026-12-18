from ..enums import OpenStrEnum


class PostRuntimeLoginsEnumerateSortBy(OpenStrEnum):
    CREATEDUTC = "CreatedUtc"
    LASTVERIFIEDUTC = "LastVerifiedUtc"
    LOGINEXPIRESUTC = "LoginExpiresUtc"
    NAME = "Name"
    USAGE = "Usage"
