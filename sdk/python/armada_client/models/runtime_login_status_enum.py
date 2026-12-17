from ..enums import OpenStrEnum


class RuntimeLoginStatusEnum(OpenStrEnum):
    ERROR = "Error"
    EXPIRED = "Expired"
    SIGNED_IN = "SignedIn"
    SIGNED_OUT = "SignedOut"
    UNREACHABLE = "Unreachable"
    UNVERIFIED = "Unverified"
