from ..enums import OpenStrEnum


class RuntimeLoginAttentionEnum(OpenStrEnum):
    ERROR = "Error"
    EXPIRED = "Expired"
    EXPIRING = "Expiring"
    RENEWAL_FAILING = "RenewalFailing"
    SIGNED_OUT = "SignedOut"
    UNREACHABLE = "Unreachable"
