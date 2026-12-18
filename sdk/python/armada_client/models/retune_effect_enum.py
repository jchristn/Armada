from ..enums import OpenStrEnum


class RetuneEffectEnum(OpenStrEnum):
    ACTIVATES = "Activates"
    BECOMES_REQUEST = "BecomesRequest"
    REFUSED = "Refused"
    STARTS_SHADOW_RUN = "StartsShadowRun"
    STARTS_TRIAL = "StartsTrial"
    WRITES_PROJECT_OVERRIDE = "WritesProjectOverride"
