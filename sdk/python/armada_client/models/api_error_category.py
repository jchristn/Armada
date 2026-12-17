from ..enums import OpenStrEnum


class ApiErrorCategory(OpenStrEnum):
    BAD_REQUEST = "BadRequest"
    CONFLICT = "Conflict"
    FORBIDDEN = "Forbidden"
    GATEWAY_TIMEOUT = "GatewayTimeout"
    INTERNAL_ERROR = "InternalError"
    NOT_AUTHORIZED = "NotAuthorized"
    NOT_FOUND = "NotFound"
    NOT_IMPLEMENTED = "NotImplemented"
    REMOVED = "Removed"
    REQUEST_TIMEOUT = "RequestTimeout"
    SERVICE_UNAVAILABLE = "ServiceUnavailable"
    SLOW_DOWN = "SlowDown"
    UNPROCESSABLE_ENTITY = "UnprocessableEntity"
