from ..enums import OpenStrEnum


class DispatchRoutingModeEnum(OpenStrEnum):
    OFF = "Off"
    REROUTE_AND_WARN = "RerouteAndWarn"
    WARN_ONLY = "WarnOnly"
